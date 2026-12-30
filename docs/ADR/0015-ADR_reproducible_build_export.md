# ADR-0015: Reproducible Build Export

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Working runtime fixes must be captured in Git-managed image configuration.

## Decision

Produce reviewable proposals for packages, config files, services, kernel parameters and image pipeline changes. Do not auto-commit, rebuild or modify the build repo.

## Consequences

Strong reproducibility with required manual mapping and review.

## Alternatives considered

Treating ad hoc host fixes as final state.

## Acceptance criteria

Export yields a reviewable proposal linked to the originating change session.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
