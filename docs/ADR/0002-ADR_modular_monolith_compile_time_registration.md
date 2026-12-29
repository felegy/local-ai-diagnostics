# ADR-0002: Modular Monolith and Compile-Time Registration

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

The system needs auditable capabilities, not runtime assembly discovery.

## Decision

One deployable C# orchestrator with document, capability, policy, execution, evidence, inference and reporting modules. Register built-in handlers explicitly at compile time. External collectors may be separately signed/pinned executables with declared contracts.

## Consequences and risks

New built-in collectors require a rebuild; explicit contracts improve reviewability.

## Alternatives considered

Dynamic .NET plugins, microservices, generic agent framework.

## Acceptance criteria

Build without reflection-based discovery; tests prove unknown IDs fail closed; external executable paths cannot come from model output.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
