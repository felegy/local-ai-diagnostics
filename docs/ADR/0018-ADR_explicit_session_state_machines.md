# ADR-0018: Explicit Session State Machines

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** ADR-0044 proposes to amend this one. Acceptance covers the diagnostic session only. ADR-0044 decides the states of the change session and their order, before M7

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

Compared on 2026-12-30 with the [host facts](../host-facts.md) and the [verified facts](../architecture/verified-facts.md). The session store is in `@home`, so the states survive a rollback of `@`. Not checked: recovery after a kill. Slice 1.4 of M1 tests that. After acceptance, a change requires a superseding ADR.
