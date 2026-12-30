# ADR-0028: Developer Bundle Reuse Boundary

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** ADR-0043 proposes to amend this one. It decides before M3 which build of Bubblewrap is used. Acceptance covers the reuse boundary, not that choice

## Context

The private ai-code bundle has a proven bwrap build and wrapper pattern, but its security objectives are different.

## Decision

Reuse only concepts and code that was authorized separately: the pinned static build of bwrap 0.13.1, the Native AOT wrapper, the AppArmor setup and the E2E patterns. Reject a generic `run --` and an environment that is inherited in full. Also reject `/proc/self/uid_map` as proof of a safe sandbox.

## Consequences and risks

LocalAI requires its own policy and a license review.

## Alternatives considered

Copy the private bundle as a whole.

## Acceptance criteria

The public repository contains no proprietary implementation and no credentials. The provenance was reviewed.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
