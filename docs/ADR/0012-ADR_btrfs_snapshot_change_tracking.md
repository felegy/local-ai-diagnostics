# ADR-0012: Btrfs Snapshot Change Tracking

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Existing @, @home and @flatpak architecture already provides rollback.

## Decision

Discover actual mount/subvolume layout; validate snapshot targets, create and record pre-change snapshots, associate with sessions. Respect persistent subvolumes and record external state not captured by @. No automatic destructive rollback initially.

## Consequences

Compatible with current recovery model; root snapshots are not complete system snapshots.

## Alternatives considered

Independent snapshot scheme or automatic rollback.

## Acceptance criteria

Snapshot operations preserve existing deployment and recovery semantics.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
