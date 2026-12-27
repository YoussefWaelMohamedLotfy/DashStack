// Figma -> Analyze -> Implement -> Build Gate -> PR factory workflow.
// Inspired by cocoar-dev/codealta-factory: agents handle judgment,
// deterministic commands handle build verification and GitHub plumbing.
export const meta = {
  name: "figma-to-pr",
  title: "Figma page to PR factory",
  description: "Reads DashStack Figma frames (cached to protect free-tier API quota), implements each page in an isolated git worktree, runs dotnet build gates, and opens a GitHub PR.",
  whenToUse: "When building one or more Blazor pages from the DashStack Figma design.",
  tool: true,
  params: {
    fileKey: {
      type: "string",
      description: "Figma file key.",
      default: "37nKjUHBlL51ojWiEy1ndJ",
    },
    pages: {
      type: "array",
      items: {
        type: "object",
        properties: {
          name: { type: "string" },
          nodeId: { type: "string" },
          route: { type: "string" },
        },
        required: ["name", "nodeId"],
      },
      description: "Pages to implement. Keep batches small on a Figma Starter plan (~20 Tier-1 REST calls/month).",
      default: [
        { name: "Dashboard", nodeId: "0:11258", route: "/" },
      ],
    },
    concurrency: {
      type: "integer",
      description: "How many pages to implement in parallel using isolated git worktrees (1-4).",
      default: 2,
    },
    baseBranch: {
      type: "string",
      description: "Target branch for pull requests.",
      default: "main",
    },
    dryRun: {
      type: "boolean",
      description: "When true, implements and verifies in worktrees without pushing or opening PRs.",
      default: false,
    },
    tier: {
      type: "string",
      description: "Model tier for analysis and implementation sessions.",
      default: "standard",
    },
  },
  steps: [
    { id: "cache", title: "Load or cache Figma data", each: true },
    { id: "implement", title: "Analyze & implement in worktree", after: ["cache"], each: true },
    { id: "gate", title: "Verify build gate", after: ["implement"], each: true },
    { id: "pr", title: "Commit, push & open PR", after: ["gate"], each: true },
  ],
};

const fileKey = args.fileKey ?? meta.params.fileKey.default;
const pages = Array.isArray(args.pages) && args.pages.length > 0 ? args.pages : meta.params.pages.default;
const limit = Math.max(1, Math.min(4, Number(args.concurrency ?? meta.params.concurrency.default)));
const baseBranch = args.baseBranch ?? meta.params.baseBranch.default;
const dryRun = Boolean(args.dryRun ?? meta.params.dryRun.default);
const tier = args.tier ?? meta.params.tier.default;

function slugify(value) {
  return String(value)
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");
}

function cachePathFor(nodeId) {
  return `.alta/figma-cache/${String(nodeId).replace(/[^a-zA-Z0-9_-]+/g, "_")}.txt`;
}

present(
  `## Figma-to-PR Factory\n` +
  `Processing **${pages.length}** page(s) from \`${fileKey}\` with concurrency **${limit}**` +
  `${dryRun ? " *(dry run — no push/PR)*" : ""}.\n\n` +
  pages.map((p) => `- **${p.name}** (\`${p.nodeId}\`${p.route ? ` → \`${p.route}\`` : ""})`).join("\n")
);

// Step 1: Read cached Figma data if present, otherwise fetch once via Figma MCP and cache it.
const cachedPages = await step("cache", () =>
  parallel(
    pages.map((page) => async () => {
      const path = cachePathFor(page.nodeId);
      try {
        const existing = await tools.read_file({ path });
        return { ...page, cachePath: path, source: "cache", size: existing.content.length };
      } catch {
        const fetched = await mcp.Figma.get_figma_data({
          fileKey,
          nodeId: page.nodeId,
        });
        const text = typeof fetched === "string" ? fetched : JSON.stringify(fetched, null, 2);
        await tools.write_file({ path, content: text });
        return { ...page, cachePath: path, source: "figma-api", size: text.length };
      }
    }),
    { limit: 1 }
  )
);

const results = [];

// Steps 2-4: For each page, run isolated implementation, deterministic build gate, and PR creation.
await parallel(
  cachedPages.map((page, index) => async () => {
    const requested = pages[index];
    if (!page) {
      results.push({ name: requested.name, nodeId: requested.nodeId, status: "failed", stage: "cache" });
      return;
    }

    const slug = slugify(page.name);
    const branch = `feat/page-${slug}`;

    // Step 2: Isolated worktree session for analysis + implementation.
    const impl = await step(`implement`, async () => {
      const s = await session({
        tier,
        worktree: true,
        title: `Implement ${page.name}`,
      });
      try {
        const prompt = [
          `You are implementing the **${page.name}** page for DashStack (Blazor Server + BootstrapBlazor 11 + .NET 11).`,
          ``,
          `1. Read the cached Figma design data at \`${page.cachePath}\` (do NOT call Figma MCP again).`,
          `2. Inspect \`Directory.Build.props\`, \`src/Apps/DashStack.Blazor/Program.cs\`, \`Components/App.razor\`, and existing layouts/styles.`,
          `3. Design the page structure cleanly before editing:`,
          `   - Follow strict .NET 11 + nullable + SonarAnalyzer rules in \`Directory.Build.props\`.`,
          `   - Use BootstrapBlazor components and Bootstrap 5 utility classes.`,
          `   - Support both light and dark mode using Bootstrap's \`data-bs-theme\` and CSS custom properties (no hardcoded light-only surface/text colors).`,
          `   - Put all sample/mock data behind clean service interfaces (e.g. \`Services/\` + \`Models/\`) so a real backend can replace them later.`,
          `   - Route: \`${page.route ?? `/${slug}`}\`.`,
          `4. Keep edits scoped to this page (and shared theme/layout only when genuinely required by this page).`,
          `5. Do NOT commit, push, or open a PR — the factory workflow handles build gates and git/PR steps.`,
          `6. Summarize what you created/modified and any follow-up notes.`,
        ].join("\n");
        const answer = await s.run(prompt);
        return { worktree: s.worktree, answer };
      } finally {
        await s.close();
      }
    });

    if (!impl || !impl.worktree) {
      results.push({ name: page.name, nodeId: page.nodeId, status: "failed", stage: "implement" });
      return;
    }

    const wtDir = impl.worktree.folder;
    const wtBranch = impl.worktree.branch;

    // Step 3: Deterministic build gate (zero model tokens). One targeted fix attempt if it fails.
    let gate = await step("gate", async () => {
      const cmd = `Set-Location -LiteralPath '${wtDir.replace(/'/g, "''")}'; dotnet build DashStack.slnx --nologo`;
      const res = await tools.shell_command({ command: cmd });
      if (res.exitCode === 0) {
        return { passed: true, attempts: 1, output: res.stdout };
      }
      // Single automated fix pass using exact compiler/analyzer output.
      await agent(
        `The build gate failed in worktree \`${wtDir}\` for page **${page.name}**.\n` +
        `Fix every build/analyzer error below in \`${wtDir}\` without disabling analyzers or weakening rules. Do NOT commit or push.\n\n` +
        "```\n" + (res.stdout + "\n" + res.stderr).slice(-8000) + "\n```",
        { tier, title: `Fix build: ${page.name}`, subSessions: false }
      );
      const retry = await tools.shell_command({ command: cmd });
      return { passed: retry.exitCode === 0, attempts: 2, output: retry.stdout + "\n" + retry.stderr };
    });

    if (!gate || !gate.passed) {
      results.push({
        name: page.name,
        nodeId: page.nodeId,
        branch: wtBranch,
        worktree: wtDir,
        status: "build_failed",
        stage: "gate",
      });
      return;
    }

    if (dryRun) {
      results.push({
        name: page.name,
        nodeId: page.nodeId,
        branch: wtBranch,
        worktree: wtDir,
        status: "verified_dry_run",
        stage: "gate",
      });
      return;
    }

    // Step 4: Deterministic git commit, push, and PR creation (zero model tokens).
    const prResult = await step("pr", async () => {
      const safeTitle = `feat(ui): implement ${page.name} page`;
      const prBody = [
        `Implements the **${page.name}** page from Figma node \`${page.nodeId}\`.`,
        ``,
        `- Cached Figma source: \`${page.cachePath}\` (${page.source})`,
        `- Build gate: \`dotnet build DashStack.slnx\` passed (${gate.attempts} attempt(s))`,
        `- Mock data structured for future backend replacement`,
        `- Light & dark mode via \`data-bs-theme\``,
        ``,
        `_This pull request was created by [CodeAlta](https://codealta.io)._`,
      ].join("\n");

      const bodyEscaped = prBody.replace(/'/g, "''");
      const cmd = [
        `$ErrorActionPreference = 'Stop'`,
        `Set-Location -LiteralPath '${wtDir.replace(/'/g, "''")}'`,
        `git status --short`,
        `$dirty = git status --porcelain`,
        `if (-not $dirty) { Write-Output 'NO_CHANGES'; exit 0 }`,
        `git checkout -B '${branch}'`,
        `git add -A`,
        `git commit -m '${safeTitle}' -m 'Co-authored-by: CodeAlta <noreply@codealta.io>'`,
        `git push -u origin '${branch}' --force-with-lease`,
        `$existing = gh pr list --head '${branch}' --json url --jq '.[0].url'`,
        `if ($existing) { Write-Output "PR_URL=$existing"; exit 0 }`,
        `$labels = @('type:feature', 'area:ui', 'theme:dark-mode', 'source:figma', 'factory:automated')`,
        `if ('${slug}' -eq 'dashboard') { $labels += 'area:dashboard' }`,
        `$labelArg = ($labels -join ',')`,
        `$url = gh pr create --base '${baseBranch}' --head '${branch}' --title '${safeTitle}' --label $labelArg --body @'\n${bodyEscaped}\n'@`,
        `Write-Output "PR_URL=$url"`,
      ].join("\n");

      const res = await tools.shell_command({ command: cmd });
      const match = /PR_URL=(https:\/\/\S+)/.exec(res.stdout ?? "");
      if (res.exitCode !== 0) {
        return { ok: false, error: (res.stderr || res.stdout).slice(-2000) };
      }
      if ((res.stdout ?? "").includes("NO_CHANGES")) {
        return { ok: false, error: "No file changes were produced." };
      }
      return { ok: true, branch, url: match ? match[1] : null };
    });

    results.push({
      name: page.name,
      nodeId: page.nodeId,
      branch: prResult?.branch ?? wtBranch,
      prUrl: prResult?.url ?? null,
      status: prResult?.ok ? "pr_opened" : "pr_failed",
      error: prResult?.error ?? null,
    });
  }),
  { limit }
);

const rows = results.map(
  (r) => `| ${r.name} | \`${r.nodeId}\` | ${r.status} | ${r.prUrl ? `[PR](${r.prUrl})` : r.branch ?? "-"} |`
);
present(
  `### Factory Summary\n\n| Page | Node | Status | Branch / PR |\n| --- | --- | --- | --- |\n${rows.join("\n")}`
);

return { fileKey, dryRun, results };
