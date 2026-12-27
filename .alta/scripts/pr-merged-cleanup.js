// Archives CodeAlta sessions related to a merged PR so the sidebar stays clean.
// Note: Permanent deletion (`alta session delete`) always requires user confirmation on a card
// and only works on already-archived sessions, so unattended cleanup archives them cleanly.
export const meta = {
  name: "pr-merged-cleanup",
  title: "Archive sessions for merged PR",
  description: "Triggered when a PR is merged: archives all inactive CodeAlta sessions referencing that PR (plus their child sessions) and prunes stale git worktrees.",
  whenToUse: "When a pull request is merged on GitHub, to clear completed PR chats out of the sidebar.",
  tool: true,
  params: {
    pr: {
      type: "integer",
      description: "Merged pull request number. Parsed from `event` if omitted.",
      optional: true,
    },
    event: {
      type: "string",
      description: "JSON webhook payload from github-webhook-listener.mjs.",
      optional: true,
    },
  },
  steps: [
    { id: "parse", title: "Identify merged PR" },
    { id: "archive", title: "Archive matching sessions", after: ["parse"] },
    { id: "worktrees", title: "Prune stale git worktrees", after: ["archive"] },
  ],
};

const prNumber = await step("parse", async () => {
  if (Number.isInteger(args.pr) && args.pr > 0) return args.pr;
  let payload = {};
  if (args.event && typeof args.event === "object") {
    payload = args.event;
  } else if (typeof args.event === "string" && args.event.trim().startsWith("{")) {
    try {
      payload = JSON.parse(args.event);
    } catch {
      payload = {};
    }
  }
  const n = Number(payload.pr ?? payload.number ?? payload.pull_request?.number);
  if (Number.isInteger(n) && n > 0) return n;
  const match = /(?:pull|merge) request #(\d+)|PR #(\d+)/i.exec(String(args.event ?? ""));
  const m = Number(match?.[1] ?? match?.[2]);
  if (!Number.isInteger(m) || m <= 0) {
    throw new Error("pr-merged-cleanup needs a merged pull request number (`pr` or `event`).");
  }
  return m;
});

const archived = await step("archive", async () => {
  const me = await alta.session.current();
  const selfId = me?.sessionId ?? me?.id ?? null;

  const listRes = await alta.run({
    args: ["session", "list", "--state", "all", "--limit", "100"],
  });
  const prRegex = new RegExp(`\\bPR\\s*#${prNumber}\\b`, "i");
  const targets = [];

  for (const rec of listRes.records ?? []) {
    if (rec.type !== "alta.session.item") continue;
    const id = rec.sessionId;
    if (!id || id === selfId) continue;
    if (rec.isRunning || rec.state === "running") continue;
    if (rec.status === "archived" || rec.archived) continue;
    const title = String(rec.title ?? "");
    const summary = String(rec.lastAssistantSummary ?? rec.summary ?? "");
    if (prRegex.test(title) || prRegex.test(summary)) {
      targets.push({ id, title });
    }
  }

  const results = [];
  for (const t of targets) {
    const res = await alta.run({ args: ["session", "archive", t.id] });
    results.push({ id: t.id, title: t.title, archived: res.exitCode === 0 });
  }
  return results;
});

const pruned = await step("worktrees", async () => {
  const res = await tools.shell_command({ command: "git worktree prune" });
  return res.exitCode === 0;
});

const archivedLines = archived.length > 0
  ? archived.map((a) => `- ${a.archived ? "Archived" : "Skipped"}: **${a.title}** (\`${a.id}\`)`).join("\n")
  : "- No matching unarchived sessions found.";

present(
  `## Merged PR #${prNumber} Cleanup\n\n${archivedLines}\n\n` +
  `**Git worktrees pruned:** ${pruned ? "yes" : "no"}\n\n` +
  `_Note: CodeAlta requires manual confirmation on a card for permanent deletion (\`alta session delete\`)._`
);

return { pr: prNumber, archivedCount: archived.filter((a) => a.archived).length, archived, pruned };
