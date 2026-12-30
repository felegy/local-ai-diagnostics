# ADR-0017: Bounded Agentic Reasoning

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Small models may request redundant tools or loop forever.

## Decision

Validate each request and detect duplicates. The initial limits are:

- 3 reasoning iterations
- 10 collector calls per session
- 30 seconds per collector
- 1 MiB of output per collector
- 512 generated tokens per request

Benchmark the limits and adjust them.

## Consequences

The use of resources is predictable. Some investigations require manual follow-up.

## Alternatives considered

Autonomous tool loops without limits.

## Acceptance criteria

Repetitive or malformed output cannot cause infinite execution.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
