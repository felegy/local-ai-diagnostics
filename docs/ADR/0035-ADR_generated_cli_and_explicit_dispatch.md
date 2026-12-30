# ADR-0035: Generated CLI Metadata and Explicit Handler Dispatch

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube src/Nkube.Cli/Dispatching/*, Program.cs, command-generation artifacts.

## Context

Nkube contains generated command metadata, CommandActionDispatcher, CommandSupportPolicy and ICommandHandler. This provides an AOT-friendly way to keep help/completion and dispatch coherent.

## Decision

Evaluate build-time generated CLI metadata with explicit handler registration. Keep user-facing CLI command support separate from execution authorization. No reflection scanning or arbitrary command fallback for agent plans. Generate schema/metadata only from reviewed declarative sources.

## Consequences and risks

Generation adds tooling and snapshot maintenance. Avoid importing Kubernetes-specific command grammar.

## Alternatives considered

Reflection-driven discovery; mapping untrusted plan strings directly to shell.

## Acceptance criteria

Native AOT publish warning-free; generated help/completion snapshot tests; unsupported commands fail closed; handler-policy negative tests.

## Verification boundary

The supplied Nkube repository demonstrates an implementation pattern; this ADR does not assert LocalAI implementation, security validation, or broad feature parity. Nkube remains non-public; no proprietary code is included here.
