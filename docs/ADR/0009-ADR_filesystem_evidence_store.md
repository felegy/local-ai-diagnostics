# ADR-0009: Filesystem Evidence Store

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

A database adds unnecessary deployment and maintenance cost.

## Decision

Store each session in a private directory with metadata, validated plan, raw results, manifest, hashes, analysis and report. Write metadata atomically and make completed evidence read-only where feasible. SHA-256 detects changes but does not authenticate origin.

## Consequences

Portable, inspectable artifacts; careful permission and atomic-write handling needed.

## Alternatives considered

Database server.

## Acceptance criteria

Every report claim references an evidence record and content hash.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LIOS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
