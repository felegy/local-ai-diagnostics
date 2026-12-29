# ADR-0025: Capability-Specific Sandbox Profiles

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Collector visibility needs differ from model visibility and developer agents.

## Decision

Define explicit profiles for collector and inference, with declared RO inputs and bounded RW output. Do not inherit developer ai-code profile: it uses host root RO, writable HOME, `/run/user/<uid>` and network access via nftables rather than net namespace.

## Consequences and risks

Host observability may require a narrow trusted adapter outside the sandbox.

## Alternatives considered

One permissive profile.

## Acceptance criteria

Profile snapshot tests and actual negative tests on Ubuntu.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
