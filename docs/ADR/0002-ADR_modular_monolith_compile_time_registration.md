# ADR-0002: Modular Monolith and Compile-Time Registration

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** ADR-0044 proposes to amend this one: a second executable from M7 on. Until it is accepted, this ADR stands as written

## Context

The system needs capabilities that a person can audit. It does not need to discover assemblies at run time.

## Decision

Build one deployable C# orchestrator. It has modules for documents, capabilities, policy, execution, evidence, inference and reporting. Register the built-in handlers explicitly at compile time. An external collector may be a separate executable that is signed or pinned and has a declared contract.

## Consequences and risks

A new built-in collector requires a rebuild. Explicit contracts are easier to review.

## Alternatives considered

Dynamic .NET plugins, microservices, and a generic agent framework.

## Acceptance criteria

- The build uses no discovery through reflection.
- Tests prove that an unknown ID fails closed.
- The path of an external executable cannot come from model output.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
