# ADR-0019: Offline First Supply Chain

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Runtime must be network-independent and reproducible.

## Decision

Pin `global.json`, `packages.lock.json`, a reviewed llama.cpp revision and model checksums; record licenses and artifact versions. Acquire dependencies at build time, never at diagnostic runtime; disable telemetry and auto-updates.

## Consequences

Reproducible offline operation; updates require deliberate maintenance.

## Alternatives considered

Runtime downloads and unpinned models.

## Acceptance criteria

Installed framework runs diagnostics with network disabled.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LIOS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
