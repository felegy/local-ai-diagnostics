# ADR-0026: Sandbox Security Verification

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Argument correctness alone does not prove isolation.

## Decision

Test mount visibility, network namespace, credentials, Unix sockets, user namespace, AppArmor, process cleanup and cgroup enforcement on the deployed OS; include negative controls.

## Consequences and risks

Kernel and host configuration changes may invalidate assumptions.

## Alternatives considered

Only mocked argument tests.

## Acceptance criteria

E2E matrix passes on target host and rejects expected forbidden accesses.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
