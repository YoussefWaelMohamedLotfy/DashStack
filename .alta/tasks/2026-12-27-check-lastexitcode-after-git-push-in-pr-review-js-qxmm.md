---
title: "Check $LASTEXITCODE after git push in pr-review.js"
kind: problem
status: pending
created: 2026-12-27
summary: "pr-review.js uses $ErrorActionPreference = 'Stop' without checking $LASTEXITCODE after native git commands, so a rejected push silently prints PUSHED=true and reports a local-only commitSha as pushed."
---

## Why
During PR #6 review run `run-937833`, commit `f7559a5` (all 12 Round 1 fixes) was rejected on `git push` because `origin/feat/page-products` had moved to `7c26f30`. Because PowerShell's `$ErrorActionPreference = 'Stop'` does not throw on non-zero exit codes from native executables like `git`, the script proceeded to print `PUSHED=true` and `SHA=f7559a5`, replied/resolved Round 1 threads referencing an unpushed commit, and Round 2 re-reviewed the stale commit `7c26f30`.

## What to do
In `.alta/scripts/pr-review.js`, check `$LASTEXITCODE -ne 0` after every native `git` call (`git fetch`, `git checkout`, `git add`, `git commit`, `git push`) and throw/exit non-zero immediately (and consider fetching/rebasing onto `origin/<headRefName>` before committing/pushing if it advanced).

## Where
- `.alta/scripts/pr-review.js` (lines 380-430)
