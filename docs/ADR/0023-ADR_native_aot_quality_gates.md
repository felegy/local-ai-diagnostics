# ADR-0023: Native AOT Compatibility and Resource Gates

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

A dependency update can break the compatibility of a library with Native AOT.

## Decision

Pin the .NET SDK, the NuGet lock file and the native toolchain. Test the published linux-x64 binary at each milestone. CI fails on AOT or trimming warnings that nobody explained. Collect cold start time, RSS and cgroup memory.

## Consequences and risks

CI builds take longer, and managed debugging is limited.

## Alternatives considered

Tests with JIT only, and a publish only at release time.

## Acceptance criteria

The native executable passes the unit, integration and E2E tests, and the environment is recorded.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
