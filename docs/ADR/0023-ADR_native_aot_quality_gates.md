# ADR-0023: Native AOT Compatibility and Resource Gates

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Native AOT library compatibility can regress after dependency updates.

## Decision

Pin .NET SDK, NuGet lock and native toolchain; test published linux-x64 binary at each milestone; fail CI on unexplained AOT/trimming warnings; collect cold start, RSS, cgroup memory.

## Consequences and risks

Longer CI builds and limited managed debugging.

## Alternatives considered

Only JIT tests; publish at release time.

## Acceptance criteria

Native executable passes unit/integration/E2E suite with recorded environment.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
