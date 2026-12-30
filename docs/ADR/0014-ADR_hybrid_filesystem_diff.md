# ADR-0014: Hybrid Filesystem Diff

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Btrfs snapshots support change tracking but send streams are not human-readable reports.

## Decision

Compare snapshot trees using metadata, hashes, text diffs and optionally parsed Btrfs send streams. Classify added, deleted, modified, ownership, permission and symlink changes; separately collect relevant runtime/external state.

## Consequences

More complete audit with performance and edge-case complexity.

## Alternatives considered

Assuming btrfs send directly produces a readable diff.

## Acceptance criteria

Comparison does not mutate source snapshots and reports supported changes accurately.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
