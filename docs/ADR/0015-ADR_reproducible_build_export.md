# ADR-0015: Reproducible Build Export

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

A fix that works at run time must also reach the image configuration that Git manages.

## Decision

Produce proposals that a person can review, for packages, configuration files, services, kernel parameters and changes to the image pipeline. Do not commit, rebuild or modify the build repository automatically.

## Consequences

The result is strongly reproducible. A person must map and review each change.

## Alternatives considered

Ad hoc fixes on the host as the final state.

## Acceptance criteria

The export gives a proposal that a person can review. It links to the change session that it came from.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
