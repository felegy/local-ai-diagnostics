# ADR-0018: Explicit Session State Machines

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

When a diagnostic session or a repair is interrupted, its state must be recoverable and auditable.

## Decision

Persist these states, and write each transition atomically:

- Diagnostic session: Created, Validated, Collecting, Analyzing, Reporting, Completed, Failed, Interrupted
- Change session: Created, Inspected, Prepared, SnapshotCreated, Authorized, Applying, Applied, Validating, Completed, Failed, Interrupted

## Consequences

Recovery and audit have clear semantics. State transitions add code.

## Alternatives considered

Implicit success that is based on the process exit alone.

## Acceptance criteria

An interrupted operation never appears as Completed.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
