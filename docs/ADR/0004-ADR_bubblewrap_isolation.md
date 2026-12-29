# ADR-0004: Bubblewrap Isolation and Distinct Trust Profiles

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

The ai-code bundle demonstrates bwrap operation but intentionally permits development-agent network, home and runtime-socket access. Diagnostics require less privilege.

## Decision

Use separate bwrap profiles for DiagnosticCollector and LocalInference. `--unshare-user --unshare-pid --unshare-ipc --unshare-net --die-with-parent --clearenv`, isolated /tmp, minimal /dev and /proc, explicit read-only runtime/evidence/model mounts, narrowly scoped writable output. Use cgroup v2 limits independently. Do not mount the entire host root, HOME or `/run/user` by default. Privileged repair is a separate domain.

## Consequences and risks

Some host collectors cannot work within a fully isolated mount namespace; provide reviewed narrow host-side collection adapters, never silently weaken the default profile. `--unshare-cgroup-try` is best effort; AppArmor `flags=(unconfined)` needs review.

## Alternatives considered

Copy ai-code developer profile, unconfined execution, one common profile.

## Acceptance criteria

Real Ubuntu target E2E tests for network denial, secret/socket denial, evidence RO, timeout, process tree cleanup, cgroup peak, and namespace behavior.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
