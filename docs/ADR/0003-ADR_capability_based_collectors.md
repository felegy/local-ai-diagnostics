# ADR-0003: Capability Based Collectors

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Plans from the cloud and output from the model are untrusted. They cannot authorize arbitrary commands.

## Decision

Use an explicit, versioned registry of collectors. Each collector declares its ID, schema, permissions, native implementation or executable, timeout, output budget, sensitivity and sandbox profile. Reject unknown capabilities and unknown parameters. Pass arguments to external tools as a vector, without shell interpolation.

## Consequences

The attack surface is smaller, but there is less freedom for ad hoc commands. Somebody must implement and review each capability.

## Alternatives considered

Unrestricted Bash, and a generic shell tool for the LLM.

## Acceptance criteria

The program rejects requests for unknown executables and malformed parameters before it runs anything.

## Review notes

Compared on 2026-12-30 with the [host facts](../host-facts.md) and the [verified facts](../architecture/verified-facts.md). The sources of the display collectors in M1 are readable for the desktop user. The sandbox that external tools need works on the target. Not checked: a real collector, because none exists yet. After acceptance, a change requires a superseding ADR.
