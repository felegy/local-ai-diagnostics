# ADR-0025: Capability-Specific Sandbox Profiles

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

A collector must see other things than the model or a developer agent.

## Decision

Define explicit profiles for the collectors and for inference. Each profile declares its read-only inputs and its bounded read-write output. Do not inherit the developer profile of ai-code. That profile uses a read-only host root, a writable HOME and `/run/user/<uid>`, and it controls network access through nftables instead of a network namespace.

## Consequences and risks

To observe the host, a narrow trusted adapter outside the sandbox may be required.

## Alternatives considered

One permissive profile.

## Acceptance criteria

Snapshot tests of the profiles pass, and actual negative tests pass on Ubuntu.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
