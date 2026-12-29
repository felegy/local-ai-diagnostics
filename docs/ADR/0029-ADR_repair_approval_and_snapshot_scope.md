# ADR-0029: Repair Approval, Snapshot Scope and Rollback

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Repair affects host integrity and can touch subvolumes outside `@`.

## Decision

Human approves exact content/hash and target paths. Capture baseline, relevant Btrfs snapshots and external-state backup where needed; run repair under distinct authorized context, capture diff and verify rollback. `@` snapshot does not include `@home`/`@flatpak`.

## Consequences and risks

Snapshots are not complete backups; irreversible external effects need separate controls.

## Alternatives considered

Let local LLM execute fixes.

## Acceptance criteria

Dry-run, explicit approval, failure injection and rollback rehearsals.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
