# ADR-0036: Native AOT RID Artifact and Packaging Strategy

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube docs/ADR/0003-native-aot-distribution.md; README.md AOT restore/publish.

## Context

Nkube ADR-0003 packages one Native AOT artifact for a specific RID as a standalone binary, a .NET tool or an OCI image. It also documents a restore that is specific to AOT. LocalAI needs a pinned deployment that works offline.

## Decision

First produce a pinned Native AOT artifact for linux-x64. Then put that same artifact into the approved distribution formats. If AOT assets for a specific RID would change the canonical lock files, use distinct strategies for restore and locks. Verify the compatibility with glibc and native libraries, and the provenance of the build. OCI packaging is optional and must not imply network access at run time.

## Consequences and risks

The CI matrix is larger, and there are more controls for reproducibility. An installed .NET runtime is not required, but dependencies on native libraries may remain.

## Alternatives considered

Distribution with JIT only, and an independent build for each package format.

## Acceptance criteria

- The executable has the same hash in all compatible packages.
- The dependency inventory is reproducible.
- Smoke tests and integration tests pass on the target host.
- There are no unexplained trimming or AOT warnings.

## Verification boundary

The Nkube repository that the maintainer supplied shows an implementation pattern. This ADR does not claim that LocalAI implements it, that its security was validated, or that the two projects have the same features. Nkube remains non-public, and this ADR includes no proprietary code.
