# ADR-0029: Repair Approval, Snapshot Scope and Rollback

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

A repair affects the integrity of the host, and it can touch subvolumes outside `@`.

## Decision

A person approves the exact content, its hash and the target paths. Capture the baseline and the relevant Btrfs snapshots, and back up external state where this is necessary. Run the repair in a distinct authorized context, capture the diff and verify the rollback. A snapshot of `@` does not include `@home` or `@flatpak`.

## Consequences and risks

Snapshots are not complete backups. External effects that nobody can undo need separate controls.

## Alternatives considered

Let the local LLM execute fixes.

## Acceptance criteria

There is a dry run and an explicit approval. Tests inject failures and rehearse the rollback.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
