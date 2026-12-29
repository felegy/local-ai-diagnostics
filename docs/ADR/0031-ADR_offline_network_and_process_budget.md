# ADR-0031: Offline Networking and Process Budgets

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

A network-capable developer sandbox and a local offline inference sandbox have different requirements.

## Decision

Use `--unshare-net` and cleared environment for inference/collectors; enforce cgroup v2 CPU/memory/PIDs and time/output limits. Fail closed when required isolation unavailable.

## Consequences and risks

Some system collectors need a separate host adapter; cgroup delegation must be verified.

## Alternatives considered

Only nftables UID filtering or `--unshare-cgroup-try`.

## Acceptance criteria

Network-denial and resource-exhaustion tests on actual host.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
