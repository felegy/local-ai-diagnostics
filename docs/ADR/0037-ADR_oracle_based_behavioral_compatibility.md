# ADR-0037: Oracle-Based Behavioral and AOT Parity Testing

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube docs/kubectl-get-capability-matrix.md, docs/command-implementation.md, ADR-0007.

## Context

Nkube has capability matrices for kubectl, collections of fixtures, and comparisons between the behavior of JIT and Native AOT. LocalAI has schemas, YAML scalar semantics, collectors and report output that need comparable care.

## Decision

Maintain deterministic collections of fixtures and these reference oracles:

- Parity of the YAML and JSON parsers with an explicitly chosen profile
- Fixture contracts for collectors
- Golden files for reports
- Equivalence of JIT and AOT

Use negative and adversarial cases. Do not claim full parity with kubectl from the bounded results of the CRD POC.

## Consequences and risks

The fixtures of an oracle must have versions and reviews. Equal bytes are not always equal semantics.

## Alternatives considered

Unit tests only, and compatibility assumptions that nobody documented.

## Acceptance criteria

- CI runs the collection on the published AOT binary.
- Known differences are documented.
- Performance and memory budgets are recorded.

## Verification boundary

The Nkube repository that the maintainer supplied shows an implementation pattern. This ADR does not claim that LocalAI implements it, that its security was validated, or that the two projects have the same features. Nkube remains non-public, and this ADR includes no proprietary code.
