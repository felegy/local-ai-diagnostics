# ADR-0031: Offline Networking and Process Budgets

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

A developer sandbox with network access and a local sandbox for offline inference have different requirements.

## Decision

Use `--unshare-net` and a cleared environment for inference and collectors. Enforce cgroup v2 limits for CPU, memory and PIDs, and limits for time and output. If the required isolation is unavailable, fail closed.

## Consequences and risks

Some system collectors need a separate host adapter. The delegation of cgroups must be verified.

## Alternatives considered

Only UID filtering with nftables, or only `--unshare-cgroup-try`.

## Acceptance criteria

Tests on the actual host show that the network is denied and that resource exhaustion is stopped.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
