using DashStack.Blazor.Features.Inbox.Models;

namespace DashStack.Blazor.Features.Inbox.Services;

public sealed class MockInboxService : IInboxService
{
    private static readonly IReadOnlyList<MailLabelItem> Labels =
    [
        new(MailLabel.Primary, "Primary", "ds-label-primary"),
        new(MailLabel.Social, "Social", "ds-label-social"),
        new(MailLabel.Work, "Work", "ds-label-work"),
        new(MailLabel.Friends, "Friends", "ds-label-friends"),
    ];

    private readonly Lock _gate = new();
    private readonly List<MailMessage> _messages = CreateSeedMessages();
    private int _nextId = 100;

    public IReadOnlyList<MailFolderItem> GetFolders()
    {
        lock (_gate)
        {
            return
            [
                new(MailFolder.Inbox, "Inbox", "bi-envelope", CountForFolder(MailFolder.Inbox)),
                new(MailFolder.Starred, "Starred", "bi-star", _messages.Count(m => m.IsStarred && !m.IsArchived && m.Folder != MailFolder.Bin)),
                new(MailFolder.Sent, "Sent", "bi-send", CountForFolder(MailFolder.Sent)),
                new(MailFolder.Draft, "Draft", "bi-pencil-square", CountForFolder(MailFolder.Draft)),
                new(MailFolder.Spam, "Spam", "bi-exclamation-octagon", CountForFolder(MailFolder.Spam)),
                new(MailFolder.Important, "Important", "bi-bookmark-star", CountForFolder(MailFolder.Important)),
                new(MailFolder.Bin, "Bin", "bi-trash3", CountForFolder(MailFolder.Bin)),
            ];
        }
    }

    public IReadOnlyList<MailLabelItem> GetLabels() => Labels;

    public Task<MailQueryResult> GetMessagesAsync(
        MailFolder folder,
        MailLabel? labelFilter = null,
        string? searchQuery = null,
        int page = 1,
        int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedPageSize = Math.Max(1, pageSize);
        var normalizedQuery = searchQuery?.Trim();

        lock (_gate)
        {
            IEnumerable<MailMessage> query = folder switch
            {
                MailFolder.Starred => _messages.Where(m => m.IsStarred && !m.IsArchived && m.Folder != MailFolder.Bin),
                MailFolder.Bin => _messages.Where(m => m.Folder == MailFolder.Bin),
                _ => _messages.Where(m => m.Folder == folder && !m.IsArchived),
            };

            if (labelFilter.HasValue)
            {
                query = query.Where(m => m.Label == labelFilter.Value);
            }

            if (!string.IsNullOrEmpty(normalizedQuery))
            {
                query = query.Where(m =>
                    m.SenderName.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                    m.SenderEmail.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                    m.Subject.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                    m.Preview.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase));
            }

            var matched = query.ToList();
            var totalCount = matched.Count;
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)normalizedPageSize));
            var safePage = Math.Clamp(page, 1, totalPages);
            var items = matched
                .Skip((safePage - 1) * normalizedPageSize)
                .Take(normalizedPageSize)
                .ToList();

            return Task.FromResult(new MailQueryResult(items, totalCount, safePage, normalizedPageSize));
        }
    }

    public Task<MailMessage?> GetMessageByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            return Task.FromResult(_messages.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.Ordinal)));
        }
    }

    public Task<MailMessage?> ToggleStarAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            var index = FindIndex(id);
            if (index < 0)
            {
                return Task.FromResult<MailMessage?>(null);
            }

            var updated = _messages[index] with { IsStarred = !_messages[index].IsStarred };
            _messages[index] = updated;
            return Task.FromResult<MailMessage?>(updated);
        }
    }

    public Task<MailMessage?> MarkAsReadAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            var index = FindIndex(id);
            if (index < 0)
            {
                return Task.FromResult<MailMessage?>(null);
            }

            var updated = _messages[index] with { IsRead = true };
            _messages[index] = updated;
            return Task.FromResult<MailMessage?>(updated);
        }
    }

    public Task<int> MarkAsReadAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        cancellationToken.ThrowIfCancellationRequested();

        if (ids.Count == 0)
        {
            return Task.FromResult(0);
        }

        lock (_gate)
        {
            var updatedCount = 0;
            for (var i = 0; i < _messages.Count; i++)
            {
                if (ids.Contains(_messages[i].Id) && !_messages[i].IsRead)
                {
                    _messages[i] = _messages[i] with { IsRead = true };
                    updatedCount++;
                }
            }

            return Task.FromResult(updatedCount);
        }
    }

    public Task<int> ArchiveMessagesAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        cancellationToken.ThrowIfCancellationRequested();

        if (ids.Count == 0)
        {
            return Task.FromResult(0);
        }

        lock (_gate)
        {
            var updatedCount = 0;
            for (var i = 0; i < _messages.Count; i++)
            {
                if (ids.Contains(_messages[i].Id) && !_messages[i].IsArchived)
                {
                    _messages[i] = _messages[i] with { IsArchived = true };
                    updatedCount++;
                }
            }

            return Task.FromResult(updatedCount);
        }
    }

    public Task<int> DeleteMessagesAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        cancellationToken.ThrowIfCancellationRequested();

        if (ids.Count == 0)
        {
            return Task.FromResult(0);
        }

        lock (_gate)
        {
            var updatedCount = 0;
            for (var i = _messages.Count - 1; i >= 0; i--)
            {
                if (!ids.Contains(_messages[i].Id))
                {
                    continue;
                }

                if (_messages[i].Folder == MailFolder.Bin)
                {
                    _messages.RemoveAt(i);
                }
                else
                {
                    _messages[i] = _messages[i] with { Folder = MailFolder.Bin, IsArchived = false };
                }

                updatedCount++;
            }

            return Task.FromResult(updatedCount);
        }
    }

    public Task<MailMessage?> AddReplyAsync(string messageId, string body, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(body);
        cancellationToken.ThrowIfCancellationRequested();

        var trimmedBody = body.Trim();
        if (string.IsNullOrEmpty(trimmedBody))
        {
            return Task.FromResult<MailMessage?>(null);
        }

        lock (_gate)
        {
            var index = FindIndex(messageId);
            if (index < 0)
            {
                return Task.FromResult<MailMessage?>(null);
            }

            var message = _messages[index];
            var reply = new MailReply(
                Id: $"r-{++_nextId}",
                AuthorName: "You",
                AuthorEmail: "admin@dashstack.io",
                Body: trimmedBody,
                Timestamp: "Just now");

            var updated = message with
            {
                IsRead = true,
                Replies = [.. message.Replies, reply],
            };

            _messages[index] = updated;
            return Task.FromResult<MailMessage?>(updated);
        }
    }

    public Task<MailMessage> SendMessageAsync(ComposeMailRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var subject = string.IsNullOrWhiteSpace(request.Subject) ? "(No subject)" : request.Subject.Trim();
        var body = request.Body.Trim();
        var preview = body.Length > 72 ? $"{body[..72]}..." : body;

        lock (_gate)
        {
            var message = new MailMessage(
                Id: $"m-{++_nextId}",
                SenderName: "You",
                SenderEmail: "admin@dashstack.io",
                RecipientEmail: request.To.Trim(),
                Subject: subject,
                Preview: preview,
                Body: body,
                Timestamp: "Just now",
                IsRead: true,
                IsStarred: false,
                IsArchived: false,
                Folder: MailFolder.Sent,
                Label: request.Label,
                Replies: []);

            _messages.Insert(0, message);
            return Task.FromResult(message);
        }
    }

    private int CountForFolder(MailFolder folder) =>
        _messages.Count(m => m.Folder == folder && !m.IsArchived);

    private int FindIndex(string id) =>
        _messages.FindIndex(m => string.Equals(m.Id, id, StringComparison.Ordinal));

    private static List<MailMessage> CreateSeedMessages() =>
    [
        new(
            "m-01",
            "Jullu Jalal",
            "jullu.jalal@dashstack.io",
            "admin@dashstack.io",
            "Our Bachelor of Commerce program is ACBSP-accredited",
            "Here is the accreditation summary deck for the upcoming board review meeting.",
            "Hi team,\n\nOur Bachelor of Commerce program is ACBSP-accredited. I attached the summary notes covering curriculum alignment, faculty benchmarks, and student outcome metrics ahead of Friday's board review.\n\nPlease let me know if you need any chart adjustments before we circulate the packet.",
            "8:38 AM",
            false,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Primary,
            [
                new("r-01", "Clara Bennett", "clara.bennett@dashstack.io", "Thanks Jullu — the outcome metrics slide looks crisp and ready to share.", "9:04 AM"),
            ]),
        new(
            "m-02",
            "Minerva Barnett",
            "minerva.barnett@partner.co",
            "admin@dashstack.io",
            "Get Best Advertiser In Your Side Pocket",
            "Campaign pacing is 14% ahead of target across paid social channels.",
            "Hello,\n\nQuick update on the Q4 acquisition campaign: pacing is 14% ahead of target across paid social channels, and cost-per-lead dropped by 8.2% week over week.\n\nLet us know if you would like to shift additional budget into retargeting.",
            "8:13 AM",
            false,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Work,
            []),
        new(
            "m-03",
            "Peter Lewis",
            "peter.lewis@northwind.io",
            "admin@dashstack.io",
            "Vacation Home Rental Success",
            "Sharing the seasonal occupancy forecast and revised booking calendar.",
            "Hi,\n\nI finalized the seasonal occupancy forecast and revised booking calendar for the coastal properties. Peak weekend bookings are already up 22% compared to last quarter.\n\nFeel free to reply with any pricing tweaks.",
            "7:52 PM",
            true,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Friends,
            []),
        new(
            "m-04",
            "Anthony Briggs",
            "anthony.briggs@studio.dev",
            "admin@dashstack.io",
            "Free Classifieds Using Them To Promote Your Stuff Online",
            "Reviewing the design system tokens before the sprint handoff tomorrow.",
            "Hey,\n\nI finished reviewing the updated design system tokens for light and dark surfaces. Contrast ratios pass AA on cards, badges, and interactive buttons.\n\nReady for sprint handoff tomorrow morning.",
            "7:52 PM",
            false,
            true,
            false,
            MailFolder.Inbox,
            MailLabel.Primary,
            []),
        new(
            "m-05",
            "Clifford Morgan",
            "clifford.morgan@acme.org",
            "admin@dashstack.io",
            "Enhance Your Brand Potential With Giant Advertising Blimps",
            "Event launch booth specs and logistics schedule are attached for approval.",
            "Hi team,\n\nThe event launch booth specifications and shipping schedule are ready for final sign-off. Please confirm electrical requirements by Wednesday afternoon.",
            "4:13 PM",
            true,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Social,
            []),
        new(
            "m-06",
            "Lora Houston",
            "lora.houston@contoso.com",
            "admin@dashstack.io",
            "Vacation Home Rental Success",
            "Can we move the quarterly vendor sync to Tuesday at 2 PM?",
            "Hi,\n\nWould it work to move our quarterly vendor sync to Tuesday at 2 PM? Our operations lead will join with updated fulfillment lead times.",
            "11:20 AM",
            false,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Friends,
            []),
        new(
            "m-07",
            "Willie Singleton",
            "willie.singleton@cloudops.io",
            "admin@dashstack.io",
            "Release Checklist for Blazor Server v11.2",
            "Health endpoints and OpenTelemetry exporters passed staging smoke tests.",
            "Team,\n\nAll staging smoke tests passed for Blazor Server v11.2. Health endpoints (/health, /alive) and OpenTelemetry traces are reporting cleanly inside Aspire.",
            "10:05 AM",
            true,
            true,
            false,
            MailFolder.Inbox,
            MailLabel.Work,
            []),
        new(
            "m-08",
            "Hannah Reyes",
            "hannah.reyes@designhub.co",
            "admin@dashstack.io",
            "Updated Avatar Assets and Brand Guidelines",
            "New monochrome and dark-mode friendly logo variants are uploaded.",
            "Hi everyone,\n\nI uploaded the refreshed monochrome and dark-mode friendly logo variants. No layout shifts are needed — drop-in SVG replacements are ready.",
            "Yesterday",
            true,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Primary,
            []),
        new(
            "m-09",
            "Marcus Hale",
            "marcus.hale@finance.io",
            "admin@dashstack.io",
            "Monthly Invoice Reconciliation Report",
            "October payout totals match ledger entries with zero variance.",
            "Hello,\n\nOctober payout totals reconcile cleanly with ledger entries. No manual adjustments are required before closing the month.",
            "Yesterday",
            false,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Work,
            []),
        new(
            "m-10",
            "Nadia Patel",
            "nadia.patel@community.org",
            "admin@dashstack.io",
            "Community Meetup RSVP Summary",
            "142 attendees confirmed for Thursday evening's Lightning Talks.",
            "Hey!\n\nWe hit 142 confirmed RSVPs for Thursday evening's Lightning Talks. Catering and seating charts are locked in.",
            "2 days ago",
            true,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Social,
            []),
        new(
            "m-11",
            "David Kim",
            "david.kim@dashstack.io",
            "admin@dashstack.io",
            "API Rate-Limit Policy Draft",
            "Proposed sliding-window tiers for enterprise and starter keys.",
            "Hi,\n\nI drafted the sliding-window rate-limit tiers for enterprise and starter API keys. Feedback welcome before we publish the changelog note.",
            "3 days ago",
            true,
            true,
            false,
            MailFolder.Inbox,
            MailLabel.Work,
            []),
        new(
            "m-12",
            "Sophia Turner",
            "sophia.turner@friends.net",
            "admin@dashstack.io",
            "Weekend Hiking Trail Photos",
            "Uploaded the full album from Saturday's ridge loop trail.",
            "Hey there,\n\nFinally uploaded the full photo album from Saturday's ridge loop trail. Let me know which shots you want for the shared calendar!",
            "3 days ago",
            true,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Friends,
            []),
        new(
            "m-13",
            "Ethan Brooks",
            "ethan.brooks@vendor.io",
            "admin@dashstack.io",
            "Q1 Hardware Renewal Quote",
            "Revised pricing options for workstation upgrades and docking stations.",
            "Hello,\n\nAttached are the revised pricing options for next quarter's workstation upgrades and USB-C docking stations, including volume discounts.",
            "4 days ago",
            false,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Work,
            []),
        new(
            "m-14",
            "Olivia Grant",
            "olivia.grant@events.co",
            "admin@dashstack.io",
            "Speaker Confirmation: Annual Summit",
            "Thank you for confirming the opening keynote slot.",
            "Hi,\n\nThank you for confirming the opening keynote slot for the Annual Summit. AV check details will follow next week.",
            "5 days ago",
            true,
            false,
            false,
            MailFolder.Inbox,
            MailLabel.Social,
            []),
        new(
            "m-15",
            "You",
            "admin@dashstack.io",
            "finance@dashstack.io",
            "Re: Q4 Budget Approval",
            "Approved the infrastructure and observability budget line items.",
            "Hi team,\n\nApproved the infrastructure and observability budget line items as proposed. Proceed with provisioning.",
            "Yesterday",
            true,
            false,
            false,
            MailFolder.Sent,
            MailLabel.Work,
            []),
        new(
            "m-16",
            "You",
            "admin@dashstack.io",
            "product@dashstack.io",
            "Draft: Release Notes for Dashboard v2",
            "Outline of dark mode improvements and inbox keyboard shortcuts.",
            "Draft notes:\n- Unified --ds-* design tokens across Dashboard and Inbox\n- Full dark slate theme support\n- Keyboard-friendly message navigation",
            "2 days ago",
            true,
            false,
            false,
            MailFolder.Draft,
            MailLabel.Primary,
            []),
        new(
            "m-17",
            "Promo Alerts",
            "deals@unknown-sender.example",
            "admin@dashstack.io",
            "Claim Your Limited Time Voucher",
            "Automated promotional offer flagged as suspicious.",
            "This message was automatically filtered into Spam.",
            "4 days ago",
            false,
            false,
            false,
            MailFolder.Spam,
            MailLabel.Social,
            []),
        new(
            "m-18",
            "Security Team",
            "security@dashstack.io",
            "admin@dashstack.io",
            "Annual Access Review Due Friday",
            "Please confirm repository and production environment permissions.",
            "Hi,\n\nAs part of our quarterly security audit, please confirm repository and production environment permissions by Friday at 5 PM.",
            "6 hours ago",
            false,
            true,
            false,
            MailFolder.Important,
            MailLabel.Primary,
            []),
        new(
            "m-19",
            "Old Newsletter",
            "digest@archive.example",
            "admin@dashstack.io",
            "July Industry Roundup",
            "Archived digest moved to bin.",
            "Old newsletter issue kept in Bin for 30 days.",
            "2 weeks ago",
            true,
            false,
            false,
            MailFolder.Bin,
            MailLabel.Social,
            []),
    ];
}
