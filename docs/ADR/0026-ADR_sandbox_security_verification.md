# ADR-0026: Sandbox Security Verification

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Correct arguments alone do not prove isolation.

## Decision

On the deployed OS, test mount visibility, the network namespace, credentials, Unix sockets, the user namespace, AppArmor, process cleanup and cgroup enforcement. Include negative controls.

## Consequences and risks

Changes to the kernel or to the host configuration may make the assumptions invalid.

## Alternatives considered

Only tests of the arguments with mocks.

## Acceptance criteria

The E2E matrix passes on the target host, and the forbidden accesses are rejected as expected.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
