# ADR-0012: Btrfs Snapshot Change Tracking

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

The existing architecture with @, @home and @flatpak already provides rollback.

## Decision

Discover the actual layout of mounts and subvolumes. Validate the targets of a snapshot. Create and record snapshots before a change, and link them to the session. Respect persistent subvolumes, and record external state that @ does not contain. At first, there is no automatic destructive rollback.

## Consequences

The design is compatible with the current recovery model. A snapshot of the root is not a snapshot of the complete system.

## Alternatives considered

An independent snapshot scheme, and automatic rollback.

## Acceptance criteria

Snapshot operations preserve the existing semantics of deployment and recovery.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
