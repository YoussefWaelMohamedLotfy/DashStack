// Zero-dependency local GitHub webhook listener for ngrok + CodeAlta `command@` automations.
//
// Why this exists:
// Standalone CodeAlta Desktop has no CodeAlta Server (`fleet.noServer`), so the built-in
// `webhook` trigger is unavailable. Running this script via `command@` gives instant
// HMAC-verified webhook triggers over ngrok: when a matching GitHub event arrives,
// this script prints a normalized JSON payload to stdout and exits 0 (CodeAlta then
// fires the automation session with that payload and restarts the listener).
//
// Usage:
//   GITHUB_WEBHOOK_SECRET=... node .alta/hooks/github-webhook-listener.mjs --oneshot --events=pull_request
//   GITHUB_WEBHOOK_SECRET=... node .alta/hooks/github-webhook-listener.mjs --oneshot --events=pull_request_review_comment,pull_request_review,issue_comment --forward-events=workflow_run=http://127.0.0.1:4568/webhook/github
//   GITHUB_WEBHOOK_SECRET=... node .alta/hooks/github-webhook-listener.mjs --oneshot --events=workflow_run --port=4568
//   node .alta/hooks/github-webhook-listener.mjs --check

import crypto from "node:crypto";
import http from "node:http";

const CODEALTA_FOOTER_RE = /_This .+ was written by \[CodeAlta\]\(https:\/\/codealta\.io\)\._/i;
const CI_FAILURE_CONCLUSIONS = new Set(["failure", "timed_out", "startup_failure", "action_required"]);

function parseForwardEvents(spec) {
  const map = new Map();
  if (!spec) return map;
  for (const entry of String(spec).split(",")) {
    const idx = entry.indexOf("=");
    if (idx <= 0) continue;
    const eventName = entry.slice(0, idx).trim();
    const targetUrl = entry.slice(idx + 1).trim();
    if (!eventName || !targetUrl) continue;
    if (!map.has(eventName)) map.set(eventName, []);
    map.get(eventName).push(targetUrl);
  }
  return map;
}

function parseArgs(argv) {
  const opts = {
    port: Number(process.env.PORT ?? 4567),
    host: process.env.HOST ?? "127.0.0.1",
    path: "/webhook/github",
    events: ["pull_request", "pull_request_review_comment", "pull_request_review", "issue_comment"],
    forwardEvents: new Map(),
    oneshot: false,
    check: false,
  };
  for (const arg of argv) {
    if (arg === "--oneshot") opts.oneshot = true;
    else if (arg === "--check") opts.check = true;
    else if (arg.startsWith("--port=")) opts.port = Number(arg.slice(7));
    else if (arg.startsWith("--host=")) opts.host = arg.slice(7);
    else if (arg.startsWith("--path=")) opts.path = arg.slice(7);
    else if (arg.startsWith("--events=")) {
      opts.events = arg.slice(9).split(",").map((s) => s.trim()).filter(Boolean);
    } else if (arg.startsWith("--forward-events=")) {
      opts.forwardEvents = parseForwardEvents(arg.slice(17));
    }
  }
  return opts;
}

function verifySignature(rawBody, signatureHeader, secret) {
  if (!secret || typeof signatureHeader !== "string" || !signatureHeader.startsWith("sha256=")) {
    return false;
  }
  const expected = "sha256=" + crypto.createHmac("sha256", secret).update(rawBody).digest("hex");
  const a = Buffer.from(expected, "utf8");
  const b = Buffer.from(signatureHeader, "utf8");
  return a.length === b.length && crypto.timingSafeEqual(a, b);
}

function forwardRawWebhook(targets, rawBody, headers) {
  for (const target of targets) {
    let url;
    try {
      url = new URL(target);
    } catch {
      console.error(`Invalid forward URL: ${target}`);
      continue;
    }
    const req = http.request(
      {
        protocol: url.protocol,
        hostname: url.hostname,
        port: url.port || 80,
        path: url.pathname + url.search,
        method: "POST",
        timeout: 2000,
        headers: {
          "content-type": headers["content-type"] ?? "application/json",
          "content-length": rawBody.length,
          "x-github-event": String(headers["x-github-event"] ?? ""),
          "x-hub-signature-256": String(headers["x-hub-signature-256"] ?? ""),
        },
      },
      (res) => res.resume()
    );
    req.on("timeout", () => req.destroy());
    req.on("error", (err) => {
      console.error(`Forward to ${target} failed: ${err.message}`);
    });
    req.write(rawBody);
    req.end();
  }
}

function normalizeEvent(eventName, payload) {
  if (!payload || typeof payload !== "object") return null;

  if (eventName === "pull_request") {
    const isOpen = payload.action === "opened" || payload.action === "reopened" || payload.action === "ready_for_review";
    const isMerged = payload.action === "closed" && Boolean(payload.pull_request?.merged);
    if (!isOpen && !isMerged) return null;
    return {
      event: eventName,
      action: isMerged ? "merged" : payload.action,
      merged: isMerged,
      pr: payload.pull_request?.number ?? payload.number,
      title: payload.pull_request?.title ?? "",
      url: payload.pull_request?.html_url ?? "",
      headRef: payload.pull_request?.head?.ref ?? "",
      baseRef: payload.pull_request?.base?.ref ?? "",
      sender: payload.sender?.login ?? "",
    };
  }

  if (eventName === "pull_request_review_comment") {
    if (payload.action !== "created") return null;
    const body = payload.comment?.body ?? "";
    if (!body.trim() || CODEALTA_FOOTER_RE.test(body)) return null;
    return {
      event: eventName,
      action: payload.action,
      pr: payload.pull_request?.number,
      sender: payload.sender?.login ?? "",
      comment: {
        id: payload.comment?.id,
        user: payload.comment?.user?.login ?? "",
        body,
        path: payload.comment?.path ?? null,
        line: payload.comment?.line ?? payload.comment?.original_line ?? null,
      },
    };
  }

  if (eventName === "pull_request_review") {
    if (payload.action !== "submitted") return null;
    const body = payload.review?.body ?? "";
    if (!body.trim() || CODEALTA_FOOTER_RE.test(body)) return null;
    return {
      event: eventName,
      action: payload.action,
      pr: payload.pull_request?.number,
      sender: payload.sender?.login ?? "",
      review: {
        id: payload.review?.id,
        state: payload.review?.state ?? "",
        user: payload.review?.user?.login ?? "",
        body,
      },
    };
  }

  if (eventName === "issue_comment") {
    if (payload.action !== "created" || !payload.issue?.pull_request) return null;
    const body = payload.comment?.body ?? "";
    if (!body.trim() || CODEALTA_FOOTER_RE.test(body)) return null;
    return {
      event: eventName,
      action: payload.action,
      pr: payload.issue?.number,
      sender: payload.sender?.login ?? "",
      comment: {
        id: payload.comment?.id,
        user: payload.comment?.user?.login ?? "",
        body,
        path: null,
        line: null,
      },
    };
  }

  if (eventName === "workflow_run") {
    if (payload.action !== "completed") return null;
    const run = payload.workflow_run;
    const conclusion = String(run?.conclusion ?? "").toLowerCase();
    if (!run?.id || !CI_FAILURE_CONCLUSIONS.has(conclusion)) return null;
    const pullRequests = Array.isArray(run.pull_requests)
      ? run.pull_requests.map((pr) => pr?.number).filter((n) => Number.isInteger(n) && n > 0)
      : [];
    return {
      event: eventName,
      action: payload.action,
      conclusion,
      runId: run.id,
      runAttempt: run.run_attempt ?? 1,
      workflowName: run.name ?? "",
      headBranch: run.head_branch ?? "",
      headSha: run.head_sha ?? "",
      htmlUrl: run.html_url ?? "",
      pullRequests,
      pr: pullRequests[0] ?? null,
      repository: payload.repository?.full_name ?? "",
      sender: payload.sender?.login ?? "",
    };
  }

  return null;
}

const opts = parseArgs(process.argv.slice(2));

if (opts.check) {
  const sample = Buffer.from(JSON.stringify({ action: "opened", pull_request: { number: 42 } }));
  const sig = "sha256=" + crypto.createHmac("sha256", "test-secret").update(sample).digest("hex");
  const ok = verifySignature(sample, sig, "test-secret") && !verifySignature(sample, "sha256=bad", "test-secret");
  const normalized = normalizeEvent("pull_request", JSON.parse(sample.toString("utf8")));
  const selfFiltered = normalizeEvent("issue_comment", {
    action: "created",
    issue: { number: 42, pull_request: {} },
    comment: { body: "Done\n\n_This response was written by [CodeAlta](https://codealta.io)._" },
  });
  const wfFailed = normalizeEvent("workflow_run", {
    action: "completed",
    workflow_run: {
      id: 999,
      name: "CI",
      conclusion: "failure",
      head_branch: "feat/demo",
      head_sha: "abc123",
      html_url: "https://github.com/owner/repo/actions/runs/999",
      pull_requests: [{ number: 7 }],
    },
    repository: { full_name: "owner/repo" },
  });
  const wfPassed = normalizeEvent("workflow_run", {
    action: "completed",
    workflow_run: { id: 1000, conclusion: "success" },
  });
  const parsedForward = parseForwardEvents("workflow_run=http://127.0.0.1:4568/webhook/github");
  if (
    !ok ||
    normalized?.pr !== 42 ||
    selfFiltered !== null ||
    wfFailed?.runId !== 999 ||
    wfFailed?.pr !== 7 ||
    wfPassed !== null ||
    parsedForward.get("workflow_run")?.[0] !== "http://127.0.0.1:4568/webhook/github"
  ) {
    console.error("Self-check failed");
    process.exit(1);
  }
  console.log(
    JSON.stringify({
      status: "ok",
      events: opts.events,
      forwardEvents: Object.fromEntries(opts.forwardEvents),
      port: opts.port,
      path: opts.path,
    })
  );
  process.exit(0);
}

const secret = process.env.GITHUB_WEBHOOK_SECRET ?? "";
if (!secret) {
  console.error("GITHUB_WEBHOOK_SECRET is required (configure it in CodeAlta Secrets & project .alta/config.toml [env]).");
  process.exit(2);
}

const eventSet = new Set(opts.events);
const server = http.createServer((req, res) => {
  if (req.method === "GET" && req.url === "/health") {
    res.writeHead(200, { "content-type": "application/json" });
    res.end(
      JSON.stringify({
        ok: true,
        events: opts.events,
        forwardEvents: Object.fromEntries(opts.forwardEvents),
      })
    );
    return;
  }

  if (req.method !== "POST" || (req.url ?? "").split("?")[0] !== opts.path) {
    res.writeHead(404);
    res.end("Not Found");
    return;
  }

  const chunks = [];
  req.on("data", (chunk) => chunks.push(chunk));
  req.on("end", () => {
    const rawBody = Buffer.concat(chunks);
    const sig = req.headers["x-hub-signature-256"];
    if (!verifySignature(rawBody, sig, secret)) {
      res.writeHead(401);
      res.end("Invalid signature");
      return;
    }

    const eventName = String(req.headers["x-github-event"] ?? "");
    if (eventName === "ping") {
      res.writeHead(200, { "content-type": "application/json" });
      res.end(JSON.stringify({ pong: true }));
      return;
    }

    let payload;
    try {
      payload = JSON.parse(rawBody.toString("utf8"));
    } catch {
      res.writeHead(400);
      res.end("Invalid JSON");
      return;
    }

    const forwardTargets = opts.forwardEvents.get(eventName) ?? [];
    if (forwardTargets.length > 0) {
      forwardRawWebhook(forwardTargets, rawBody, req.headers);
    }

    if (!eventSet.has(eventName)) {
      res.writeHead(202, { "content-type": "application/json" });
      res.end(
        JSON.stringify(
          forwardTargets.length > 0
            ? { forwarded: true, targets: forwardTargets.length }
            : { ignored: true, reason: "event_filtered" }
        )
      );
      return;
    }

    const normalized = normalizeEvent(eventName, payload);
    if (!normalized) {
      res.writeHead(202, { "content-type": "application/json" });
      res.end(JSON.stringify({ ignored: true, reason: "action_or_author_filtered" }));
      return;
    }

    res.writeHead(200, { "content-type": "application/json" });
    res.end(JSON.stringify({ accepted: true, event: eventName, pr: normalized.pr ?? null, runId: normalized.runId ?? null }));

    console.log(JSON.stringify(normalized));
    if (opts.oneshot) {
      server.close(() => process.exit(0));
    }
  });
});

server.listen(opts.port, opts.host, () => {
  console.error(`Listening for [${opts.events.join(", ")}] on http://${opts.host}:${opts.port}${opts.path}`);
});
