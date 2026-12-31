# DashStack

**DashStack** is a .NET 11 Blazor Server admin dashboard built from the [DashStack — Free Admin Dashboard UI Kit (Figma Community)](https://www.figma.com/design/37nKjUHBlL51ojWiEy1ndJ/DashStack---Free-Admin-Dashboard-UI-Kit---Admin---Dashboard-Ui-Kit---Admin-Dashboard--Community-?m=auto&t=BXlE78ZVYAmDCaMR-6) design using **BootstrapBlazor 11**, **.NET Aspire**, and a full **CodeAlta Software Factory** automation pipeline (visual Elsa-backed workflows, isolated git worktrees, automated PR review/comment/CI auto-fix loops, Figma caching, and a custom **Factory Tracker** canvas plugin).

---

## Design Source, Tools & Services

| Category | Tool / Service | Role in DashStack |
| --- | --- | --- |
| **Design Source** | [Figma — DashStack Free Admin Dashboard UI Kit](https://www.figma.com/design/37nKjUHBlL51ojWiEy1ndJ/DashStack---Free-Admin-Dashboard-UI-Kit---Admin---Dashboard-Ui-Kit---Admin-Dashboard--Community-?m=auto&t=BXlE78ZVYAmDCaMR-6) | Source UI kit for layout, typography, colors, and all 16 dashboard pages (cached locally under `.alta/figma-cache/`). |
| **Design Integration** | **Figma MCP** | Extracts node trees, styles, and layout metadata from the Figma file into `.alta/figma-cache/`. |
| **Agentic IDE** | **CodeAlta Desktop & CLI (`alta`)** | Hosts agent sessions, isolated git worktrees, automations, integrated browser QA, secrets, and custom plugins. |
| **Workflow Engine** | **CodeAlta Factory** ([`cocoar-dev/codealta-factory`](https://github.com/cocoar-dev/codealta-factory)) | Elsa-backed visual workflow runner storing run state in `~/.alta/factory/factory.db` (SQLite). |
| **Source Control & PRs** | **GitHub & GitHub CLI (`gh`)** | Hosts the repo, pull requests, inline reviews, labels, comments, checks, and squash-merge automation. |
| **CI/CD** | **GitHub Actions** | Runs restore, `dotnet format`, `Release` build, MTP tests, publish, and artifact upload. |
| **Dependency Updates** | **Dependabot** | Checks grouped NuGet and GitHub Actions minor/patch updates daily. |
| **Webhook Tunneling** | **ngrok** | Forwards GitHub webhook deliveries to the local HMAC-verified listener on port `4567`. |
| **Scripting Runtime** | **Node.js & PowerShell (`pwsh`)** | Runs CodeAlta workflow scripts (`.alta/scripts/*.js`), the webhook listener (`.mjs`), and the tunnel launcher (`.ps1`). |
| **App & Telemetry** | **.NET 11 SDK & .NET Aspire** | Runs `DashStack.Blazor`, health endpoints (`/health`, `/alive`), service discovery, resilience, and OpenTelemetry. |
| **UI Library** | **BootstrapBlazor & Bootstrap Icons** | Provides Blazor Server UI components and icon set styled with `--ds-*` light/dark tokens. |
| **Testing** | **Microsoft Testing Platform (MTP), TUnit & bUnit** | Parallel unit and Blazor component testing (`OutputType=Exe`). |
| **Static Analysis** | **SonarAnalyzer.CSharp** | Enforced with `AnalysisMode=all`, `AnalysisLevel=latest-all`, and `TreatWarningsAsErrors=true`. |
| **Local State** | **SQLite (`Microsoft.Data.Sqlite`)** | Read-only run history queried by the **Factory Tracker** canvas plugin. |

---

## Tech Stack

| Layer | Technology |
| --- | --- |
| **Runtime** | .NET SDK `11.0.100` (`rollForward: latestFeature` via `global.json`), `net11.0`, Nullable & Implicit Usings |
| **UI** | Blazor Server (`InteractiveServer`), BootstrapBlazor `11.2.4`, BootstrapBlazor.BootstrapIcon `11.0.0`, Light/Dark theming via `[data-bs-theme]` |
| **Orchestration** | .NET Aspire (`DashStack.AppHost`, `DashStack.ServiceDefaults`) with `/health` & `/alive` checks, OpenTelemetry, resilience, and service discovery |
| **Testing** | TUnit `1.95.10` + bUnit `2.16.3` running natively on **Microsoft Testing Platform (MTP)** |
| **Code Quality** | `AnalysisMode=all`, `AnalysisLevel=latest-all`, `TreatWarningsAsErrors=true`, `SonarAnalyzer.CSharp` `10.38.0.16364`, `.editorconfig` |
| **Package Mgmt** | Central Package Management (`Directory.Packages.props`) with transitive pinning enabled (includes `YamlDotNet` `18.1.2` security pin for `GHSA-r5w3-c3gf-w53h`) |
| **CI/CD** | GitHub Actions (`.github/workflows/ci.yml`) + daily grouped Dependabot updates (`.github/dependabot.yml`) |
| **Agent Factory** | CodeAlta Workflows (`.alta/scripts/`), Automations (`.alta/config.toml`), Visual Factory v4 (`.alta/factory/workflows/`), and **Factory Tracker** plugin (`.alta/plugins/factory-tracker/`) |

---

## Repository Layout

| Path | Purpose |
| --- | --- |
| `DashStack.slnx` | Solution file (apps, Aspire, tests, and root config items) |
| `Directory.Build.props` | Shared MSBuild settings (`net11.0`, strict analyzers, `TreatWarningsAsErrors`) |
| `Directory.Packages.props` | Central NuGet package versions and transitive pinning |
| `global.json` | Pins .NET SDK `11.0.100` and enables Microsoft Testing Platform |
| `.editorconfig` | Formatting, naming, and C# style conventions |
| `AGENTS.md` / `CLAUDE.md` | Agent instructions and repository conventions |
| `src/Apps/DashStack.Blazor` | Blazor Server app organized as vertical slices under `Features/` |
| `src/Aspire/DashStack.AppHost` | .NET Aspire host project |
| `src/Aspire/DashStack.ServiceDefaults` | Shared telemetry, resilience, service discovery, and health endpoints |
| `tests/DashStack.Blazor.Tests` | TUnit + bUnit unit and component tests (`OutputType=Exe`, MTP) |
| `.alta/` | **CodeAlta Software Factory**: config, visual workflows, scripts, webhook hooks, Figma cache, tasks, and the `factory-tracker` canvas plugin |
| `.github/` | CI workflow, Dependabot config, PR template, and Copilot instructions |

---

## CodeAlta Usage & Software Factory

DashStack uses **CodeAlta** both as its interactive development environment and as an automated software factory inspired by [`cocoar-dev/codealta-factory`](https://github.com/cocoar-dev/codealta-factory):

- **Agents handle judgment** (Figma analysis, Blazor implementation, code review, comment triage, visual QA, root-cause CI fixes).
- **Deterministic commands handle plumbing** (`dotnet format`, `dotnet build`, `dotnet test`, `git` branch/sync/commit/push, `gh` PR/review/comment/merge).
- **Isolated git worktrees** keep parallel tasks and automated fixes from colliding.
- **Branch safety**: automated flows never force-push, never weaken analyzers, and abort cleanly to report conflicts instead of altering functionality.

### End-to-End Flow

```mermaid
flowchart LR
  F["Figma MCP<br/>(.alta/figma-cache)"] --> W1["figma-to-pr<br/>(worktree implement)"]
  W1 --> G["dashstack-quality-gates<br/>(format + build + MTP tests)"]
  G --> R1["Single-pass Review"]
  R1 -->|"pass"| PR["GitHub PR (gh)<br/>with labels"]
  R1 -->|"rework"| W1
  PR --> VQA["Visual QA<br/>(Aspire + Browser,<br/>light & dark mode)"]
  VQA --> APP["Human Approval"]
  APP -->|"approve"| M["Squash Merge &<br/>Delete Branch"]
  APP -->|"rework"| W1
  PR -->|"pull_request@opened"| REV["pr-review.js"]
  PR -->|"review/issue comment<br/>via ngrok :4567"| CH["pr-comment-handler.js"]
  PR -->|"workflow_run failed<br/>forwarded to :4568"| CI["ci-failure-handler.js"]
  CI -->|"fix + gate + push"| PR
  CH -->|"fix + gate + push<br/>or explain"| PR
```

### Visual Factory Workflows (`.alta/factory/workflows/`)

Format-v4 Elsa-backed workflows appear directly in CodeAlta's **Factory** canvas (**Editor / Runs / Insights**):

| Workflow | Source | Summary |
| --- | --- | --- |
| **DashStack Quality Gates** | [workflow.json](.alta/factory/workflows/dashstack-quality-gates/workflow.json) | Reusable subflow running `dotnet format DashStack.slnx --verify-no-changes --no-restore`, `dotnet build DashStack.slnx --nologo`, and `dotnet test --no-build --nologo`. Exposes `pass` and `fail` exits with `summary` and `detail`. |
| **DashStack Figma to PR** | [workflow.json](.alta/factory/workflows/dashstack-figma-to-pr/workflow.json) | Isolated worktree flow (`maxReturns: 3`): `implement` (cached Figma data) → `gates` (`dashstack-quality-gates`) → `review` (single pass: correctness, Blazor/BootstrapBlazor 11, a11y, dark mode, analyzers) → `publish` (base-branch sync check, commit with `Co-authored-by: CodeAlta <noreply@codealta.io>`, labeled PR) → `visual-qa` (Aspire + Browser light/dark check) → `approval` (human wait gate) → `merge` (squash + delete branch). Reports conflicts via `report-conflict` without altering behavior. |
| **DashStack PR Review & Fix** | [workflow.json](.alta/factory/workflows/dashstack-pr-review/workflow.json) | Triggered for PR sources (`sources: ["pr"]`, `maxReturns: 3`): `files` (`gh pr diff --name-only`) → `review` → `fix` ↔ `gates` → `sync-check` ([sync-check.js](.alta/factory/workflows/dashstack-pr-review/sync-check.js)) → `approval` (human wait gate) → `post-review` comment → `merge` (squash + delete branch). Conflict or refusal routes to `report-sync-conflict` / `report-merge-refused` and stops cleanly. |
| **DashStack Visual QA** | [workflow.json](.alta/factory/workflows/dashstack-visual-qa/workflow.json) | Standalone PR visual verification (`sources: ["pr"]`): builds `DashStack.slnx`, starts Aspire (`DashStack.AppHost`), verifies `/health` and `/alive`, opens CodeAlta's browser in light and dark mode (`data-bs-theme="dark"`), compares against `.alta/figma-cache/`, stops background processes and closes the browser, and posts a `visual-qa` PR comment. |

*(Reload the Factory plugin after workflow edits with `alta plugin reload factory`.)*

### CodeAlta Automation Scripts (`.alta/scripts/`)

| Script | Purpose |
| --- | --- |
| [figma-to-pr.js](.alta/scripts/figma-to-pr.js) | Reads/caches Figma node data, implements pages in parallel git worktrees, verifies `dotnet build DashStack.slnx`, and opens labeled PRs. |
| [pr-review.js](.alta/scripts/pr-review.js) | Single-session PR reviewer: posts inline line-level comments, loops isolated-worktree fixes + build gate + push + re-review, checks branch sync when approved, waits for CI, squash-merges, and deletes the branch. |
| [pr-comment-handler.js](.alta/scripts/pr-comment-handler.js) | Triages incoming PR review/issue comments, applies minimal fixes in a worktree (with build gate) or replies explaining why no change is needed, and resolves threads. |
| [ci-failure-handler.js](.alta/scripts/ci-failure-handler.js) | Handles failed GitHub Actions `workflow_run` events, fetches failed logs via `gh run view --log-failed`, fixes the root cause in a worktree (Release build + MTP tests), and pushes recursively until CI passes or is bypassed. |
| [pr-visual-qa.js](.alta/scripts/pr-visual-qa.js) | Runs Aspire AppHost, checks light/dark mode in CodeAlta's browser against cached Figma data, posts QA comments, and adds `review:visual-check`. |
| [pr-merged-cleanup.js](.alta/scripts/pr-merged-cleanup.js) | Archives CodeAlta sessions referencing a merged PR and prunes stale git worktrees. |

### Automations (`.alta/config.toml`)

| Automation | Enabled | Trigger | Target |
| --- | :---: | --- | --- |
| **Factory: Figma to PR** | `false` | Manual | `figma-to-pr` |
| **Factory: PR Review** | `true` | `pull_request` (`opened`) | `pr-review` |
| **Factory: PR Comment Handler** | `true` | `command`: `node .alta/hooks/github-webhook-listener.mjs --oneshot --events=pull_request_review_comment,pull_request_review,issue_comment --forward-events=workflow_run=http://127.0.0.1:4568/webhook/github` | `pr-comment-handler` |
| **Factory: ngrok Tunnel** | `false` | `command`: `pwsh .alta/hooks/start-ngrok.ps1` | Keeps ngrok running on `$env:DASHSTACK_NGROK_DOMAIN` → port `4567` |
| **Factory: CI Auto-Fix** | `true` | `command`: `node .alta/hooks/github-webhook-listener.mjs --oneshot --events=workflow_run --port=4568` | `ci-failure-handler` |

Session archive policies in [.alta/config.toml](.alta/config.toml) retain `keep_last = 2` sessions for **Factory: PR Review**, **Factory: PR Comment Handler**, and **Factory: CI Auto-Fix**.

### Local Webhook Setup (`ngrok`)

Standalone CodeAlta Desktop has no CodeAlta Server (`fleet.noServer`), so webhooks use a zero-dependency HMAC-SHA256 verified Node listener in `--oneshot` mode:

- **Listener**: [github-webhook-listener.mjs](.alta/hooks/github-webhook-listener.mjs) (listens on port `4567` and forwards `workflow_run` events with `X-Hub-Signature-256` preserved to `127.0.0.1:4568`, so only one tunnel is needed).
- **Tunnel script**: [start-ngrok.ps1](.alta/hooks/start-ngrok.ps1) (reads `$env:DASHSTACK_NGROK_DOMAIN`).
- **Secret**: `GITHUB_WEBHOOK_SECRET` stored in CodeAlta Secrets and mapped in `[env]` of `.alta/config.toml`.
- **GitHub webhook events**: **Pull requests**, **Pull request review comments**, **Pull request reviews**, **Issue comments**, **Workflow runs**.
- **Bypass recursive CI auto-fix**:
  - Add PR label `ci:bypass`, `ci:skip-autofix`, or `skip-ci-fix`, **or**
  - Include `[skip ci-fix]` or `[ci-bypass]` in the head commit message.

### Factory Tracker Canvas Plugin (`.alta/plugins/factory-tracker/`)

A custom CodeAlta Desktop source plugin that provides a live **Factory Tracker** tab inside CodeAlta:

- **Files**: [plugin.cs](.alta/plugins/factory-tracker/plugin.cs) and [tracker.js](.alta/plugins/factory-tracker/ui/tracker.js).
- **Data source**: reads `~/.alta/factory/factory.db` (respecting `FACTORY_HOME` if set) directly in read-only mode (`Mode=ReadOnly`) via `Microsoft.Data.Sqlite` — no external process spawning.
- **Real-time updates**: polls every 3 seconds when **Live** is active and pushes updates to open tabs via `tracker.watch` RPC streaming.
- **UI**: KPI `StatTile` cards (**Total Runs**, **In Progress**, **Under Review**, **Completed**), 3-column **Board** view, **Status Chart** (ECharts), **Refresh** and **Pause / Resume** controls.
- **Commands**: Command Palette → **Factory Tracker: open**, or `alta factory-tracker open`.
- **RPC handlers** (lowercase per CodeAlta rules): `tracker.get`, `tracker.refresh`, `tracker.toggle_live`, `tracker.watch`.

### Figma Free-Plan Caching (`.alta/figma-cache/`)

To protect Starter-plan Tier-1 REST API quotas (~20 calls/month), `figma-to-pr.js` and the Factory workflows read cached node responses from the [DashStack Figma file](https://www.figma.com/design/37nKjUHBlL51ojWiEy1ndJ/DashStack---Free-Admin-Dashboard-UI-Kit---Admin---Dashboard-Ui-Kit---Admin-Dashboard--Community-?m=auto&t=BXlE78ZVYAmDCaMR-6) before calling Figma MCP:

- `0_1_depth2.txt`
- `0_9001.txt`
- `0_10439.txt`
- `0_10693.txt`
- `0_11258.txt`

### Tracked Follow-up Tasks (`.alta/tasks/`)

Verified follow-up items discovered during automation/UI work are stored under `.alta/tasks/`, including:
- `check-lastexitcode-after-git-push-in-pr-review-js-qxmm`
- `handle-multiple-webhook-json-lines-in-pr-comment-handler-bntb`
- `use-var-ds-text-secondary-for-dashboardpage-loading-state-9gjd`

---

## Implemented Blazor Pages & Features

All 16 routes are wired in `MainLayout` and organized as vertical slices under `src/Apps/DashStack.Blazor/Features/`:

| Feature Slice | Route(s) | Delivered In |
| --- | --- | --- |
| `Dashboard` | `/` | PR #1 (theme, dark mode, KPI cards, sales chart, deals table) |
| `Products` | `/products` | PR #6 |
| `Favorites` | `/favorites` | PR #7 |
| `Pricing` | `/pricing` | PR #8 |
| `ProductStock` | `/stock` | PR #9 |
| `Inbox` | `/inbox` | PR #10 |
| `OrderLists` | `/orders` | PR #11 |
| `Contact` | `/contact` | PR #12 |
| `ToDo` | `/todo` | PR #13 |
| `Calendar` | `/calendar` | PR #14 |
| `UIElements` | `/ui-elements` | PR #15 |
| `Invoice` | `/invoice` | PR #16 |
| `Team` | `/team` | PR #17 |
| `Settings` | `/settings` | PR #18 |
| `Auth` | `/login`, `/register`, `/forgot-password` | PR #19 |
| `Table` | `/table` | PR #20 |
| Navigation wiring | Sidebar | PR #21 (enabled all 16 routes) |

Each feature keeps mock data behind service interfaces (`I*Service` / `Mock*Service`) registered via DI in `src/Apps/DashStack.Blazor/Program.cs`, with co-located `.razor.cs` code-behind and `.razor.css` scoped styles. Light and dark modes use `--ds-*` design tokens in `src/Apps/DashStack.Blazor/wwwroot/app.css`.

---

## Delivered Workflows & Milestone History

| Milestone | Details |
| --- | --- |
| **Foundation & CI** (`#1`–`#2`) | BootstrapBlazor theme & dark mode, Dashboard page, TUnit/bUnit MTP test project, and GitHub Actions CI pipeline. |
| **UI Pages** (`#6`–`#21`) | All 15 additional DashStack pages + Auth flows + full sidebar navigation wiring. |
| **Dependency Updates** (`#3`–`#5`) | Dependabot bumps for `actions/checkout` (`v7`), `actions/setup-dotnet` (`v6`), and `actions/upload-artifact` (`v7`). |
| **Shared CodeAlta Factory** (`24e1ab1`) | Shared all 4 visual Factory v4 workflows, 6 automation scripts, ngrok webhook listener, `.alta/config.toml`, and cached Figma node payloads. |
| **Factory Tracker Plugin** (`215234d`, `e1e60e5`) | Added the live CodeAlta Canvas plugin (`.alta/plugins/factory-tracker/`) reading `~/.alta/factory/factory.db` in read-only mode. |

---

## Getting Started & Common Commands

```powershell
# Restore dependencies
dotnet restore DashStack.slnx

# Verify formatting (.editorconfig)
dotnet format DashStack.slnx --verify-no-changes --no-restore

# Build solution (Release, TreatWarningsAsErrors + SonarAnalyzer)
dotnet build DashStack.slnx --configuration Release --no-restore --nologo

# Run unit & bUnit component tests (Microsoft Testing Platform)
dotnet test --configuration Release --no-build --nologo

# Run locally via .NET Aspire AppHost (/health and /alive)
dotnet run --project src/Aspire/DashStack.AppHost

# Publish Blazor app
dotnet publish src/Apps/DashStack.Blazor/DashStack.Blazor.csproj --configuration Release --no-restore --output ./publish --nologo
```

---

## CI/CD & Dependency Updates

- **GitHub Actions** ([ci.yml](.github/workflows/ci.yml)) runs on pushes/PRs to `main` and `workflow_dispatch`:
  1. Checkout & setup .NET SDK from `global.json`
  2. `dotnet restore DashStack.slnx`
  3. `dotnet format DashStack.slnx --verify-no-changes --no-restore`
  4. `dotnet build DashStack.slnx --configuration Release --no-restore --nologo`
  5. `dotnet test --configuration Release --no-build --nologo` (MTP)
  6. `dotnet publish` → `dashstack-blazor.tar.gz` uploaded as `dashstack-blazor-release` (14-day retention)
- **Dependabot** ([dependabot.yml](.github/dependabot.yml)) checks grouped minor/patch updates for `nuget` and `github-actions` daily at `09:00` (`Africa/Cairo`).

---

## Conventions

- Work on a feature branch; never commit/push directly to `main` and never force-push.
- Do not weaken `Directory.Build.props`, remove `SonarAnalyzer.CSharp`, disable `TreatWarningsAsErrors`, or skip/delete failing tests.
- Keep all NuGet versions in `Directory.Packages.props`.
- Use `--ds-*` tokens for surfaces, borders, and text across both `[data-bs-theme="light"]` and `[data-bs-theme="dark"]`.
- For TUnit + bUnit tests: instantiate `await using BunitContext context = new();` per `[Test]`, use PascalCase test names (`CA1707`), and pass `CollectionOrdering.Matching` when sequence order matters.
