# ADR-0014: Hybrid Filesystem Diff

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Btrfs snapshots support change tracking, but send streams are not reports that a person can read.

## Decision

Compare the trees of two snapshots with metadata, hashes and text diffs. Parsed Btrfs send streams are optional. Classify added, deleted and modified files, and changes of ownership, permissions and symlinks. Collect relevant runtime state and external state separately.

## Consequences

The audit is more complete. Performance and edge cases make it more complex.

## Alternatives considered

The assumption that btrfs send directly produces a readable diff.

## Acceptance criteria

The comparison does not change the source snapshots, and it reports the supported changes accurately.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
