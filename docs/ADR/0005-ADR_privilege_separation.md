# ADR-0005: Privilege Separation

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Diagnostic reads and changes to the system need different authority.

## Decision

Run the orchestrator without privileges. Privileged collectors and repairs need an explicit authorization with a narrow scope. Never run the LLM as root. The MVP does not require a persistent root daemon.

## Consequences

A fault can do less damage. Some observations of the host may be unavailable without approval.

## Alternatives considered

`sudo` for the entire agent.

## Acceptance criteria

The MVP collectors run without privileges, and a request cannot gain privileges silently.

## Review notes

Compared on 2026-12-30 with the [host facts](../host-facts.md) and the [verified facts](../architecture/verified-facts.md). The desktop user can read the EDID and the display modes, but not the kernel messages. That gap is [decision 3](../architecture/review.md#decisions-for-the-maintainer) and concerns M3, not the MVP. Not checked: a run of the MVP collectors. After acceptance, a change requires a superseding ADR.
