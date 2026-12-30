# ADR-0038: Nkube Reuse Boundary and Independent Evolution

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube ADR-0001 through ADR-0009; proprietary repository snapshot supplied by maintainer.

## Context

Nkube is not yet open source and its architecture is still being established by its maintainer. LocalAI must not force premature generalization or leak private code.

## Decision

Reference Nkube design decisions as evidence and inspiration only. Do not vendor or copy Nkube source, keys, test PKI or implementation into LocalAI. Defer shared package extraction until two independent consumers establish a stable boundary and licensing is explicit. Kubernetes CRD, kubectl semantics and tunnel implementations are not default LocalAI dependencies.

## Consequences and risks

Some duplication is deliberate to protect project autonomy. Track possible future common packages as proposals.

## Alternatives considered

Direct source copy; early shared framework; making Nkube a mandatory dependency.

## Acceptance criteria

Repository scan excludes private code/credentials; dependencies documented; shared extraction requires a separate accepted ADR and license review.

## Verification boundary

The supplied Nkube repository demonstrates an implementation pattern; this ADR does not assert LocalAI implementation, security validation, or broad feature parity. Nkube remains non-public; no proprietary code is included here.
