# ADR-0007: Advisory Local LLM

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Probabilistic model output is not a security decision or source of raw evidence.

## Decision

Allow hypotheses, summaries and requests for registered collectors only. All requests pass deterministic policy validation. Never allow model-generated shell commands, file changes or privilege approvals.

## Consequences

Core remains useful without AI; reasoning is constrained.

## Alternatives considered

Autonomous command-executing agent.

## Acceptance criteria

Disabling inference leaves collection and reporting functional.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
