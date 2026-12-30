# ADR-0001: .NET 10 Native AOT as Primary Platform

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

The orchestrator mostly waits for I/O and processes. The maintainer already develops and operates Linux software with Native AOT and low memory use. An earlier version of the design selected Rust, but no user requirement asked for it.

## Decision

Implement the orchestrator in C#/.NET 10 Native AOT. The first target is linux-x64. llama.cpp stays a separate native process. Use the source generation of System.Text.Json for typed contracts, and JsonNode for unknown data. Do not load plugins through reflection.

## Consequences and risks

AOT limits dynamic code, the choice of NuGet packages, diagnostics and build toolchains. We do not promise that LocalAI reaches the memory figures of SysMon MCP. A native binary can still depend on libc and on platform libraries.

## Alternatives considered

Rust, Go, and .NET with JIT. Look at them again only if a measured requirement is not met.

## Acceptance criteria

- The SDK and the toolchain are pinned.
- The Native AOT publish succeeds, with no unexplained IL2026, IL3050 or IL2070.
- Integration tests run offline against the binary.
- RSS and peak cgroup memory are measured.
- The program runs on a machine without an installed .NET runtime.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
