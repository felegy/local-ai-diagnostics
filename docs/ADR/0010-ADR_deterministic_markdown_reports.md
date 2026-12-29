# ADR-0010: Deterministic Markdown Reports

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Users must distinguish measured facts from model hypotheses.

## Decision

Generate Markdown from structured evidence in Rust, labeling verified observations, raw evidence references, LLM hypotheses, missing data, failures and privacy warnings. Never let the LLM rewrite evidence.

## Consequences

Repeatable reports; templates need maintenance.

## Alternatives considered

Free-form model-authored evidence reports.

## Acceptance criteria

Report regeneration works without model inference.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LIOS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
