# ADR-0037: Oracle-Based Behavioral and AOT Parity Testing

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube docs/kubectl-get-capability-matrix.md, docs/command-implementation.md, ADR-0007.

## Context

Nkube has kubectl capability matrices, fixture corpora and JIT versus Native AOT behavior comparisons. LocalAI has schemas, YAML scalar semantics, collectors and report output requiring comparable rigor.

## Decision

Maintain deterministic fixture corpora and reference oracles: YAML/JSON parser parity against explicitly chosen profile, collector fixture contracts, report golden files, and JIT/AOT equivalence. Use negative and adversarial cases. Do not claim universal kubectl parity from bounded CRD POC results.

## Consequences and risks

Oracle fixtures must be versioned and reviewed; byte equality is not always semantic equality.

## Alternatives considered

Unit tests only; undocumented compatibility assumptions.

## Acceptance criteria

CI runs corpus on published AOT binary; known divergences documented; performance and memory budgets recorded.

## Verification boundary

The supplied Nkube repository demonstrates an implementation pattern; this ADR does not assert LocalAI implementation, security validation, or broad feature parity. Nkube remains non-public; no proprietary code is included here.
