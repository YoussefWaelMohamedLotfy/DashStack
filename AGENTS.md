# AGENTS.md

Instructions for AI coding agents working in **DashStack**.

## Overview

DashStack is a .NET 11 Blazor Server admin dashboard built with:
- **UI:** Blazor Server (`InteractiveServer`), BootstrapBlazor `11.2.4`, BootstrapBlazor.BootstrapIcon `11.0.0`
- **Orchestration:** .NET Aspire (`DashStack.AppHost`, `DashStack.ServiceDefaults`)
- **Tests:** TUnit (`1.95.10`) + bUnit (`2.16.3`) running on **Microsoft Testing Platform (MTP)** via `global.json`
- **CI:** GitHub Actions (`.github/workflows/ci.yml`) + Dependabot (`.github/dependabot.yml`)

## Repository Layout

| Path | Purpose |
| --- | --- |
| `DashStack.slnx` | Solution file (includes apps, Aspire, tests, and root config items) |
| `Directory.Build.props` | Shared MSBuild settings (`net11.0`, nullable, implicit usings, `AnalysisMode=all`, `TreatWarningsAsErrors`, `SonarAnalyzer.CSharp`) |
| `Directory.Packages.props` | Central Package Management (`ManagePackageVersionsCentrally`, transitive pinning) |
| `global.json` | Pins .NET SDK `11.0.100` (`rollForward: latestFeature`) and sets MTP as the `dotnet test` runner |
| `.editorconfig` | Formatting, naming, and C# style conventions |
| `src/Apps/DashStack.Blazor` | Blazor Server web application (vertical slices under `Features/`) |
| `src/Aspire/DashStack.AppHost` | Aspire host project (runs health checks at `/health` and `/alive`) |
| `src/Aspire/DashStack.ServiceDefaults` | Shared Aspire telemetry, resilience, and health endpoints |
| `tests/DashStack.Blazor.Tests` | TUnit + bUnit unit and component test project (`OutputType=Exe`, MTP) |
| `.github/workflows/ci.yml` | Restores, verifies `dotnet format`, builds (`Release`), runs MTP tests, publishes, and uploads `dashstack-blazor.tar.gz` |
| `.github/dependabot.yml` | Checks grouped `nuget` and `github-actions` minor/patch updates daily at `09:00` (`Africa/Cairo`) |

## Common Commands

```powershell
# Restore, verify formatting, build, and test (Microsoft Testing Platform)
dotnet restore DashStack.slnx
dotnet format DashStack.slnx --verify-no-changes --no-restore
dotnet build DashStack.slnx --configuration Release --no-restore --nologo
dotnet test --configuration Release --no-build --nologo

# Run via Aspire AppHost
dotnet run --project src/Aspire/DashStack.AppHost

# Publish Blazor app
dotnet publish src/Apps/DashStack.Blazor/DashStack.Blazor.csproj --configuration Release --no-restore --output ./publish --nologo
```

## Architecture & UI Conventions

- Organize features as vertical slices under `src/Apps/DashStack.Blazor/Features/<Page>/<Feature>/` with co-located `.razor.cs` code-behind files and `.razor.css` scoped styles.
- Keep data access and mock data behind service interfaces (e.g., `IDashboardService` / `MockDashboardService`), registered via DI in `Program.cs`.
- Support both light and dark themes via `[data-bs-theme="light"]` and `[data-bs-theme="dark"]` using the `--ds-*` design tokens in `src/Apps/DashStack.Blazor/wwwroot/app.css`. Avoid hardcoded light-only colors for surfaces, borders, or text.
- Respect responsive layout and accessibility (`aria-label`, semantic HTML, keyboard usability, `aria-hidden="true"` on decorative icons).
- Check `InteractiveServer` safety: cancel and dispose `CancellationTokenSource` instances on reload and component disposal (see `DashboardPage.razor.cs`).

## Code Quality & Analyzers

- Do not weaken `Directory.Build.props`, remove `SonarAnalyzer.CSharp`, disable `TreatWarningsAsErrors`, or add broad warning suppressions to pass builds.
- Manage all NuGet package versions centrally in `Directory.Packages.props` (never put `Version="..."` directly in `.csproj` files).
- Follow `.editorconfig` rules: file-scoped namespaces, `System` directives first, 4-space indentation for C#, 2-space indentation for XML/JSON.
- Do not delete, skip, or gut failing tests to make CI green.

## Testing Conventions

- Create test projects under `tests/` with `<OutputType>Exe</OutputType>`, `<IsTestProject>true</IsTestProject>`, and `<IsPackable>false</IsPackable>` so they run natively under Microsoft Testing Platform.
- Instantiate bUnit with `await using BunitContext context = new();` inside each `[Test]` method for safe parallel execution in TUnit.
- In TUnit, `IsEquivalentTo(...)` ignores element ordering by default — pass `CollectionOrdering.Matching` (`TUnit.Assertions.Enums`) whenever sequence order matters.
- Use PascalCase test method names (avoids `CA1707`).

## Git, PRs & CI Rules

- Always work on a feature branch; never commit or push directly to `main`, and never force-push.
- Keep commits focused and verify `dotnet build` and `dotnet test` pass before pushing.
- Leave local-only `.mcp.json` edits and untracked `.alta/` files untouched unless the task explicitly targets them.
- GitHub Actions runs on pushes/PRs to `main`. If recursive CI auto-fix should be skipped for a PR, add the `ci:bypass` label (or `ci:skip-autofix` / `skip-ci-fix`) or include `[skip ci-fix]` / `[ci-bypass]` in the head commit message.
