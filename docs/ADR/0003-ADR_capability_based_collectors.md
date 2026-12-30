# ADR-0003: Capability Based Collectors

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Cloud plans and model outputs are untrusted and cannot authorize arbitrary commands.

## Decision

Use an explicit versioned collector registry. Each collector declares ID, schema, permissions, executable or native implementation, timeout, output budget, sensitivity and sandbox profile. Reject unknown capabilities and parameters. Execute external tools via argument vectors without shell interpolation.

## Consequences

Smaller attack surface, less flexibility for ad hoc commands; capabilities must be implemented and reviewed.

## Alternatives considered

Unrestricted Bash, generic LLM shell tool.

## Acceptance criteria

Unknown executable requests and malformed parameters are rejected before execution.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
