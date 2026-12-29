# ADR-0001: .NET 10 Native AOT as Primary Platform

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

The orchestrator is I/O- and process-oriented. The maintainer already develops and operates low-memory Linux Native AOT software. Rust was previously selected without a user requirement.

## Decision

Implement the orchestrator in C#/.NET 10 Native AOT, targeting linux-x64 initially. Keep llama.cpp as a separate native process. Use System.Text.Json source generation for typed contracts and JsonNode for unknown data; avoid reflection-driven plugin loading.

## Consequences and risks

AOT constrains dynamic code, NuGet choices, diagnostics and build toolchains. No promise that LocalAI matches SysMon MCP memory figures. Native binaries can still depend on libc and platform libraries.

## Alternatives considered

Rust, Go, JIT .NET. Revisit only with a measured unmet requirement.

## Acceptance criteria

Pinned SDK/toolchain; successful Native AOT publish; no unexplained IL2026/IL3050/IL2070; offline binary integration tests; RSS/peak cgroup measurements; deployment without installed .NET runtime.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
