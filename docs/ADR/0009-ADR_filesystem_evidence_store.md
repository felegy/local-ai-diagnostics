# ADR-0009: Filesystem Evidence Store

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

A database adds costs for deployment and maintenance that are not necessary.

## Decision

Store each session in a private directory. It holds metadata, the validated plan, raw results, the manifest, hashes, the analysis and the report. Write metadata atomically. Make completed evidence read-only where this is feasible. SHA-256 detects changes, but it does not prove the origin.

## Consequences

The artifacts are portable and easy to inspect. Permissions and atomic writes need care.

## Alternatives considered

A database server.

## Acceptance criteria

Every claim in a report references an evidence record and a content hash.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
