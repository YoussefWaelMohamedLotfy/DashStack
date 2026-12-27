// Runs the DashStack app via Aspire, opens it in CodeAlta's browser,
// validates light & dark mode rendering against cached Figma design data,
// checks Aspire health / browser console / network errors, and posts a review comment on the PR.
export const meta = {
  name: "pr-visual-qa",
  title: "Aspire + Browser visual QA",
  description: "Starts DashStack via Aspire AppHost, tests the PR in CodeAlta's browser (light & dark mode, console/network errors, Figma match), and posts review comments on the GitHub PR.",
  whenToUse: "After a UI pull request is opened or updated, before final merge.",
  tool: true,
  params: {
    pr: {
      type: "integer",
      description: "Pull request number.",
    },
    route: {
      type: "string",
      description: "App route to verify in browser.",
      default: "/",
    },
    figmaCachePath: {
      type: "string",
      description: "Optional cached Figma data file to compare against.",
      default: ".alta/figma-cache/0_11258.txt",
    },
    postToGitHub: {
      type: "boolean",
      description: "Post the visual QA report as a PR review comment.",
      default: true,
    },
    tier: {
      type: "string",
      description: "Model tier for visual QA session.",
      default: "standard",
    },
  },
  steps: [
    { id: "read", title: "Resolve repo & PR metadata" },
    { id: "qa", title: "Run Aspire, test in browser & compare Figma", after: ["read"] },
    { id: "post", title: "Post QA review comment to PR", after: ["qa"] },
  ],
};

const prNumber = Number(args.pr);
if (!Number.isInteger(prNumber) || prNumber <= 0) {
  throw new Error("pr-visual-qa needs a valid `pr` number.");
}

const route = String(args.route ?? meta.params.route.default);
const figmaCachePath = String(args.figmaCachePath ?? meta.params.figmaCachePath.default);
const postToGitHub = Boolean(args.postToGitHub ?? meta.params.postToGitHub.default);
const tier = String(args.tier ?? meta.params.tier.default);

const prInfo = await step("read", async () => {
  const remoteRes = await tools.shell_command({ command: `git remote get-url origin` });
  const match = /github\.com[:/]([^/\s]+\/[^/\s]+?)(?:\.git)?$/i.exec((remoteRes.stdout ?? "").trim());
  const ownerRepo = match ? match[1] : null;
  if (!ownerRepo) throw new Error("Could not resolve owner/repo from git remote origin.");

  const res = await tools.shell_command({
    command: `gh pr view ${prNumber} --json number,title,url,headRefName,headRefOid`,
  });
  if (res.exitCode !== 0) throw new Error(`gh pr view #${prNumber} failed: ${res.stderr || res.stdout}`);
  return { ownerRepo, meta: JSON.parse(res.stdout) };
});

const qaResult = await step("qa", async () => {
  const s = await session({
    tier,
    worktree: true,
    title: `PR #${prNumber} · Visual QA`,
    subSessions: false,
  });
  try {
    const wtDir = s.worktree.folder;
    const checkout = await tools.shell_command({
      command: [
        `$ErrorActionPreference = 'Stop'`,
        `Set-Location -LiteralPath '${wtDir.replace(/'/g, "''")}'`,
        `git fetch origin '${prInfo.meta.headRefName}'`,
        `git checkout --detach 'origin/${prInfo.meta.headRefName}'`,
      ].join("\n"),
    });
    if (checkout.exitCode !== 0) {
      throw new Error(`Checkout failed: ${checkout.stderr || checkout.stdout}`);
    }

    const report = await s.run(
      [
        `Run visual and functional QA for PR #${prNumber} (${prInfo.meta.title}) in worktree \`${wtDir}\`.`,
        ``,
        `Steps:`,
        `1. Check Aspire orchestration & start the app in the background:`,
        `   - Build first: \`dotnet build DashStack.slnx --nologo\`.`,
        `   - Launch \`src/Aspire/DashStack.AppHost\` (or \`src/Apps/DashStack.Blazor\` if Aspire dashboard/DCP requires interactive port binding) as a background process with logging redirected to a temp file so you can inspect startup logs, errors, and resolved URLs.`,
        `   - Verify \`/health\` and \`/alive\` endpoints respond \`200 Healthy\`.`,
        `2. Open the running app in CodeAlta's browser:`,
        `   - Run \`alta browser activate\`.`,
        `   - Navigate to \`<app-url>${route}\`.`,
        `   - Check browser console messages and failed network requests (CSS/JS bundles, fonts, icons).`,
        `   - Take a snapshot/screenshot in **light mode**, then toggle dark mode (\`data-bs-theme="dark"\`) and verify **dark mode** rendering too.`,
        `3. Compare against the cached Figma design data at \`${figmaCachePath}\` (do NOT call Figma MCP API):`,
        `   - Verify color tokens, typography (\`Nunito Sans\`), sidebar/topbar layout, KPI cards, chart, table, status pills, and dark mode contrast.`,
        `4. Always stop the background Aspire/Blazor process and run \`alta browser close\` + \`alta browser deactivate\` when done.`,
        `5. Do NOT edit code or push commits. Return structured JSON with findings for discussion on PR #${prNumber}.`,
      ].join("\n"),
      {
        schema: {
          type: "object",
          properties: {
            verdict: { type: "string", enum: ["PASS", "NEEDS_ATTENTION"] },
            summary: { type: "string" },
            aspireHealth: { type: "string" },
            consoleErrors: { type: "array", items: { type: "string" } },
            networkErrors: { type: "array", items: { type: "string" } },
            findings: {
              type: "array",
              items: {
                type: "object",
                properties: {
                  area: { type: "string" },
                  severity: { type: "string", enum: ["high", "medium", "low"] },
                  detail: { type: "string" },
                },
                required: ["area", "severity", "detail"],
              },
            },
          },
          required: ["verdict", "summary", "aspireHealth", "consoleErrors", "networkErrors", "findings"],
        },
      }
    );

    return report;
  } finally {
    await s.close();
  }
});

let posted = false;
if (postToGitHub) {
  posted = await step("post", async () => {
    const lines = [
      `## Visual & Aspire QA Report — PR #${prNumber} (\`${qaResult.verdict}\`)`,
      ``,
      `**Route tested:** \`${route}\` · **Aspire health:** ${qaResult.aspireHealth}`,
      ``,
      qaResult.summary,
      ``,
      `**Console errors:** ${qaResult.consoleErrors.length}`,
      qaResult.consoleErrors.length > 0 ? qaResult.consoleErrors.map((e) => `- \`${e}\``).join("\n") : "",
      `**Network errors:** ${qaResult.networkErrors.length}`,
      qaResult.networkErrors.length > 0 ? qaResult.networkErrors.map((e) => `- \`${e}\``).join("\n") : "",
      qaResult.findings.length > 0
        ? `\n### Findings for Discussion\n` +
          qaResult.findings.map((f) => `- **[${f.severity.toUpperCase()}] (${f.area})** — ${f.detail}`).join("\n")
        : `\nNo visual or runtime issues found.`,
      ``,
      `---`,
      `_This QA report was written by [CodeAlta](https://codealta.io)._`,
    ].filter(Boolean).join("\n");

    const bodyPath = `.alta/tmp-pr-${prNumber}-visual-qa.md`;
    await tools.write_file({ path: bodyPath, content: lines });
    try {
      const res = await tools.shell_command({
        command: `gh pr comment ${prNumber} --body-file '${bodyPath}'`,
      });
      if (res.exitCode === 0) {
        await tools.shell_command({
          command: `gh pr edit ${prNumber} --add-label 'review:visual-check'`,
        });
      }
      return res.exitCode === 0;
    } finally {
      await tools.shell_command({ command: `Remove-Item -LiteralPath '${bodyPath}' -ErrorAction SilentlyContinue` });
    }
  });
}

present(`### Visual QA: \`${qaResult.verdict}\` (posted: ${posted})\n${qaResult.summary}`);
return { pr: prNumber, url: prInfo.meta.url, posted, ...qaResult };
