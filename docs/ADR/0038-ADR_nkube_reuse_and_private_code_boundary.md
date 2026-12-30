# ADR-0038: Nkube Reuse Boundary and Independent Evolution

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube ADR-0001 through ADR-0009; proprietary repository snapshot supplied by maintainer.

## Context

Nkube is not yet open source, and its maintainer is still establishing its architecture. LocalAI must not force it to generalize too early, and must not leak private code.

## Decision

Refer to the design decisions of Nkube only as evidence and inspiration. Do not vendor or copy the source, keys, test PKI or implementation of Nkube into LocalAI. Do not extract a shared package until two independent consumers establish a stable boundary and the licensing is explicit. Kubernetes CRDs, kubectl semantics and tunnel implementations are not default dependencies of LocalAI.

## Consequences and risks

Some duplication is deliberate, because it protects the autonomy of the projects. Track possible common packages for the future as proposals.

## Alternatives considered

A direct copy of the source, an early shared framework, and Nkube as a mandatory dependency.

## Acceptance criteria

- A repository scan shows no private code and no credentials.
- The dependencies are documented.
- A shared package requires a separate accepted ADR and a license review.

## Verification boundary

The Nkube repository that the maintainer supplied shows an implementation pattern. This ADR does not claim that LocalAI implements it, that its security was validated, or that the two projects have the same features. Nkube remains non-public, and this ADR includes no proprietary code.
