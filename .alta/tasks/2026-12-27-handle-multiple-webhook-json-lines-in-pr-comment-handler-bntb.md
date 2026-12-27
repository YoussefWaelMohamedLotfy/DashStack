---
title: "Handle multiple webhook JSON lines in pr-comment-handler"
kind: problem
status: pending
created: 2026-12-27
summary: "extractEventPayload only returns the last JSON line from automation output, dropping earlier review comments when github-webhook-listener emits multiple events in one run."
---

## Why
In `.alta/scripts/pr-comment-handler.js` lines 50–58, `extractEventPayload` scans backwards and returns only the last valid JSON object line. When `github-webhook-listener.mjs --oneshot` emitted two `pull_request_review_comment` events for PR #12 (`5063685615` on `ContactCard.razor:13` and `5063685607` on `AddContactModal.razor:8`), `run-79ca67` only picked up `5063685607` and ignored `5063685615`.

## What to do
Parse all valid JSON event lines from the automation output and either process each distinct comment (deduplicating against the anti-loop guard) or dispatch them in sequence so earlier comments in a batch are not silently dropped.

## Where
- `.alta/scripts/pr-comment-handler.js` (lines 38–62)
