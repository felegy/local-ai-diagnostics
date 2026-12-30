# ADR-0013: Separate Repair Security Domain

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Cloud-proposed scripts are untrusted and can alter the host.

## Decision

Separate inspect, prepare, authorize, snapshot, apply, validate and compare. Hash artifacts; require explicit approval and privilege boundary. Prefer typed declarative changes when feasible; arbitrary scripts are higher risk.

## Consequences

Safer workflow with more deliberate operator steps.

## Alternatives considered

Automatically running cloud-provided scripts.

## Acceptance criteria

No repair executes without explicit human authorization.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
