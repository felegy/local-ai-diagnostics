# ADR-0035: Static Command Table and Explicit Handler Dispatch

- **Status:** Accepted
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube src/Nkube.Cli/Dispatching/*, Program.cs, command-generation artifacts.

## Context

Nkube generates its command metadata. This works well with AOT and keeps help, completion and dispatch consistent. Does LocalAI need a generator too? [The command line](../architecture/cli.md) plans 18 commands up to M8, 8 of them in M1. Slice 0.3 of M0 built a table by hand, with `--help`, `--version` and no command yet. Dispatch and help both read it, so there is no second list that a generator could remove.

## Decision

- One static table in `Cli`, written by hand, describes each command: name, help text, arguments, options and handler. Dispatch, `--help` and completion read it, and `src/` has no second list.
- The table names each handler in code. Nothing scans with reflection.
- The table declares which options have a value. The parser checks all arguments before the handler runs.
- What the table does not have ends with exit code 2. No fallback runs arbitrary commands, and no text from a plan selects a command, an option or a handler.
- A command in the table is supported, but this authorizes nothing. The registry and the policy decide what a plan may do.
- Look at a generator again, in a new ADR, when the table has more than 30 commands or `src/` needs a second list written by hand. It may read only a declarative source that a person reviewed.

## Consequences and risks

The build needs no more tools or packages, and the diff shows each new command. The price is a small parser of our own.

The strongest argument against this decision is thin evidence. A generator or a library may be better at the parts that are still missing:

- options with values (`--plan FILE`)
- names of two words and positional arguments (`report show SESSION`)
- options that modify any command (`--json`, `--host-root DIR`), because the handler of a global option now replaces the command
- completion

M1 must first extend the table, the parser and what a handler receives. The compiler does not prove that a handler and its declared options agree, so tests must. We expect that a later generator could write the same table and keep most of each handler, but nobody tried it. The limit of 30 is a choice, not a measurement.

## Alternatives considered

- A generator: one more build component, and its output needs review.
- A library for command lines: a second run-time package. Nobody tried one here.
- Discovery through reflection: it does not fit AOT.
- Strings from a plan that go directly to a shell: a plan could then run anything.

## Acceptance criteria

M0: the Native AOT publish has no warnings. A snapshot test covers the help. A command that only a test adds appears in the help and runs its handler. An unknown command, option or argument ends with code 2 and runs no handler.

M1: snapshot tests cover completion and the help. An option without its value ends with code 2 and runs no handler. For each command, a test uses every declared option. A plan whose `tool` names a command, an option or a handler is refused as an unknown capability. A plan that the policy refuses does not run.

## Verification boundary

The Nkube repository that the maintainer supplied shows an implementation pattern. This ADR does not claim that LocalAI implements it, that its security was validated, or that the two projects have the same features. Nkube remains non-public, and this ADR includes no proprietary code.
