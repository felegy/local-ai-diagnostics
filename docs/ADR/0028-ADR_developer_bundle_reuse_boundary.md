# ADR-0028: Developer Bundle Reuse Boundary

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

The private ai-code bundle offers a proven bwrap build and wrapper pattern, but has different security objectives.

## Decision

Reuse concepts and separately authorized code only: pinned static bwrap 0.13.1 build, Native AOT wrapper, AppArmor setup and E2E patterns. Reject generic `run --`, inherited full environment and `/proc/self/uid_map` as proof of a safe sandbox.

## Consequences and risks

Requires independent LocalAI policy and licensing review.

## Alternatives considered

Copy private bundle wholesale.

## Acceptance criteria

Public repo contains no proprietary implementation or credentials; provenance reviewed.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
