// Handles failed GitHub Actions `workflow_run` events forwarded by the local webhook listener.
// Debugs failed CI logs in an isolated worktree, verifies build + tests locally, pushes the fix
// to the PR branch, and lets the next GitHub Actions run trigger this handler again recursively
// until CI passes or the PR is manually bypassed (`ci:bypass` label or `[skip ci-fix]` commit tag).
export const meta = {
  name: "ci-failure-handler",
  title: "GitHub Actions CI auto-fix handler",
  description: "Triggered when a GitHub Actions workflow fails on a PR. Fetches failed run logs, applies a minimal verified fix in an isolated worktree, and pushes it back to the PR branch recursively until CI passes or is manually bypassed.",
  whenToUse: "Triggered by GitHub Actions workflow_run failure webhooks or manual invocation for a failing PR check.",
  tool: true,
  params: {
    runId: {
      type: "integer",
      description: "GitHub Actions workflow run ID. Parsed from `event` or discovered from the PR branch if omitted.",
      optional: true,
    },
    pr: {
      type: "integer",
      description: "Pull request number. Parsed from `event` or resolved from the workflow run's head branch if omitted.",
      optional: true,
    },
    event: {
      type: "string",
      description: "JSON webhook payload (or wrapped automation output) emitted by .alta/hooks/github-webhook-listener.mjs.",
      optional: true,
    },
    tier: {
      type: "string",
      description: "Model tier for CI debugging and fix sessions.",
      default: "standard",
    },
    maxAttempts: {
      type: "integer",
      description: "Maximum consecutive CI auto-fix pushes per PR before pausing for human review (0 = unlimited).",
      default: 5,
    },
  },
  steps: [
    { id: "inspect", title: "Parse event & fetch CI failure logs" },
    { id: "fix", title: "Debug, fix & verify in worktree", after: ["inspect"] },
    { id: "publish", title: "Push fix & report on PR", after: ["fix"] },
  ],
};

const BYPASS_LABELS = new Set(["ci:bypass", "ci:skip-autofix", "skip-ci-fix"]);
const BYPASS_COMMIT_RE = /\[(?:skip ci-fix|ci-bypass)\]/i;
const MAX_LOG_CHARS = 16000;
const tier = args.tier ?? meta.params.tier.default;
const maxAttempts = Math.max(0, Number(args.maxAttempts ?? meta.params.maxAttempts.default));

function extractEventPayload(rawEvent) {
  if (!rawEvent) return {};
  if (typeof rawEvent === "object") return rawEvent;
  const text = String(rawEvent).trim();
  if (!text) return {};
  if (text.startsWith("{")) {
    try {
      return JSON.parse(text);
    } catch {
      // Fall through to line-by-line extraction for wrapped automation output.
    }
  }
  const lines = text.split(/\r?\n/);
  for (let i = lines.length - 1; i >= 0; i -= 1) {
    const candidate = lines[i].trim();
    if (!candidate.startsWith("{") || !candidate.endsWith("}")) continue;
    try {
      return JSON.parse(candidate);
    } catch {
      // Keep scanning backwards for a valid JSON object line.
    }
  }
  return {};
}

function psEscapeSingle(value) {
  return String(value).replace(/'/g, "''");
}

function parseOwnerRepo(remoteUrl) {
  const match = /github\.com[:/]([^/\s]+\/[^/\s]+?)(?:\.git)?$/i.exec(String(remoteUrl ?? "").trim());
  return match ? match[1] : null;
}

const ctx = await step("inspect", async () => {
  const payload = extractEventPayload(args.event);
  let runId = Number(args.runId ?? payload.runId ?? payload.workflow_run?.id ?? NaN);
  let prNumber = Number(
    args.pr ??
      payload.pr ??
      payload.pullRequests?.[0] ??
      payload.workflow_run?.pull_requests?.[0]?.number ??
      NaN
  );
  let headBranch = String(payload.headBranch ?? payload.workflow_run?.head_branch ?? "").trim();
  let headSha = String(payload.headSha ?? payload.workflow_run?.head_sha ?? "").trim();
  let workflowName = String(payload.workflowName ?? payload.workflow_run?.name ?? "CI").trim();
  let conclusion = String(payload.conclusion ?? payload.workflow_run?.conclusion ?? "failure").trim();
  let htmlUrl = String(payload.htmlUrl ?? payload.workflow_run?.html_url ?? "").trim();

  if (!Number.isInteger(prNumber) || prNumber <= 0) {
    if (headBranch) {
      const listRes = await tools.shell_command({
        command: `gh pr list --head '${psEscapeSingle(headBranch)}' --state open --limit 1 --json number`,
      });
      if (listRes.exitCode === 0) {
        const prs = JSON.parse(listRes.stdout || "[]");
        if (prs[0]?.number) prNumber = Number(prs[0].number);
      }
    }
  }

  if (!Number.isInteger(prNumber) || prNumber <= 0) {
    return {
      skip: true,
      reason: headBranch
        ? `No open PR found for branch '${headBranch}' (workflow run ${Number.isInteger(runId) ? runId : "unknown"}).`
        : "No pull request number or branch found in event payload.",
      prNumber: null,
      runId: Number.isInteger(runId) ? runId : null,
    };
  }

  const prRes = await tools.shell_command({
    command: `gh pr view ${prNumber} --json number,title,url,headRefName,headRefOid,baseRefName,state,labels,comments`,
  });
  if (prRes.exitCode !== 0) {
    throw new Error(`gh pr view #${prNumber} failed: ${prRes.stderr || prRes.stdout}`);
  }
  const prMeta = JSON.parse(prRes.stdout);
  if (prMeta.state !== "OPEN") {
    return { skip: true, reason: `PR #${prNumber} is ${prMeta.state}.`, prNumber, runId: Number.isInteger(runId) ? runId : null };
  }

  const labelNames = (prMeta.labels ?? []).map((l) => String(l.name ?? "").toLowerCase());
  const activeBypassLabel = labelNames.find((name) => BYPASS_LABELS.has(name));
  if (activeBypassLabel) {
    return { skip: true, reason: `Manually bypassed via PR label '${activeBypassLabel}'.`, prNumber, runId: Number.isInteger(runId) ? runId : null };
  }

  const priorAttempts = (prMeta.comments ?? []).filter((c) =>
    String(c?.body ?? "").includes("### CI Auto-Fix Pushed")
  ).length;
  if (maxAttempts > 0 && priorAttempts >= maxAttempts) {
    return {
      skip: true,
      reason: `Reached maxAttempts (${priorAttempts}/${maxAttempts}) for PR #${prNumber}; pausing unattended auto-fix. Add label 'ci:bypass' or run manually with higher maxAttempts.`,
      prNumber,
      runId: Number.isInteger(runId) ? runId : null,
    };
  }

  if (!headBranch) headBranch = prMeta.headRefName;

  if (!Number.isInteger(runId) || runId <= 0) {
    const runsRes = await tools.shell_command({
      command: `gh run list --branch '${psEscapeSingle(headBranch)}' --limit 10 --json databaseId,conclusion,status,headSha,name,url`,
    });
    if (runsRes.exitCode !== 0) {
      throw new Error(`gh run list failed for branch '${headBranch}': ${runsRes.stderr || runsRes.stdout}`);
    }
    const runs = JSON.parse(runsRes.stdout || "[]");
    const failedRun = runs.find(
      (r) =>
        r.status === "completed" &&
        r.headSha === prMeta.headRefOid &&
        ["failure", "timed_out", "startup_failure", "action_required"].includes(String(r.conclusion ?? "").toLowerCase())
    );
    if (!failedRun) {
      return { skip: true, reason: `No failed CI run found for current head commit of PR #${prNumber}.`, prNumber, runId: null };
    }
    runId = Number(failedRun.databaseId);
    headSha = failedRun.headSha;
    workflowName = failedRun.name || workflowName;
    conclusion = failedRun.conclusion || conclusion;
    htmlUrl = failedRun.url || htmlUrl;
  }

  if (headSha && prMeta.headRefOid && headSha !== prMeta.headRefOid) {
    return {
      skip: true,
      reason: `Run #${runId} (${headSha.slice(0, 7)}) was superseded by newer PR commit ${prMeta.headRefOid.slice(0, 7)}.`,
      prNumber,
      runId,
    };
  }

  const remoteRes = await tools.shell_command({ command: `git remote get-url origin` });
  const ownerRepo = remoteRes.exitCode === 0 ? parseOwnerRepo(remoteRes.stdout) : null;
  if (ownerRepo) {
    const msgRes = await tools.shell_command({
      command: `gh api 'repos/${ownerRepo}/commits/${prMeta.headRefOid}' --jq '.commit.message'`,
    });
    if (msgRes.exitCode === 0 && BYPASS_COMMIT_RE.test(msgRes.stdout ?? "")) {
      return {
        skip: true,
        reason: `Manually bypassed via commit message marker on ${prMeta.headRefOid.slice(0, 7)}.`,
        prNumber,
        runId,
      };
    }
  }

  let logRes = await tools.shell_command({
    command: `gh run view ${runId} --log-failed`,
  });
  let rawLogs = `${logRes.stdout ?? ""}\n${logRes.stderr ?? ""}`.trim();
  if (logRes.exitCode !== 0 || !rawLogs) {
    logRes = await tools.shell_command({ command: `gh run view ${runId} --log` });
    rawLogs = `${logRes.stdout ?? ""}\n${logRes.stderr ?? ""}`.trim();
  }
  const logs = rawLogs.length > MAX_LOG_CHARS ? rawLogs.slice(-MAX_LOG_CHARS) : rawLogs;

  return {
    skip: false,
    prNumber,
    prMeta,
    runId,
    workflowName,
    conclusion,
    htmlUrl,
    headBranch,
    headSha: prMeta.headRefOid,
    logs,
    logsTruncated: rawLogs.length > MAX_LOG_CHARS,
  };
});

if (ctx.skip) {
  present(`Skipped CI auto-fix: ${ctx.reason}`);
  return { skipped: true, reason: ctx.reason, pr: ctx.prNumber, runId: ctx.runId };
}

present(
  `## Debugging CI failure on PR #${ctx.prNumber}: ${ctx.prMeta.title}\n` +
  `- Workflow: **${ctx.workflowName}** (\`${ctx.conclusion}\`)\n` +
  `- Run: ${ctx.htmlUrl ? `[#${ctx.runId}](${ctx.htmlUrl})` : `#${ctx.runId}`}\n` +
  `- Head: \`${ctx.headBranch}\` @ \`${ctx.headSha.slice(0, 7)}\``
);

const outcome = await step("fix", async () => {
  const s = await session({
    tier,
    worktree: true,
    title: `PR #${ctx.prNumber} · CI fix (run ${ctx.runId})`,
    subSessions: false,
  });
  try {
    const wtDir = s.worktree.folder;
    const checkout = await tools.shell_command({
      command: [
        `$ErrorActionPreference = 'Stop'`,
        `Set-Location -LiteralPath '${psEscapeSingle(wtDir)}'`,
        `git fetch origin '${psEscapeSingle(ctx.headBranch)}'`,
        `git checkout --detach 'origin/${psEscapeSingle(ctx.headBranch)}'`,
      ].join("\n"),
    });
    if (checkout.exitCode !== 0) {
      throw new Error(`Failed to checkout PR branch '${ctx.headBranch}': ${checkout.stderr || checkout.stdout}`);
    }

    const headCheck = await tools.shell_command({
      command: `Set-Location -LiteralPath '${psEscapeSingle(wtDir)}'; git rev-parse HEAD`,
    });
    const currentWtSha = (headCheck.stdout ?? "").trim();
    if (ctx.headSha && currentWtSha && currentWtSha !== ctx.headSha) {
      return {
        action: "superseded",
        summary: `Branch advanced from \`${ctx.headSha.slice(0, 7)}\` to \`${currentWtSha.slice(0, 7)}\` while preparing the worktree.`,
        worktree: wtDir,
      };
    }

    const decision = await s.run(
      [
        `GitHub Actions workflow **${ctx.workflowName}** failed (conclusion: \`${ctx.conclusion}\`) for PR #${ctx.prNumber} (${ctx.prMeta.title}).`,
        ctx.htmlUrl ? `Run URL: ${ctx.htmlUrl}` : `Run ID: ${ctx.runId}`,
        ``,
        `Task:`,
        `1. Analyze the failed CI logs below and inspect the relevant files in this repository.`,
        `2. Identify the root cause of the failure (build error, analyzer warning/error, failing test, publish/packaging issue, or CI workflow YAML bug).`,
        `3. If this can be fixed in the repository, apply the minimal, clean fix respecting \`Directory.Build.props\` (net11, nullable, AnalysisMode=all, SonarAnalyzer.CSharp) and dark mode (\`data-bs-theme\`). Do NOT delete/skip failing tests, weaken analyzers, or disable checks. Do NOT commit or push.`,
        `4. If the failure is external/unfixable in code (e.g., transient runner outage, missing secret, billing/quota), leave all files untouched and explain why.`,
        `5. Respond with JSON matching the schema.`,
        ``,
        ctx.logsTruncated ? `Note: logs truncated to the last ${MAX_LOG_CHARS} characters.` : "",
        `\`\`\`text`,
        ctx.logs || "(No logs returned by gh run view.)",
        `\`\`\``,
      ].filter(Boolean).join("\n"),
      {
        schema: {
          type: "object",
          properties: {
            action: { type: "string", enum: ["fixed", "no_change"] },
            rootCause: { type: "string" },
            summary: { type: "string" },
          },
          required: ["action", "rootCause", "summary"],
        },
      }
    );

    if (decision.action === "no_change") {
      return { ...decision, worktree: wtDir };
    }

    const dirtyRes = await tools.shell_command({
      command: `Set-Location -LiteralPath '${psEscapeSingle(wtDir)}'; git status --porcelain`,
    });
    if (!(dirtyRes.stdout ?? "").trim()) {
      return {
        ...decision,
        action: "no_change",
        summary: `${decision.summary} (No files were modified in the worktree.)`,
        worktree: wtDir,
      };
    }

    const verify = await tools.shell_command({
      command: [
        `Set-Location -LiteralPath '${psEscapeSingle(wtDir)}'`,
        `dotnet build DashStack.slnx --configuration Release --nologo`,
        `if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }`,
        `dotnet test --configuration Release --no-build --nologo`,
      ].join("\n"),
    });
    if (verify.exitCode !== 0) {
      return {
        ...decision,
        action: "gate_failed",
        gateOutput: `${verify.stdout ?? ""}\n${verify.stderr ?? ""}`.slice(-4000),
        worktree: wtDir,
      };
    }

    return { ...decision, action: "fixed", worktree: wtDir };
  } finally {
    await s.close();
  }
});

const publishResult = await step("publish", async () => {
  let pushed = false;
  let commitSha = null;

  if (outcome.action === "fixed") {
    const pushRes = await tools.shell_command({
      command: [
        `$ErrorActionPreference = 'Stop'`,
        `Set-Location -LiteralPath '${psEscapeSingle(outcome.worktree)}'`,
        `git add -A`,
        `git commit -m 'fix(ci): resolve failure in run ${ctx.runId} for PR #${ctx.prNumber}' -m 'Co-authored-by: CodeAlta <noreply@codealta.io>'`,
        `$sha = (git rev-parse --short HEAD).Trim()`,
        `git push origin 'HEAD:${psEscapeSingle(ctx.headBranch)}'`,
        `Write-Output 'PUSHED=true'`,
        `Write-Output "SHA=$sha"`,
      ].join("\n"),
    });
    if (pushRes.exitCode !== 0) {
      throw new Error(`Push failed: ${pushRes.stderr || pushRes.stdout}`);
    }
    pushed = (pushRes.stdout ?? "").includes("PUSHED=true");
    const shaMatch = /SHA=([0-9a-f]+)/i.exec(pushRes.stdout ?? "");
    commitSha = shaMatch ? shaMatch[1] : null;
  }

  const footer = `\n\n---\n_This response was written by [CodeAlta](https://codealta.io)._`;
  const runLink = ctx.htmlUrl ? `[#${ctx.runId}](${ctx.htmlUrl})` : `#${ctx.runId}`;
  let body;
  if (outcome.action === "fixed" && pushed) {
    body = [
      `### CI Auto-Fix Pushed (${runLink})`,
      ``,
      `**Root cause:** ${outcome.rootCause}`,
      `**Fix:** ${outcome.summary}`,
      `**Commit:** \`${commitSha ?? "latest"}\` on \`${ctx.headBranch}\` (local Release build & MTP tests passed).`,
      ``,
      `GitHub Actions will re-run automatically. If it fails again, auto-fix will run recursively until CI passes. Add the \`ci:bypass\` label (or include \`[skip ci-fix]\` in a commit message) to pause auto-fix.${footer}`,
    ].join("\n");
  } else if (outcome.action === "gate_failed") {
    body = [
      `### CI Auto-Fix Paused — Local Verification Failed (${runLink})`,
      ``,
      `**Root cause:** ${outcome.rootCause}`,
      `**Attempted fix:** ${outcome.summary}`,
      ``,
      `Local \`dotnet build\` / \`dotnet test\` failed so no commit was pushed. Please inspect manually or add the \`ci:bypass\` label.${footer}`,
    ].join("\n");
  } else {
    body = [
      `### CI Auto-Fix Stopped — No Code Change Applied (${runLink})`,
      ``,
      `**Diagnosis:** ${outcome.rootCause ?? outcome.summary}`,
      `${outcome.summary}`,
      ``,
      `No commit was pushed to avoid an empty loop. Re-run the workflow if transient, fix manually, or add the \`ci:bypass\` label.${footer}`,
    ].join("\n");
  }

  const bodyPath = `.alta/tmp-ci-${ctx.prNumber}-${ctx.runId}.md`;
  await tools.write_file({ path: bodyPath, content: body });
  let commented = false;
  try {
    const commentRes = await tools.shell_command({
      command: `gh pr comment ${ctx.prNumber} --body-file '${bodyPath}'`,
    });
    commented = commentRes.exitCode === 0;
  } finally {
    await tools.shell_command({ command: `Remove-Item -LiteralPath '${bodyPath}' -ErrorAction SilentlyContinue` });
  }

  return { pushed, commitSha, commented };
});

present(
  `**Outcome:** \`${outcome.action}\` · pushed: **${publishResult.pushed}** · commented: **${publishResult.commented}**\n\n` +
  `${outcome.summary}`
);
return { pr: ctx.prNumber, runId: ctx.runId, action: outcome.action, ...publishResult };
