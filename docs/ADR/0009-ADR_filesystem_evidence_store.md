# ADR-0009: Filesystem Evidence Store

- **Status:** Accepted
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

Compared on 2026-12-30 with the [host facts](../host-facts.md) and the [verified facts](../architecture/verified-facts.md). The store is in the home directory. On the target that is the subvolume `@home`, so a rollback of `@` does not remove it. Not checked: atomic writes when the process is killed. Slice 1.4 of M1 tests that. After acceptance, a change requires a superseding ADR.
