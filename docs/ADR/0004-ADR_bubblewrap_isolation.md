# ADR-0004: Bubblewrap Isolation and Distinct Trust Profiles

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

The ai-code bundle shows that bwrap works. But it is made for development agents, so it intentionally permits access to the network, the home directory and the runtime sockets. Diagnostics need fewer rights.

## Decision

Use separate bwrap profiles for DiagnosticCollector and LocalInference. Each profile has:

- `--unshare-user --unshare-pid --unshare-ipc --unshare-net --die-with-parent --clearenv`
- An isolated /tmp, and a minimal /dev and /proc
- Explicit read-only mounts for the runtime, the evidence and the model
- A narrowly scoped place for writable output

Set cgroup v2 limits independently of bwrap. By default, do not mount the entire root of the host, HOME or `/run/user`. Privileged repair is a separate domain.

## Consequences and risks

Some host collectors cannot work in a fully isolated mount namespace. For these, provide narrow, reviewed adapters on the host side. Never weaken the default profile silently. `--unshare-cgroup-try` is best effort only. AppArmor `flags=(unconfined)` needs a review.

## Alternatives considered

A copy of the developer profile of ai-code, unconfined execution, and one common profile.

## Acceptance criteria

E2E tests on a real Ubuntu target show:

- The network, secrets and sockets are denied.
- The evidence is read-only.
- The timeout works, and the whole process tree is gone afterwards.
- The cgroup peak and the behavior of the namespaces are as expected.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
