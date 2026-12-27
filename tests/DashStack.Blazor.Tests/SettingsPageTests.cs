using System.Text;

using Bunit;

using DashStack.Blazor.Components.Layout;
using DashStack.Blazor.Features.Settings.General;
using DashStack.Blazor.Features.Settings.Models;
using DashStack.Blazor.Features.Settings.Services;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class SettingsPageTests
{
    [Test]
    public async Task SyncsPreferDarkModeFromBrowserThemeOnFirstRender()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ISettingsService, MockSettingsService>();
        context.JSInterop.Setup<string>("dashStackTheme.get").SetResult("dark");

        var cut = context.Render<SettingsPage>();

        await Assert.That(cut.Find("#prefer-dark-mode").HasAttribute("checked")).IsTrue();
    }

    [Test]
    public async Task SavingSettingsAppliesThemeAndNotifiesLayout()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ISettingsService, MockSettingsService>();
        context.JSInterop.Setup<string>("dashStackTheme.get").SetResult("light");
        context.JSInterop.Setup<string>("dashStackTheme.set", "dark").SetResult("dark");

        bool? notifiedDarkMode = null;
        var cut = context.Render<SettingsPage>(parameters => parameters
            .AddCascadingValue(
                "ThemeChanged",
                EventCallback.Factory.Create<bool>(this, isDark => notifiedDarkMode = isDark)));

        await cut.Find("#prefer-dark-mode").ChangeAsync(new() { Value = true });
        await cut.Find("form").SubmitAsync();

        var banner = cut.Find(".ds-settings-banner");
        await Assert.That(banner.GetAttribute("role")).IsEqualTo("status");
        await Assert.That(banner.GetAttribute("aria-live")).IsEqualTo("polite");
        await Assert.That(notifiedDarkMode).IsNotNull();
        await Assert.That(notifiedDarkMode!.Value).IsTrue();
    }

    [Test]
    public async Task ErrorBannerUsesAssertiveLiveRegion()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ISettingsService>(_ => new FailingSaveSettingsService());
        context.JSInterop.Setup<string>("dashStackTheme.get").SetResult("light");

        var cut = context.Render<SettingsPage>();
        await cut.Find("form").SubmitAsync();

        var banner = cut.Find(".ds-settings-banner");
        await Assert.That(banner.GetAttribute("role")).IsEqualTo("alert");
        await Assert.That(banner.GetAttribute("aria-live")).IsEqualTo("assertive");
    }

    [Test]
    public async Task LoadingStatePlacesStatusRoleOnContainerNotHiddenSpinner()
    {
        await using BunitContext context = new();
        TaskCompletionSource<GeneralSettings> loadTcs = new();
        context.Services.AddScoped<ISettingsService>(_ => new DeferredLoadSettingsService(loadTcs.Task));
        context.JSInterop.Setup<string>("dashStackTheme.get").SetResult("light");

        var cut = context.Render<SettingsPage>();

        var loadingContainer = cut.Find(".ds-settings-loading");
        var spinner = loadingContainer.QuerySelector(".spinner-border");
        await Assert.That(loadingContainer.GetAttribute("role")).IsEqualTo("status");
        await Assert.That(spinner).IsNotNull();
        await Assert.That(spinner!.HasAttribute("role")).IsFalse();
        await Assert.That(spinner.GetAttribute("aria-hidden")).IsEqualTo("true");

        loadTcs.SetResult(new GeneralSettings(
            SiteName: "Bright Web",
            Copyright: "All rights reserved@brightweb",
            SeoTitle: "SEO Title",
            SeoDescription: "SEO Description",
            SeoKeywords: "dashboard"));
    }

    [Test]
    public async Task LogoPlaceholderSetsImgRoleOnlyWhenNoPreviewImageIsRendered()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ISettingsService, MockSettingsService>();
        context.JSInterop.Setup<string>("dashStackTheme.get").SetResult("light");

        var cut = context.Render<SettingsPage>();
        var logoCircle = cut.Find(".ds-settings-logo-circle");

        await Assert.That(logoCircle.GetAttribute("role")).IsEqualTo("img");
        await Assert.That(logoCircle.GetAttribute("aria-label")).IsEqualTo("Site logo placeholder");

        var fileInput = cut.FindComponent<Microsoft.AspNetCore.Components.Forms.InputFile>();
        var bytes = Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg'></svg>");
        fileInput.UploadFiles(InputFileContent.CreateFromBinary(bytes, "logo.svg", contentType: "image/svg+xml"));

        logoCircle = cut.Find(".ds-settings-logo-circle");
        await Assert.That(logoCircle.HasAttribute("role")).IsFalse();
        await Assert.That(logoCircle.HasAttribute("aria-label")).IsFalse();
        await Assert.That(logoCircle.QuerySelector("img")).IsNotNull();
    }

    [Test]
    public async Task MainLayoutRendersSettingsAsEnabledNavLink()
    {
        await using BunitContext context = new();
        context.Services.AddBootstrapBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.JSInterop.Setup<string>("dashStackTheme.get").SetResult("light");

        var cut = context.Render<MainLayout>();

        var settingsLink = cut.Find("a.ds-nav-link[href='/settings']");
        await Assert.That(settingsLink.TextContent.Trim()).IsEqualTo("Settings");
        var logoutLink = cut.Find("a.ds-nav-link[href='/login']");
        await Assert.That(logoutLink.TextContent.Trim()).IsEqualTo("Logout");
    }

    [Test]
    public async Task SaveIsDisabledWhileLogoReadIsInProgress()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ISettingsService, MockSettingsService>();
        context.JSInterop.Setup<string>("dashStackTheme.get").SetResult("light");

        var cut = context.Render<SettingsPage>();
        TaskCompletionSource readGate = new();
        var file = new GatedBrowserFile(readGate.Task, "logo.png", "image/png");
        var inputFile = cut.FindComponent<Microsoft.AspNetCore.Components.Forms.InputFile>();
        var onChange = inputFile.Instance.OnChange;
        var args = new Microsoft.AspNetCore.Components.Forms.InputFileChangeEventArgs([file]);

        await Task.WhenAll(
            cut.InvokeAsync(() => onChange.InvokeAsync(args)),
            WaitForSaveDisabledAndReleaseAsync(cut, readGate));

        await Assert.That(cut.Find("button.ds-settings-save-btn").HasAttribute("disabled")).IsFalse();
    }

    private static async Task WaitForSaveDisabledAndReleaseAsync(
        IRenderedComponent<SettingsPage> cut,
        TaskCompletionSource readGate)
    {
        try
        {
            await cut.WaitForAssertionAsync(() =>
            {
                var saveButton = cut.Find("button.ds-settings-save-btn");
                if (!saveButton.HasAttribute("disabled"))
                {
                    throw new InvalidOperationException("Expected save button to be disabled while uploading logo.");
                }
            });
        }
        finally
        {
            readGate.TrySetResult();
        }
    }

    private sealed class FailingSaveSettingsService : ISettingsService
    {
        public Task<GeneralSettings> GetSettingsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new GeneralSettings(
                SiteName: "Bright Web",
                Copyright: "All rights reserved@brightweb",
                SeoTitle: "SEO Title",
                SeoDescription: "SEO Description",
                SeoKeywords: "dashboard"));

        public Task SaveSettingsAsync(GeneralSettings settings, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Simulated save failure.");
    }

    private sealed class DeferredLoadSettingsService(Task<GeneralSettings> loadTask) : ISettingsService
    {
        public Task<GeneralSettings> GetSettingsAsync(CancellationToken cancellationToken = default) =>
            loadTask;

        public Task SaveSettingsAsync(GeneralSettings settings, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class GatedBrowserFile(Task gate, string name, string contentType) : Microsoft.AspNetCore.Components.Forms.IBrowserFile
    {
        public string Name => name;
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public long Size => 4;
        public string ContentType => contentType;

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) =>
            new GatedReadStream(gate);
    }

    private sealed class GatedReadStream(Task gate) : Stream
    {
        private readonly byte[] _data = [137, 80, 78, 71];
        private int _position;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => _data.Length;
        public override long Position
        {
            get => _position;
            set => throw new NotSupportedException();
        }

        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await gate.WaitAsync(cancellationToken);
            var remaining = _data.Length - _position;
            if (remaining <= 0)
            {
                return 0;
            }

            var toCopy = Math.Min(remaining, buffer.Length);
            _data.AsSpan(_position, toCopy).CopyTo(buffer.Span);
            _position += toCopy;
            return toCopy;
        }
    }
}
