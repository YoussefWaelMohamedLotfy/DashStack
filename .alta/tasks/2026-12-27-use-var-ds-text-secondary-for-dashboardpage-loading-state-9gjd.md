---
title: "Use var(--ds-text-secondary) for DashboardPage loading state"
kind: problem
status: pending
created: 2026-12-27
summary: "DashboardPage.razor line 9 uses Bootstrap's .text-secondary class, which stays fixed at #6c757d in dark mode (~2.79:1 contrast against #273142) instead of adapting via var(--ds-text-secondary)."
---

## Why
In `src/Apps/DashStack.Blazor/Features/Dashboard/Overview/DashboardPage.razor` line 9, the loading container uses Bootstrap's `.text-secondary` class, which uses `--bs-secondary-rgb` (fixed `#6c757d`, not overridden under `[data-bs-theme=dark]`), giving ~2.79:1 contrast against `#273142`. This is the same issue just fixed in PR #20 (`197e9f9`) for `TablePage.razor`.

## What to do
Replace `text-secondary` on the loading `<div>` in `DashboardPage.razor` with a scoped CSS class using `color: var(--ds-text-secondary);` in `DashboardPage.razor.css` (or a shared token utility class).

## Where
- `src/Apps/DashStack.Blazor/Features/Dashboard/Overview/DashboardPage.razor` (line 9)
- `src/Apps/DashStack.Blazor/Features/Dashboard/Overview/DashboardPage.razor.css`
