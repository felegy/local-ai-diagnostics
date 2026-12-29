# ADR-0017: Bounded Agentic Reasoning

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Small models may request redundant tools or loop indefinitely.

## Decision

Initial limits: 3 reasoning iterations, 10 collector calls/session, 30 seconds/collector, 1 MiB output/collector, 512 generated tokens/request. Validate each request and detect duplicates; benchmark and adjust.

## Consequences

Predictable resource use; some investigations require manual follow-up.

## Alternatives considered

Unbounded autonomous tool loops.

## Acceptance criteria

Repetitive or malformed output cannot cause infinite execution.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LIOS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
