// Single-session DashStack PR reviewer with inline GitHub line comments
// and a bounded auto-fix -> build gate -> push -> re-review loop.
export const meta = {
  name: "pr-review",
  title: "DashStack PR reviewer & fixer",
  description: "Reviews a PR in a single session (no extra parallel threads), posts inline line-level comments on GitHub, and loops fixes with build gates until approved or maxRounds is reached.",
  whenToUse: "When a pull request is opened or updated (via GitHub polling or manual run).",
  tool: true,
  params: {
    pr: {
      type: "integer",
      description: "Pull request number. Parsed from `event` if omitted.",
      optional: true,
    },
    event: {
      type: "string",
      description: "Trigger payload (CodeAlta PR trigger text or JSON webhook event).",
      optional: true,
    },
    autoFix: {
      type: "boolean",
      description: "Automatically apply fixes in an isolated worktree and re-review until satisfied.",
      default: true,
    },
    maxRounds: {
      type: "integer",
      description: "Maximum review/fix rounds to prevent infinite loops (1-5).",
      default: 3,
    },
    postToGitHub: {
      type: "boolean",
      description: "Post inline line-level review comments to GitHub.",
      default: true,
    },
    mergeOnApprove: {
      type: "boolean",
      description: "When verdict is APPROVE, verify the branch is up to date (reporting conflicts without altering functionality), wait for CI checks, squash-merge, and delete the branch.",
      default: true,
    },
    tier: {
      type: "string",
      description: "Model tier for reviewing and fixing sessions.",
      default: "standard",
    },
  },
  steps: [
    { id: "read", title: "Fetch PR metadata & diff" },
    { id: "loop", title: "Review, inline comment & fix loop", after: ["read"] },
    { id: "merge", title: "Sync check, squash-merge & delete branch", after: ["loop"] },
  ],
};

function parsePrNumber(explicit, eventInput) {
  if (Number.isInteger(explicit) && explicit > 0) return explicit;
  if (eventInput && typeof eventInput === "object") {
    const n = Number(eventInput.pr ?? eventInput.number ?? eventInput.pull_request?.number);
    if (Number.isInteger(n) && n > 0) return n;
  }
  const text = String(eventInput ?? "");
  if (text.trim().startsWith("{")) {
    try {
      const parsed = JSON.parse(text);
      const n = Number(parsed.pr ?? parsed.number ?? parsed.pull_request?.number);
      if (Number.isInteger(n) && n > 0) return n;
    } catch {
      // fall through to regex
    }
  }
  const match = /(?:pull|merge) request #(\d+)|"pr"\s*:\s*(\d+)/i.exec(text);
  const n = Number(match?.[1] ?? match?.[2]);
  return Number.isInteger(n) && n > 0 ? n : NaN;
}

// Parse valid right-side line numbers per file from a unified git diff.
// GitHub's review API returns HTTP 422 if an inline comment references a line outside a hunk.
function parseDiffRightLines(diffText) {
  const validLines = new Map();
  let currentFile = null;
  let rightLine = 0;

  for (const raw of String(diffText).split(/\r?\n/)) {
    if (raw.startsWith("+++ b/")) {
      currentFile = raw.slice(6).trim();
      if (!validLines.has(currentFile)) validLines.set(currentFile, new Set());
      continue;
    }
    if (raw.startsWith("+++ /dev/null")) {
      currentFile = null;
      continue;
    }
    const hunk = /^@@ -\d+(?:,\d+)? \+(\d+)(?:,\d+)? @@/.exec(raw);
    if (hunk) {
      rightLine = Number(hunk[1]);
      continue;
    }
    if (!currentFile) continue;
    if (raw.startsWith("+") || raw.startsWith(" ")) {
      validLines.get(currentFile).add(rightLine);
      rightLine += 1;
    }
  }
  return validLines;
}

const prNumber = parsePrNumber(args.pr, args.event);
if (!Number.isInteger(prNumber)) {
  throw new Error("pr-review needs a pull request number (`pr` or an `event` containing it).");
}

const autoFix = Boolean(args.autoFix ?? meta.params.autoFix.default);
const maxRounds = Math.max(1, Math.min(5, Number(args.maxRounds ?? meta.params.maxRounds.default)));
const postToGitHub = Boolean(args.postToGitHub ?? meta.params.postToGitHub.default);
const mergeOnApprove = Boolean(args.mergeOnApprove ?? meta.params.mergeOnApprove.default);
const tier = args.tier ?? meta.params.tier.default;

async function runGhWithRetry(command, maxAttempts = 3) {
  let last = null;
  for (let attempt = 1; attempt <= maxAttempts; attempt += 1) {
    const res = await tools.shell_command({ command });
    if (res.exitCode === 0) return res;
    last = res;
    const msg = `${res.stderr ?? ""} ${res.stdout ?? ""}`;
    const isTransient = /connectex|ETIMEDOUT|ECONNRESET|timeout|502|503|504/i.test(msg);
    if (!isTransient || attempt === maxAttempts) break;
    await sleep("3s");
  }
  return last;
}

const repoMeta = await step("read", async () => {
  // Resolve owner/repo locally from git remote first (zero network calls).
  const remoteRes = await tools.shell_command({
    command: `git remote get-url origin`,
  });
  if (remoteRes.exitCode === 0) {
    const url = remoteRes.stdout.trim();
    const match = /github\.com[:/]([^/\s]+\/[^/\s]+?)(?:\.git)?$/i.exec(url);
    if (match) return match[1];
  }
  const res = await runGhWithRetry(`gh repo view --json nameWithOwner --jq .nameWithOwner`);
  if (res.exitCode !== 0 || !res.stdout.trim()) {
    throw new Error(`Failed to resolve GitHub repo: ${res.stderr || res.stdout}`);
  }
  return res.stdout.trim();
});

async function fetchPrState() {
  const metaCmd = await runGhWithRetry(
    `gh pr view ${prNumber} --json number,title,body,url,headRefName,baseRefName,headRefOid,author`
  );
  if (metaCmd.exitCode !== 0) {
    throw new Error(`gh pr view #${prNumber} failed: ${metaCmd.stderr || metaCmd.stdout}`);
  }
  const diffCmd = await runGhWithRetry(`gh pr diff ${prNumber}`);
  if (diffCmd.exitCode !== 0) {
    throw new Error(`gh pr diff #${prNumber} failed: ${diffCmd.stderr || diffCmd.stdout}`);
  }
  return {
    meta: JSON.parse(metaCmd.stdout),
    diff: diffCmd.stdout.slice(0, 50000),
    diffTruncated: diffCmd.stdout.length > 50000,
    validLines: parseDiffRightLines(diffCmd.stdout),
  };
}

async function replyAndResolveReviewThreads(ownerRepo, prNum, reviewId, commitSha, roundNum) {
  if (!reviewId || !commitSha) return { replied: 0, resolved: 0 };
  const [owner, repo] = ownerRepo.split("/");
  const commentsRes = await runGhWithRetry(
    `gh api 'repos/${ownerRepo}/pulls/${prNum}/reviews/${reviewId}/comments'`
  );
  if (commentsRes.exitCode !== 0) return { replied: 0, resolved: 0 };

  let reviewComments = [];
  try {
    reviewComments = JSON.parse(commentsRes.stdout) ?? [];
  } catch {
    return { replied: 0, resolved: 0 };
  }
  if (!Array.isArray(reviewComments) || reviewComments.length === 0) {
    return { replied: 0, resolved: 0 };
  }

  // Fetch thread node IDs keyed by comment databaseId so we can resolve each thread.
  const query = `query($owner:String!,$repo:String!,$pr:Int!){repository(owner:$owner,name:$repo){pullRequest(number:$pr){reviewThreads(first:100){nodes{id isResolved comments(first:1){nodes{databaseId}}}}}}}`;
  const threadsRes = await runGhWithRetry(
    `gh api graphql -f query='${query}' -f owner='${owner}' -f repo='${repo}' -F pr=${prNum}`
  );
  const threadByCommentId = new Map();
  if (threadsRes.exitCode === 0) {
    try {
      const nodes = JSON.parse(threadsRes.stdout)?.data?.repository?.pullRequest?.reviewThreads?.nodes ?? [];
      for (const t of nodes) {
        const dbId = t?.comments?.nodes?.[0]?.databaseId;
        if (dbId && !t.isResolved) {
          threadByCommentId.set(Number(dbId), t.id);
        }
      }
    } catch {
      // ignore parse failure; replies still proceed
    }
  }

  let replied = 0;
  let resolved = 0;
  const replyText =
    `Addressed in commit \`${commitSha}\` (review round ${roundNum}, \`dotnet build DashStack.slnx\` passed).` +
    `\n\n---\n_This response was written by [CodeAlta](https://codealta.io)._`;
  const replyBodyPath = `.alta/tmp-pr-${prNum}-r${roundNum}-reply.json`;
  await tools.write_file({ path: replyBodyPath, content: JSON.stringify({ body: replyText }) });
  try {
    for (const c of reviewComments) {
      const cid = Number(c.id);
      if (!Number.isInteger(cid)) continue;
      const rep = await runGhWithRetry(
        `gh api -X POST 'repos/${ownerRepo}/pulls/${prNum}/comments/${cid}/replies' --input '${replyBodyPath}'`
      );
      if (rep.exitCode === 0) replied += 1;

      const threadId = threadByCommentId.get(cid);
      if (threadId) {
        const mut = `mutation($id:ID!){resolveReviewThread(input:{threadId:$id}){thread{isResolved}}}`;
        const res = await runGhWithRetry(
          `gh api graphql -f query='${mut}' -f id='${threadId}'`
        );
        if (res.exitCode === 0) resolved += 1;
      }
    }
  } finally {
    await tools.shell_command({ command: `Remove-Item -LiteralPath '${replyBodyPath}' -ErrorAction SilentlyContinue` });
  }
  return { replied, resolved };
}

const footer = "\n\n---\n_This review was written by [CodeAlta](https://codealta.io)._";

const loopResult = await step("loop", async () => {
  const rounds = [];
  let lastVerdict = "REQUEST_CHANGES";
  let prUrl = "";

  for (let round = 1; round <= maxRounds; round += 1) {
    const prState = await fetchPrState();
    prUrl = prState.meta.url;

    const reviewSchema = {
      type: "object",
      properties: {
        verdict: { type: "string", enum: ["APPROVE", "REQUEST_CHANGES"] },
        summary: { type: "string" },
        comments: {
          type: "array",
          items: {
            type: "object",
            properties: {
              path: { type: "string" },
              line: { type: "integer" },
              severity: { type: "string", enum: ["high", "medium", "low"] },
              body: { type: "string" },
            },
            required: ["path", "line", "severity", "body"],
          },
        },
      },
      required: ["verdict", "summary", "comments"],
    };

    const reviewPrompt = [
      `Review PR #${prNumber} (${prState.meta.title}) — Round ${round}/${maxRounds}.`,
      `Evaluate ALL four criteria in this single pass (do NOT edit any files):`,
      `1. **Correctness**: logic bugs, null safety, async cancellation/race conditions, mock-data service boundaries.`,
      `2. **Blazor / BootstrapBlazor 11**: InteractiveServer pitfalls, sidebar/layout state, accessibility, responsive behavior.`,
      `3. **Dark mode**: ensure every surface/text/border/modal honors \`[data-bs-theme="dark"]\` without hardcoded light-only colors.`,
      `4. **Analyzers**: .NET 11, \`Nullable=enable\`, \`AnalysisMode=all\`, \`SonarAnalyzer.CSharp\` rules.`,
      ``,
      `Return concrete, actionable **line-level** comments referencing exact file paths and NEW (right-side) line numbers from the diff.`,
      `Only request changes (\`REQUEST_CHANGES\`) for real high/medium issues. If only minor nits remain or everything is solid, return \`APPROVE\`.`,
      prState.diffTruncated ? `Note: diff truncated to 50,000 characters.` : "",
      ``,
      "```diff",
      prState.diff,
      "```",
    ].filter(Boolean).join("\n");

    // Single review session per round -> no 4-thread clutter!
    const review = await agent(reviewPrompt, {
      tier,
      title: `PR #${prNumber} · Review (R${round})`,
      subSessions: false,
      schema: reviewSchema,
    });

    lastVerdict = review.verdict;
    const inlineComments = [];
    const fallbackNotes = [];

    for (const c of review.comments ?? []) {
      const fileLines = prState.validLines.get(c.path);
      if (fileLines && fileLines.has(c.line)) {
        inlineComments.push({
          path: c.path,
          line: c.line,
          side: "RIGHT",
          body: `**[${c.severity.toUpperCase()}]** ${c.body}`,
        });
      } else {
        fallbackNotes.push(`- \`${c.path}:${c.line}\` **[${c.severity.toUpperCase()}]** — ${c.body}`);
      }
    }

    let posted = false;
    let postedReviewId = null;
    if (postToGitHub) {
      const reviewBody = [
        `## PR #${prNumber} Review — Round ${round}/${maxRounds} (\`${review.verdict}\`)`,
        ``,
        review.summary,
        fallbackNotes.length > 0 ? `\n### Additional Notes (outside diff hunks)\n${fallbackNotes.join("\n")}` : "",
        footer,
      ].filter(Boolean).join("\n");

      const payload = {
        commit_id: prState.meta.headRefOid,
        event: "COMMENT", // GitHub forbids self-approve / self-request-changes on your own PR
        body: reviewBody,
        comments: inlineComments,
      };
      const payloadPath = `.alta/tmp-pr-${prNumber}-r${round}.json`;
      await tools.write_file({ path: payloadPath, content: JSON.stringify(payload, null, 2) });
      try {
        const postRes = await runGhWithRetry(
          `gh api -X POST 'repos/${repoMeta}/pulls/${prNumber}/reviews' --input '${payloadPath}'`
        );
        posted = postRes.exitCode === 0;
        if (posted) {
          try {
            postedReviewId = JSON.parse(postRes.stdout)?.id ?? null;
          } catch {
            postedReviewId = null;
          }
        } else {
          // Retry without inline comments if GitHub rejects line positions (422)
          const fallbackPayload = { ...payload, comments: [] };
          await tools.write_file({ path: payloadPath, content: JSON.stringify(fallbackPayload, null, 2) });
          const retryRes = await runGhWithRetry(
            `gh api -X POST 'repos/${repoMeta}/pulls/${prNumber}/reviews' --input '${payloadPath}'`
          );
          posted = retryRes.exitCode === 0;
        }
      } finally {
        await tools.shell_command({ command: `Remove-Item -LiteralPath '${payloadPath}' -ErrorAction SilentlyContinue` });
      }
    }

    present(
      `### Round ${round}/${maxRounds}: \`${review.verdict}\` (${inlineComments.length} inline comment(s), posted: ${posted})\n${review.summary}`
    );

    const record = {
      round,
      verdict: review.verdict,
      inlineComments: inlineComments.length,
      fallbackComments: fallbackNotes.length,
      posted,
      fixed: false,
      buildPassed: null,
    };
    rounds.push(record);

    if (review.verdict === "APPROVE" || !autoFix || round === maxRounds) {
      break;
    }

    // Apply fixes in an isolated worktree on the PR's head branch
    const fixComments = (review.comments ?? [])
      .map((c, i) => `${i + 1}. \`${c.path}:${c.line}\` [${c.severity}] — ${c.body}`)
      .join("\n");

    const s = await session({
      tier,
      worktree: true,
      title: `PR #${prNumber} · Fix (R${round})`,
      subSessions: false,
    });
    try {
      const wtDir = s.worktree.folder;
      const checkout = await tools.shell_command({
        command: [
          `$ErrorActionPreference = 'Stop'`,
          `Set-Location -LiteralPath '${wtDir.replace(/'/g, "''")}'`,
          `git fetch origin '${prState.meta.headRefName}'`,
          `git checkout --detach 'origin/${prState.meta.headRefName}'`,
        ].join("\n"),
      });
      if (checkout.exitCode !== 0) {
        record.fixError = (checkout.stderr || checkout.stdout).slice(-1000);
        break;
      }

      await s.run(
        [
          `Fix the review findings for PR #${prNumber} (Round ${round}) in this repository.`,
          `Respect \`Directory.Build.props\` (net11, nullable, SonarAnalyzer) and dark mode (\`[data-bs-theme="dark"]\`).`,
          `Do NOT commit or push — the workflow runs the build gate and pushes automatically.`,
          ``,
          `Findings to address:`,
          fixComments,
        ].join("\n")
      );

      // Deterministic build gate (zero model tokens)
      const build = await tools.shell_command({
        command: `Set-Location -LiteralPath '${wtDir.replace(/'/g, "''")}'; dotnet build DashStack.slnx --nologo`,
      });
      record.buildPassed = build.exitCode === 0;
      if (!record.buildPassed) {
        record.fixError = (build.stdout + "\n" + build.stderr).slice(-2000);
        break;
      }

      const push = await tools.shell_command({
        command: [
          `$ErrorActionPreference = 'Stop'`,
          `Set-Location -LiteralPath '${wtDir.replace(/'/g, "''")}'`,
          `$dirty = git status --porcelain`,
          `if (-not $dirty) { Write-Output 'NO_CHANGES'; exit 0 }`,
          `git add -A`,
          `git commit -m 'fix(pr-${prNumber}): address review round ${round}' -m 'Co-authored-by: CodeAlta <noreply@codealta.io>'`,
          `$sha = (git rev-parse --short HEAD).Trim()`,
          `git push origin 'HEAD:${prState.meta.headRefName}'`,
          `Write-Output "PUSHED=true"`,
          `Write-Output "SHA=$sha"`,
        ].join("\n"),
      });
      if (push.exitCode === 0 && (push.stdout ?? "").includes("PUSHED=true")) {
        record.fixed = true;
        const shaMatch = /SHA=([0-9a-f]+)/i.exec(push.stdout ?? "");
        record.commitSha = shaMatch ? shaMatch[1] : null;
        if (postToGitHub && postedReviewId && record.commitSha) {
          const threadRes = await replyAndResolveReviewThreads(
            repoMeta,
            prNumber,
            postedReviewId,
            record.commitSha,
            round
          );
          record.replied = threadRes.replied;
          record.resolved = threadRes.resolved;
        }
      } else {
        break;
      }
    } finally {
      await s.close();
    }
  }

  return { pr: prNumber, url: prUrl, finalVerdict: lastVerdict, rounds };
});

const mergeResult = await step("merge", async () => {
  if (!mergeOnApprove || loopResult.finalVerdict !== "APPROVE") {
    return { merged: false, skipped: true, reason: `Skipped (mergeOnApprove=${mergeOnApprove}, verdict=${loopResult.finalVerdict}).` };
  }

  async function reportPrNote(message) {
    if (!postToGitHub) return;
    const path = `.alta/tmp-pr-${prNumber}-merge-note.md`;
    await tools.write_file({ path, content: `${message}${footer}` });
    try {
      await runGhWithRetry(`gh pr comment ${prNumber} --body-file '${path}'`);
    } finally {
      await tools.shell_command({ command: `Remove-Item -LiteralPath '${path}' -ErrorAction SilentlyContinue` });
    }
  }

  const infoRes = await runGhWithRetry(
    `gh pr view ${prNumber} --json state,mergeable,mergeStateStatus,headRefName,baseRefName,headRefOid`
  );
  if (infoRes.exitCode !== 0) {
    const reason = `Failed to inspect PR #${prNumber} merge status: ${(infoRes.stderr || infoRes.stdout).slice(-1000)}`;
    await reportPrNote(`### Merge Stopped — Status Check Failed\n\n${reason}`);
    return { merged: false, conflict: false, reason };
  }
  let info = JSON.parse(infoRes.stdout);
  if (info.state !== "OPEN") {
    return { merged: false, skipped: true, reason: `PR #${prNumber} is ${info.state}.` };
  }

  if (info.mergeable === "CONFLICTING" || info.mergeStateStatus === "DIRTY") {
    const reason = `Merge conflict detected on \`${info.headRefName}\` → \`${info.baseRefName}\` (mergeable=${info.mergeable}, state=${info.mergeStateStatus}). Aborted without modifying functionality.`;
    await reportPrNote(`### Merge Conflict Detected\n\n${reason}\n\nPlease resolve the conflicts manually.`);
    return { merged: false, conflict: true, reason };
  }

  if (info.mergeStateStatus === "BEHIND") {
    // Update the PR branch cleanly on GitHub without changing functionality or force-pushing.
    const updRes = await runGhWithRetry(`gh pr update-branch ${prNumber}`);
    if (updRes.exitCode !== 0) {
      const reason = `Failed to update \`${info.headRefName}\` from \`${info.baseRefName}\` (likely a conflict). Aborted without modifying functionality.\n\n${(updRes.stderr || updRes.stdout).slice(-1000)}`;
      await reportPrNote(`### Branch Update / Conflict Detected\n\n${reason}`);
      return { merged: false, conflict: true, reason };
    }
    const refreshRes = await runGhWithRetry(`gh pr view ${prNumber} --json headRefOid,headRefName,baseRefName`);
    if (refreshRes.exitCode === 0) {
      info = { ...info, ...JSON.parse(refreshRes.stdout) };
    }
  }

  // Wait for required CI checks on the current head before merging.
  const checksRes = await runGhWithRetry(`gh pr checks ${prNumber} --watch --fail-fast`);
  if (checksRes.exitCode !== 0) {
    const reason = `CI checks did not pass for PR #${prNumber} (${info.headRefOid.slice(0, 7)}): ${(checksRes.stderr || checksRes.stdout).slice(-1200)}`;
    await reportPrNote(`### Merge Stopped — Checks Failed\n\n${reason}`);
    return { merged: false, checksFailed: true, reason };
  }

  const mergeRes = await runGhWithRetry(
    `gh pr merge ${prNumber} --squash --delete-branch --match-head-commit '${info.headRefOid}'`
  );
  if (mergeRes.exitCode !== 0) {
    const reason = `Squash merge refused for PR #${prNumber}: ${(mergeRes.stderr || mergeRes.stdout).slice(-1200)}`;
    await reportPrNote(`### Merge Refused\n\n${reason}\n\nNo code was changed. Please resolve manually.`);
    return { merged: false, conflict: /conflict|out of date|dirty/i.test(reason), reason };
  }

  await tools.shell_command({ command: `git worktree prune` });
  present(`**Merged:** PR #${prNumber} squash-merged and branch \`${info.headRefName}\` deleted.`);
  return { merged: true, head: info.headRefOid, branchDeleted: true };
});

return { ...loopResult, merge: mergeResult };
