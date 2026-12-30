# ADR-0034: Separate Capability Protocol from Transport

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube docs/ADR/0004-separate-protocol-semantics-from-transport.md; ADR-0002.

## Context

Nkube ADR-0004 distinguishes protocol semantics from UDS, TCP, WebSocket and tunnels. LocalAI may need optional SysMon MCP or isolated collector communication.

## Decision

Define versioned semantic messages for collector invocation/results, errors, cancellation, budgets and provenance independently of transport. Prefer in-process dispatch for built-in collectors; for external adapters use Unix-domain sockets or bounded stdio as appropriate. A socket path or connection alone is never authorization.

## Consequences and risks

More interface discipline and versioning, but transport can change without changing the capability contract. Remote transport is out of initial offline scope.

## Alternatives considered

Use UDS as protocol; introduce gRPC or remote tunnel by default.

## Acceptance criteria

Transport-independent contract tests; peer identity/authorization tests; stale socket and DoS limits.

## Verification boundary

The supplied Nkube repository demonstrates an implementation pattern; this ADR does not assert LocalAI implementation, security validation, or broad feature parity. Nkube remains non-public; no proprietary code is included here.
