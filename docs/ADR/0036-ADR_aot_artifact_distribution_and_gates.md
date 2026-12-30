# ADR-0036: Native AOT RID Artifact and Packaging Strategy

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube docs/ADR/0003-native-aot-distribution.md; README.md AOT restore/publish.

## Context

Nkube ADR-0003 packages one RID-specific Native AOT artifact as standalone binary, .NET tool or OCI image, and documents AOT-specific restore. LocalAI has pinned offline deployment needs.

## Decision

Produce a pinned linux-x64 Native AOT artifact first, then package that same artifact into approved distribution formats. Use distinct restore/lock strategies where RID-specific AOT assets would mutate canonical lockfiles. Verify glibc/native library compatibility and build provenance. OCI packaging is optional and must not imply network runtime access.

## Consequences and risks

More CI matrix and reproducibility controls; no installed .NET runtime required but native libraries may remain.

## Alternatives considered

JIT-only distribution; independent builds for each packaging form.

## Acceptance criteria

Same executable hash in compatible packages; reproducible dependency inventory; target-host smoke and integration tests; no unexplained trimming/AOT warnings.

## Verification boundary

The supplied Nkube repository demonstrates an implementation pattern; this ADR does not assert LocalAI implementation, security validation, or broad feature parity. Nkube remains non-public; no proprietary code is included here.
