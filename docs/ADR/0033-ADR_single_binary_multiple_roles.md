# ADR-0033: Single Native AOT Binary with Explicit Runtime Roles

- **Status:** Accepted
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube docs/ADR/0001-one-binary-multiple-runtime-roles.md; ADR-0003.

## Context

Nkube ADR-0001 chooses one executable for the CLI, agent, tunnel and helper roles. It also warns that one binary for several roles must not merge the privilege boundaries.

## Decision

Use one Native AOT executable of LocalAI for the CLI and the diagnostics orchestration. Where it is justified, the same executable can have optional adapter roles with a narrow scope. Each role has a fixed entry point, an explicit set of capabilities and, where needed, a separate runtime identity. The LLM runtime and the privileged repair runner remain separate processes and security domains. The selection of a role never grants privileges.

## Consequences and risks

One release identity simplifies packaging, but more code is reachable in one artifact. Several roles in one binary do not mean shared trust.

## Alternatives considered

Separate executables for all roles, and one privileged daemon that runs all the time.

## Acceptance criteria

Tests prove that the call of another role does not bypass the policy. The published binary exercises each supported role.

## Verification boundary

The Nkube repository that the maintainer supplied shows an implementation pattern. This ADR does not claim that LocalAI implements it, that its security was validated, or that the two projects have the same features. Nkube remains non-public, and this ADR includes no proprietary code.
