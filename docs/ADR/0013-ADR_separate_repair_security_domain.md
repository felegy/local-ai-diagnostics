# ADR-0013: Separate Repair Security Domain

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Scripts that the cloud proposes are untrusted, and they can alter the host.

## Decision

Keep these steps separate: inspect, prepare, authorize, snapshot, apply, validate and compare. Hash the artifacts. Require explicit approval and a privilege boundary. Prefer typed declarative changes when they are feasible, because arbitrary scripts have a higher risk.

## Consequences

The workflow is safer, and the operator has more deliberate steps.

## Alternatives considered

Automatic execution of scripts from the cloud.

## Acceptance criteria

No repair runs without explicit authorization by a person.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
