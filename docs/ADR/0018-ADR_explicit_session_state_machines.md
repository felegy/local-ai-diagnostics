# ADR-0018: Explicit Session State Machines

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Interrupted diagnostics and repairs need recoverable, auditable state.

## Decision

Persist diagnostic states Created, Validated, Collecting, Analyzing, Reporting, Completed, Failed, Interrupted; change states Created, Inspected, Prepared, SnapshotCreated, Authorized, Applying, Applied, Validating, Completed, Failed, Interrupted. Write transitions atomically.

## Consequences

Clear recovery and audit semantics; state transitions add code.

## Alternatives considered

Implicit success based on process exit alone.

## Acceptance criteria

Interrupted operations never appear Completed.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
