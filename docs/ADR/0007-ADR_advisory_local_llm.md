# ADR-0007: Advisory Local LLM

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

The output of a model is probabilistic. It is not a security decision and not a source of raw evidence.

## Decision

The local LLM may only give hypotheses, summaries and requests for registered collectors. A deterministic policy validates every request. Never allow shell commands, file changes or privilege approvals that a model generated.

## Consequences

The core is useful without AI. The reasoning of the model has limits.

## Alternatives considered

An autonomous agent that runs commands.

## Acceptance criteria

If inference is disabled, collection and reporting still work.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
