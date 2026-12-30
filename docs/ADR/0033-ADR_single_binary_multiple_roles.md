# ADR-0033: Single Native AOT Binary with Explicit Runtime Roles

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube docs/ADR/0001-one-binary-multiple-runtime-roles.md; ADR-0003.

## Context

Nkube ADR-0001 chooses one executable for CLI, agent, tunnel and helper roles while warning that binary reuse must not merge privilege boundaries.

## Decision

Use one LocalAI Native AOT executable for CLI, diagnostics orchestration and optional narrowly scoped adapter roles where justified. Each role has a fixed entrypoint, explicit capability set and separate runtime identity where needed. The LLM runtime and privileged repair runner remain separate processes/security domains. Role selection never grants privileges.

## Consequences and risks

One release identity simplifies packaging but increases code reachable in one artifact. Do not interpret multi-role as shared trust.

## Alternatives considered

Separate executables for all roles; one long-running privileged daemon.

## Acceptance criteria

Tests prove invoking another role does not bypass policy; published binary exercises each supported role.

## Verification boundary

The supplied Nkube repository demonstrates an implementation pattern; this ADR does not assert LocalAI implementation, security validation, or broad feature parity. Nkube remains non-public; no proprietary code is included here.
