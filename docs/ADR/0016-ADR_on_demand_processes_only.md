# ADR-0016: On Demand Processes Only

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Minimal GNOME system prioritizes low idle memory and small attack surface.

## Decision

No persistent LLM server, database, scheduler or agent daemon. Spawn bounded short-lived processes when requested.

## Consequences

No idle memory; repeated model startup latency.

## Alternatives considered

Always-on inference daemon.

## Acceptance criteria

No agent process remains after completion.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
