# ADR-0027: Optional SysMon MCP Integration

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

An existing Native AOT SysMon MCP exposes read-only host telemetry via Unix socket, bridged to devcontainers.

## Decision

Treat SysMon as an optional versioned evidence adapter, not a mandatory service or implicit permission grant. Expose only a narrowly authorized socket and operations; keep diagnostics functional without it.

## Consequences and risks

Socket availability and authentication must be validated; no blanket `/run/user` bind.

## Alternatives considered

Embed SysMon or mount whole runtime dir.

## Acceptance criteria

With/without integration tests; unauthorized socket access denied.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
