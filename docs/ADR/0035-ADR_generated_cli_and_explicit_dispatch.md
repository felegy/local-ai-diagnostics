# ADR-0035: Static Command Table and Explicit Handler Dispatch

- **Status:** Proposed
- **Date:** 2026-12-29
- **Scope:** LocalAI Diagnostics; Nkube-informed architecture
- **Evidence:** Nkube src/Nkube.Cli/Dispatching/*, Program.cs, command-generation artifacts.

## Context

Nkube has generated command metadata, CommandActionDispatcher, CommandSupportPolicy and ICommandHandler. This way works well with AOT, and it keeps help, completion and dispatch consistent. Does LocalAI need a generator too?

[The command line](../architecture/cli.md) plans 18 commands up to M8, 8 of them in M1. Slice 0.3 of M0 built a table by hand, with `--help`, `--version` and no command yet. Dispatch and help read the same table at run time, so a generator would only write this table. It would not remove a second list, because there is none.

## Decision

- One static table in `Cli`, written by hand, describes each command: name, help text, arguments, options and handler. Dispatch, `--help` and completion read it. `src/` has no second list of commands.
- The table names each handler in code. Nothing scans with reflection.
- The table declares which options have a value. The parser checks all arguments before the handler runs.
- What the table does not have ends with exit code 2. There is no fallback that runs arbitrary commands, and no text from a plan selects a command, an option or a handler.
- A command in the table is supported. This authorizes nothing: the registry and the policy decide what a plan may do.
- No generator makes command metadata. Look at one again, in a new ADR, when the table has more than 30 commands or when `src/` needs a second list written by hand. A generator may read only a declarative source that a person reviewed.

## Consequences and risks

The build needs no more tools or packages, and a new command is visible in the diff. The price is a small parser of our own, with its tests.

The strongest argument against this decision is that the evidence is thin. The parts that a generator or a library does well are the ones that do not exist yet: options with values, names of two words such as `report show`, and completion. The table cannot express them today, so M1 must extend its types and the parser first. The compiler also does not prove that a handler and its declared options agree. We accept this, because a later generator can write the same table and the handlers stay. The limit of 30 is a choice, not a measurement.

## Alternatives considered

- A source generator or a separate generator step: also works with AOT, but adds a build component and output to review.
- A library for command lines: a second run-time package. Nobody tried one here.
- Discovery through reflection: it does not fit AOT, and no single place lists the commands.
- Untrusted strings from a plan that go directly to a shell: a plan could then run anything.

## Acceptance criteria

M0 shows:

- The Native AOT publish has no warnings.
- A snapshot test covers the help. A command that only a test adds to the table appears in the help and runs its handler.
- An unknown command, option or argument ends with code 2, and no handler runs.

M1 has to show:

- Snapshot tests cover completion and the help with all commands of M1.
- An option without its value ends with code 2, and no handler runs. For each command, a test uses every declared option.
- A plan whose `tool` is the name of a command, an option or a handler is refused as an unknown capability.
- A supported command does not run a plan that the policy refuses.

## Verification boundary

The Nkube repository that the maintainer supplied shows an implementation pattern. This ADR does not claim that LocalAI implements it, that its security was validated, or that the two projects have the same features. Nkube remains non-public, and this ADR includes no proprietary code.
