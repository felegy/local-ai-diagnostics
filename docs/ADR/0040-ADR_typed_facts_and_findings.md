# ADR-0040: Typed Facts and Deterministic Findings

- **Status:** Proposed
- **Date:** 2026-12-30
- **Decision owners:** Project maintainers
- **Related:** refines ADR-0009, ADR-0010, ADR-0017, ADR-0024

## Context

ADR-0017 allows 1 MiB of output per collector. ADR-0006 gives the model a context of 4096 tokens. Raw evidence cannot reach the model, and a report full of raw output does not separate measured values from text. Most diagnostic questions compare a few values.

## Decision

Each collector produces three layers:

1. **Artifact:** the raw bytes, stored and hashed.
2. **Facts:** typed, bounded JSON, made from the artifact by a pure parser.
3. **Findings:** statements made by pure C# rules over facts. Each finding names its rule and its evidence.

The report and the model read facts and findings, never raw artifacts. A quoted log line enters the facts cleaned of control and bidi characters, cut in length, and with a count of what was dropped. The prompt builder has a fixed budget: findings first, then facts in plan order, then a list of what did not fit.

Unknown is not zero. A missing or unreadable value is `null` with a reason, and a rule that needs it answers "cannot tell".

## Consequences and risks

Every collector needs a parser and a facts contract. Rules are reviewed code, not configuration. The core answers questions without a model, so the model has to be better than the rules to earn its place.

## Alternatives considered

Raw text to the model: does not fit, and widens prompt injection. Facts extracted by the model: not evidence. A rule language: one more parser and no second user for it.

## Acceptance criteria

Facts and findings regenerate byte-identical from stored artifacts. Every finding names at least one evidence id. The prompt never exceeds its budget. A log line cannot close its quote or forge a heading.

## Evidence and limitations

This is a design decision. The token budget per capability is an estimate until it is measured with the real tokenizer.
