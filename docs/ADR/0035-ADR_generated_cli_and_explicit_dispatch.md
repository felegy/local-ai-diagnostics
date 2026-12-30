# ADR-0035: Generated CLI Metadata and Explicit Handler Dispatch

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube src/Nkube.Cli/Dispatching/*, Program.cs, command-generation artifacts.

## Context

Nkube has generated command metadata, CommandActionDispatcher, CommandSupportPolicy and ICommandHandler. This way works well with AOT, and it keeps help, completion and dispatch consistent.

## Decision

Evaluate CLI metadata that is generated at build time, with explicit registration of the handlers. Whether the CLI supports a command is separate from the authorization to execute something. Do not scan with reflection, and do not add a fallback that runs arbitrary commands for agent plans. Generate schemas and metadata only from declarative sources that a person reviewed.

## Consequences and risks

Generation adds tooling, and the snapshots need maintenance. Avoid a command grammar that is specific to Kubernetes.

## Alternatives considered

Discovery through reflection, and untrusted strings from a plan that go directly to a shell.

## Acceptance criteria

- The Native AOT publish has no warnings.
- Snapshot tests cover the generated help and completion.
- Unsupported commands fail closed.
- Negative tests cover the policy of the handlers.

## Verification boundary

The Nkube repository that the maintainer supplied shows an implementation pattern. This ADR does not claim that LocalAI implements it, that its security was validated, or that the two projects have the same features. Nkube remains non-public, and this ADR includes no proprietary code.
