# ADR-0019: Offline First Supply Chain

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

The program must work without a network at run time, and it must be reproducible.

## Decision

Pin `global.json`, `packages.lock.json`, a reviewed revision of llama.cpp, and the checksums of the models. Record licenses and artifact versions. Get dependencies at build time, never while diagnostics run. Disable telemetry and automatic updates.

## Consequences

Offline operation is reproducible. Updates require deliberate maintenance.

## Alternatives considered

Downloads at run time, and models that are not pinned.

## Acceptance criteria

The installed framework runs diagnostics with the network disabled.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
