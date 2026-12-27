# DashStack Software Factory (CodeAlta)

Lightweight software factory built on CodeAlta's native **Workflows** (`.alta/scripts/*.js`) and **Automations** (`.alta/config.toml`), inspired by [`cocoar-dev/codealta-factory`](https://github.com/cocoar-dev/codealta-factory):

- **Agents do judgment** (Figma analysis, Blazor implementation, code review, comment triage).
- **Deterministic commands do plumbing** (`dotnet build DashStack.slnx` gate, `git commit/push`, `gh pr create/review/comment`).
- **Parallel pages use isolated git worktrees** so they never collide.

```mermaid
flowchart LR
  F["Figma MCP (cached)"] --> W1["figma-to-pr.js"]
  W1 --> WT["Isolated git worktrees"]
  WT --> G["dotnet build gate"]
  G --> PR["GitHub PR (gh)"]
  PR -->|"pull_request@opened<br/>or ngrok webhook"| W2["pr-review.js"]
  W2 --> R["GitHub PR review"]
  R -->|"Human/review comment<br/>via ngrok webhook"| W3["pr-comment-handler.js"]
  W3 -->|"Fix + build gate<br/>or explain no change"| PR
```

## Files

| File | Purpose |
| --- | --- |
| [figma-to-pr.js](scripts/figma-to-pr.js) | Reads/caches Figma node data, implements pages in parallel worktrees, verifies `dotnet build DashStack.slnx`, and opens PRs. |
| [pr-review.js](scripts/pr-review.js) | Single-session PR reviewer: posts inline line-level comments on GitHub, loops isolated-worktree fixes + build gate + push + re-review, and when approved checks branch sync (reporting conflicts without changing functionality), waits for CI, squash-merges, and deletes the branch. |
| [pr-comment-handler.js](scripts/pr-comment-handler.js) | Evaluates incoming PR comments, applies minimal fixes in a worktree (with build gate) or replies explaining why no change is needed, and resolves threads. |
| [ci-failure-handler.js](scripts/ci-failure-handler.js) | Listens for failed GitHub Actions `workflow_run` events, fetches failed logs via `gh run view --log-failed`, fixes the root cause in a worktree (verified with Release build + MTP tests), and pushes back to the PR recursively until CI passes or is bypassed (`ci:bypass` label / `[skip ci-fix]` commit tag). |
| [pr-visual-qa.js](scripts/pr-visual-qa.js) | Starts DashStack via Aspire AppHost, tests light/dark mode in CodeAlta's browser against cached Figma data, posts QA review comments, and adds `review:visual-check`. |
| [pr-merged-cleanup.js](scripts/pr-merged-cleanup.js) | Archives CodeAlta sessions referencing a merged PR and prunes stale git worktrees. |
| [github-webhook-listener.mjs](hooks/github-webhook-listener.mjs) | Zero-dependency HMAC-verified webhook listener for `ngrok` + CodeAlta `command@` triggers (replaces server-only `webhook` trigger on standalone Desktop). |
| [start-ngrok.ps1](hooks/start-ngrok.ps1) | Starts ngrok using the domain configured in the `DASHSTACK_NGROK_DOMAIN` user environment variable forwarding to port `4567`. |

## Setup for ngrok Webhooks

Because standalone CodeAlta Desktop has no CodeAlta Server (`fleet.noServer`), the built-in `webhook` trigger is unavailable. Instead, `Factory: PR Comment Handler` uses a `command@` trigger running [github-webhook-listener.mjs](hooks/github-webhook-listener.mjs) in `--oneshot` mode.

1. **`GITHUB_WEBHOOK_SECRET`** is stored in CodeAlta Secrets and wired in [.alta/config.toml](config.toml) under `[env]`.
2. **Start ngrok** — enable the **`Factory: ngrok Tunnel`** automation in CodeAlta's **Automations** tab so CodeAlta keeps `ngrok` running (and restarts/stops it automatically). Alternatively, run it manually in a terminal:
   ```powershell
   pwsh .alta/hooks/start-ngrok.ps1
   ```
3. **Configure the GitHub webhook** (`https://github.com/YoussefWaelMohamedLotfy/DashStack/settings/hooks/new`):
   - Payload URL: `https://<DASHSTACK_NGROK_DOMAIN>/webhook/github`
   - Content type: `application/json`
   - Secret: same value as `GITHUB_WEBHOOK_SECRET`
   - Events: **Pull requests**, **Pull request review comments**, **Pull request reviews**, **Issue comments**, **Workflow runs**
4. **Enable the automations** you want in CodeAlta's **Automations** tab (`Ctrl+G Ctrl+M`). Agent-created automations always start disabled.

> **Port note:** The primary ngrok-facing listener runs on port `4567` and forwards `workflow_run` failure webhooks (preserving `X-Hub-Signature-256`) to `Factory: CI Auto-Fix` on `127.0.0.1:4568`, so only one ngrok tunnel is required.

## Bypassing Recursive CI Auto-Fix

`Factory: CI Auto-Fix` runs recursively each time a pushed fix causes GitHub Actions to fail again. To stop or skip it for a PR:

- Add any of these labels to the PR: `ci:bypass`, `ci:skip-autofix`, or `skip-ci-fix`.
- Or include `[skip ci-fix]` or `[ci-bypass]` in the head commit message.

## Figma Free-Plan Caching

Free Starter plans limit Tier-1 REST calls (`GET /v1/files`, `/nodes`, `/images`) to ~20/month. `figma-to-pr.js` checks `.alta/figma-cache/<nodeId>.txt` before calling Figma MCP so re-runs cost zero API calls.

## Visual Factory Canvas (`Cocoar.CodeAlta.Factory` v0.5.0)

Native Elsa-backed Factory workflows live under `.alta/factory/workflows/` and appear directly in CodeAlta's **Factory** canvas (Editor / Runs / Insights):

| Workflow | Purpose |
| --- | --- |
| [dashstack-quality-gates](factory/workflows/dashstack-quality-gates/workflow.json) | Runs `dotnet format --verify-no-changes`, `dotnet build DashStack.slnx --nologo`, and `dotnet test --no-build --nologo` (Microsoft Testing Platform). |
| [dashstack-figma-to-pr](factory/workflows/dashstack-figma-to-pr/workflow.json) | Worktree implement → quality gates → single-pass review → sync-checked labeled PR → Aspire + Browser visual QA → human approval → squash merge + delete branch (reports conflicts without changing functionality). |
| [dashstack-pr-review](factory/workflows/dashstack-pr-review/workflow.json) | PR review → fix → quality gates → branch sync/conflict check → human approval → post review → squash merge + delete branch (reports conflicts without changing functionality). |
| [dashstack-visual-qa](factory/workflows/dashstack-visual-qa/workflow.json) | Standalone Aspire + Browser visual QA against cached Figma data, posting findings as PR comments. |

*(To reload after updates: `alta plugin reload factory`.)*
