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

Compared on 2026-12-30 with the [host facts](../host-facts.md) and the [verified facts](../architecture/verified-facts.md). The target has 15.3 GiB of RAM, swap in zram and an active earlyoom. Limits for user scopes work there, so short-lived processes can be bounded without a daemon. Not checked: the memory use and the start time of the model (M4). After acceptance, a change requires a superseding ADR.
