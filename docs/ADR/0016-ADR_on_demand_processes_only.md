# ADR-0016: On Demand Processes Only

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

The minimal GNOME system gives priority to low idle memory and a small attack surface.

## Decision

There is no persistent LLM server, database, scheduler or agent daemon. Start bounded, short-lived processes when a user requests them.

## Consequences

The program uses no memory when it is idle. Each start of the model adds latency.

## Alternatives considered

An inference daemon that is always on.

## Acceptance criteria

No agent process remains after completion.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
