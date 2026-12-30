# ADR-0034: Separate Capability Protocol from Transport

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube docs/ADR/0004-separate-protocol-semantics-from-transport.md; ADR-0002.

## Context

Nkube ADR-0004 separates the semantics of the protocol from UDS, TCP, WebSocket and tunnels. LocalAI may need to communicate with an optional SysMon MCP or with isolated collectors.

## Decision

Define versioned messages for collector calls, results, errors, cancellation, budgets and provenance. They do not depend on the transport. Prefer dispatch in the same process for built-in collectors. For external adapters, use Unix-domain sockets or bounded stdio as appropriate. A socket path or a connection alone is never an authorization.

## Consequences and risks

Interfaces and versions need more discipline, but the transport can change while the capability contract stays the same. Remote transport is outside the initial offline scope.

## Alternatives considered

Use UDS as the protocol, or introduce gRPC or a remote tunnel by default.

## Acceptance criteria

- Contract tests do not depend on the transport.
- As soon as an adapter uses a socket, tests cover the identity and the authorization of the peer.
- As soon as an adapter uses a socket, tests cover stale sockets and limits against DoS.

## Verification boundary

The Nkube repository that the maintainer supplied shows an implementation pattern. This ADR does not claim that LocalAI implements it, that its security was validated, or that the two projects have the same features. Nkube remains non-public, and this ADR includes no proprietary code.
