# ADR-0010: Deterministic Markdown Reports

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Users must be able to tell measured facts from hypotheses of the model.

## Decision

Generate Markdown from structured evidence in C#. Label verified observations, references to raw evidence, LLM hypotheses, missing data, failures and privacy warnings. Never let the LLM rewrite evidence.

## Consequences

Reports are repeatable. The templates need maintenance.

## Alternatives considered

Evidence reports that the model writes in free form.

## Acceptance criteria

The program can generate a report again without model inference.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
