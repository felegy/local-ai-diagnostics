# ADR-0019: Offline First Supply Chain

- **Status:** Accepted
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

Compared on 2026-12-30 with the [host facts](../host-facts.md) and the [verified facts](../architecture/verified-facts.md). A prototype of `validate` made no network system call. Not checked: a locked restore of YamlDotNet from the NuGet package, because the prototype used the sources. Slice 0.3 of M0 does that. The pinned model is a question for M4. After acceptance, a change requires a superseding ADR.
