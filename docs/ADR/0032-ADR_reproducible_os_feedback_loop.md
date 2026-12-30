# ADR-0032: Reproducible OS Feedback Loop

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

A successful repair must not become undocumented drift.

## Decision

After verification, translate the desired changes into image configuration that Git manages and a person reviews (Docker build, yip/LUKS2 integration). Then rebuild and test again. Do not commit runtime diffs blindly.

## Consequences and risks

Some runtime changes are not declarative. The migration requires a review.

## Alternatives considered

Treat snapshots as permanent configuration.

## Acceptance criteria

A rebuild reproduces the intended fix in a disposable test environment.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
