using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Channels;
using CodeAlta.Plugins.Abstractions;
using Microsoft.Data.Sqlite;
using XenoAtom.CommandLine;
using Command = CodeAlta.Plugins.Abstractions.Command;
using AltaCommand = XenoAtom.CommandLine.Command;

[Plugin("factory-tracker", DisplayName = "Factory Tracker", Description = "Real-time board tracking active CodeAlta Factory runs and their status (In Progress / Under Review / Completed).")]
public sealed class FactoryTrackerPlugin : PluginBase, IDisposable
{
    private readonly TrackerState _state = new();
    private readonly ConcurrentDictionary<string, PluginCanvasContext> _open = new(StringComparer.Ordinal);
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _ticker;
    private bool _disposed;

    public FactoryTrackerPlugin()
    {
        _ticker = RunTickerAsync(_cts.Token);
    }

    public override IEnumerable<PluginCanvasContribution> GetCanvases()
    {
        yield return new PluginCanvasContribution
        {
            Id = "factory-tracker",
            Title = "Factory Tracker",
            Description = "Live board tracking active CodeAlta Factory runs across In Progress, Under Review, and Completed.",
            Icon = "layers",
            Open = (canvas, _) =>
            {
                try
                {
                    _open[canvas.InstanceId] = canvas;

                    canvas.Rpc.Handle<EmptyRequest, TrackerView>("tracker.get", async (_, ct) => await _state.RefreshAsync(ct).ConfigureAwait(false));
                    canvas.Rpc.Handle<EmptyRequest, TrackerView>("tracker.refresh", async (_, ct) => await _state.RefreshAsync(ct).ConfigureAwait(false));
                    canvas.Rpc.Handle<EmptyRequest, TrackerView>("tracker.toggle_live", (_, _) => ValueTask.FromResult(_state.ToggleLive()));
                    canvas.Rpc.Stream<EmptyRequest, TrackerView>("tracker.watch", (_, ct) => _state.WatchAsync(ct));

                    var view = PluginCanvasView.Html("<p class=\"alta-muted\">Loading Factory Tracker…</p>") with
                    {
                        Script = PluginScript.File("ui/tracker.js"),
                        Title = "Factory Tracker",
                    };
                    return ValueTask.FromResult(view);
                }
                catch (Exception ex)
                {
                    return ValueTask.FromResult(PluginCanvasView.Html($"<pre>{PluginHtml.Encode(ex.ToString())}</pre>") with { Title = "Factory Tracker" });
                }
            },
            Closed = canvas =>
            {
                _open.TryRemove(canvas.InstanceId, out _);
                return ValueTask.CompletedTask;
            },
            Describe = (_, _) => ValueTask.FromResult<string?>(_state.Describe()),
        };
    }

    public override IEnumerable<PluginCommandContribution> GetCommands()
    {
        yield return Command.Shell("factory-tracker-open", "Opens the Factory Tracker canvas.", async (_, ct) =>
        {
            await Services.Canvases.OpenAsync("factory-tracker", cancellationToken: ct);
            return PluginCommandResult.Handled;
        }) with { Label = "Factory Tracker: open" };
    }

    public override IEnumerable<PluginAltaCommandContribution> GetAltaCommands()
    {
        yield return new PluginAltaCommandContribution
        {
            Path = "factory-tracker",
            Description = "Opens the Factory Tracker canvas in CodeAlta Desktop.",
            CreateCommandNode = CreateCommand,
        };
    }

    private AltaCommand CreateCommand(PluginAltaCommandContext context)
    {
        var open = new AltaCommand("open", "Opens the Factory Tracker canvas.") { new CommandUsage(), new HelpOption() };
        open.Add(async (_, _) =>
        {
            var result = await Services.Canvases.OpenAsync("factory-tracker", cancellationToken: CancellationToken.None);
            context.Stdout.WriteLine(JsonSerializer.Serialize(new { type = "alta.factory-tracker.open", status = result.Status.ToString(), instance = result.InstanceId, shown = result.Shown }));
            return result.Requested ? 0 : 1;
        });
        var root = new AltaCommand("factory-tracker", "Factory Tracker commands.") { new CommandUsage(), new HelpOption() };
        root.Add(open);
        return root;
    }

    private async Task RunTickerAsync(CancellationToken ct)
    {
        try
        {
            await _state.RefreshAsync(ct).ConfigureAwait(false);
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            {
                if (_state.IsLive)
                {
                    await _state.RefreshAsync(ct).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on plugin unload/reload.
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cts.Cancel();
        _cts.Dispose();
    }

    public sealed record EmptyRequest;

    public sealed record TrackerRun(
        string Id,
        string Workflow,
        string Column,
        string RawStatus,
        string ActiveBlock,
        string CreatedAt,
        string Detail,
        string? Error);

    public sealed record TrackerView(
        int Revision,
        bool IsLive,
        string UpdatedAt,
        int Total,
        int InProgressCount,
        int UnderReviewCount,
        int CompletedCount,
        string? FetchError,
        IReadOnlyList<TrackerRun> Runs);

    private sealed class TrackerState
    {
        private readonly Lock _gate = new();
        private readonly List<Channel<TrackerView>> _watchers = [];
        private List<TrackerRun> _runs = [];
        private int _revision = 1;
        private bool _isLive = true;
        private string? _fetchError;

        private static string DbPath => Path.Combine(
            Environment.GetEnvironmentVariable("FACTORY_HOME") is { Length: > 0 } custom
                ? custom
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".alta", "factory"),
            "factory.db");

        public bool IsLive
        {
            get { lock (_gate) return _isLive; }
        }

        public TrackerView Read()
        {
            lock (_gate) return SnapshotLocked();
        }

        public TrackerView ToggleLive()
        {
            lock (_gate)
            {
                _isLive = !_isLive;
                return PublishLocked();
            }
        }

        public async Task<TrackerView> RefreshAsync(CancellationToken ct)
        {
            var (runs, error) = await ReadFromSqliteAsync(ct).ConfigureAwait(false);
            lock (_gate)
            {
                _fetchError = error;
                if (error is null)
                {
                    _runs = runs;
                }

                return PublishLocked();
            }
        }

        public string Describe()
        {
            var view = Read();
            return $"# Factory Tracker\n\n- In Progress: {view.InProgressCount}\n- Under Review: {view.UnderReviewCount}\n- Completed: {view.CompletedCount}";
        }

        public async IAsyncEnumerable<TrackerView> WatchAsync([EnumeratorCancellation] CancellationToken ct)
        {
            var channel = Channel.CreateBounded<TrackerView>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });
            lock (_gate)
            {
                _watchers.Add(channel);
                channel.Writer.TryWrite(SnapshotLocked());
            }

            try
            {
                await foreach (var view in channel.Reader.ReadAllAsync(ct)) yield return view;
            }
            finally
            {
                lock (_gate) _watchers.Remove(channel);
            }
        }

        private TrackerView PublishLocked()
        {
            _revision++;
            var view = SnapshotLocked();
            foreach (var watcher in _watchers) watcher.Writer.TryWrite(view);
            return view;
        }

        private TrackerView SnapshotLocked()
        {
            var inProgress = _runs.Count(r => string.Equals(r.Column, "In Progress", StringComparison.Ordinal));
            var underReview = _runs.Count(r => string.Equals(r.Column, "Under Review", StringComparison.Ordinal));
            var completed = _runs.Count(r => string.Equals(r.Column, "Completed", StringComparison.Ordinal));
            return new TrackerView(_revision, _isLive, DateTimeOffset.Now.ToString("HH:mm:ss"), _runs.Count, inProgress, underReview, completed, _fetchError, [.. _runs]);
        }

        private static async Task<(List<TrackerRun> Runs, string? Error)> ReadFromSqliteAsync(CancellationToken ct)
        {
            var path = DbPath;
            if (!File.Exists(path))
            {
                return ([], $"Factory database not found at '{path}'.");
            }

            try
            {
                var connectionString = new SqliteConnectionStringBuilder
                {
                    DataSource = path,
                    Mode = SqliteOpenMode.ReadOnly,
                }.ToString();

                await using var connection = new SqliteConnection(connectionString);
                await connection.OpenAsync(ct).ConfigureAwait(false);

                var activeBlocks = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                await using (var blocksCmd = connection.CreateCommand())
                {
                    blocksCmd.CommandText = "SELECT RunId, BlockId FROM outputs WHERE Status IN ('waiting', 'running') ORDER BY Id DESC";
                    await using var reader = await blocksCmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                    while (await reader.ReadAsync(ct).ConfigureAwait(false))
                    {
                        var runId = reader.GetString(0);
                        var blockId = reader.GetString(1);
                        if (!activeBlocks.TryGetValue(runId, out var list))
                        {
                            list = [];
                            activeBlocks[runId] = list;
                        }

                        if (!list.Contains(blockId))
                        {
                            list.Add(blockId);
                        }
                    }
                }

                var runs = new List<TrackerRun>();
                await using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText = "SELECT Id, Workflow, Status, Outcome, Error, CreatedAt, Pause FROM runs ORDER BY CreatedAt DESC LIMIT 100";
                    await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                    while (await reader.ReadAsync(ct).ConfigureAwait(false))
                    {
                        var id = reader.GetString(0);
                        var workflow = reader.GetString(1);
                        var status = reader.GetString(2);
                        var outcome = reader.IsDBNull(3) ? null : reader.GetString(3);
                        var error = reader.IsDBNull(4) ? null : reader.GetString(4);
                        var createdAtRaw = reader.GetString(5);
                        var pause = reader.IsDBNull(6) ? null : reader.GetString(6);

                        var createdAt = DateTimeOffset.TryParse(createdAtRaw, out var parsedDate)
                            ? parsedDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm")
                            : createdAtRaw;

                        activeBlocks.TryGetValue(id, out var waiting);
                        var hasWaiting = waiting is { Count: > 0 };
                        var isPaused = !string.IsNullOrWhiteSpace(pause);
                        var column = MapColumn(status, hasWaiting || isPaused);
                        var activeBlock = hasWaiting ? string.Join(", ", waiting!) : outcome ?? status;
                        var detail = error ?? (hasWaiting
                            ? $"Active block: {string.Join(", ", waiting!)}"
                            : outcome is not null ? $"Outcome: {outcome}" : $"Status: {status}");

                        runs.Add(new TrackerRun(id, workflow, column, status, activeBlock, createdAt, detail, error));
                    }
                }

                return (runs, null);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return ([], ex.Message);
            }
        }

        private static string MapColumn(string status, bool hasWaiting)
        {
            var normalized = status.ToLowerInvariant();
            if (normalized is "completed" or "succeeded" or "done" or "cancelled" or "failed" or "stopped")
            {
                return "Completed";
            }

            if (hasWaiting || normalized is "waiting" or "paused")
            {
                return "Under Review";
            }

            return "In Progress";
        }
    }
}
