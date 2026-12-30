# Design questions

The fifteen questions of the brief (§12). Each has the recommendation first, then the alternatives with their price.

## 1. Is Native AOT suitable?

**Yes.** A prototype with the strict parser is 4.3 MB, needs 9.5 MiB and 5 ms, without a runtime on the target.

| Alternative | Price |
|---|---|
| .NET with a runtime | a runtime package on the target, slower start, more memory |
| Rust or Go | no advantage for a program that waits for files and processes; loses the maintainer's experience |

Security: no code generation and no plugin loading at run time. A fix in the .NET runtime needs a new build. Complexity: low, the conventions exist in sysmon-mcp.

## 2. Native or external collectors?

**Native where the kernel offers a file, external where a format belongs to a tool** (the journal), host-side only as an exception.

| Alternative | Price |
|---|---|
| External tools for everything | a sandbox before the first result, output formats that change |
| Native for everything | own parsers for the journal format, D-Bus and Podman |

Security: native parsers are trusted code that reads hostile bytes, so they are fuzzed. Complexity: medium, one parser per capability. ADR-0039.

## 3. Where are the sandbox boundaries?

**Around every foreign program: one profile for collectors, a tighter one for the model.** Not around our own readers.

| Alternative | Price |
|---|---|
| One sandbox around everything | the core needs the store and the consent dialogue; collectors see the sandbox instead of the host |
| systemd service sandboxing | works, but user services cannot use all of it without privileges, and the output path is longer |
| Seccomp or Landlock only | does not hide what exists |

Security: see the [invariants](../security/threat-model.md#invariants). Complexity: medium, most of it is testing. ADR-0043.

## 4. May the model request collectors?

**From M5 on, and only parameterless requests or values that already appear in the facts.** Registry and policy decide as for a plan. M4 only prints the requests.

| Alternative | Price |
|---|---|
| Never | each follow-up needs a round through the operator |
| Free parameters | an injection path from log text into arguments |

Security: the worst case is a permitted read-only collector that nobody needed. Complexity: low once M4 works. ADR-0017, ADR-0024.

## 5. How is policy expressed?

**A table in code. From M3 on an optional root-owned file that can only narrow it.**

| Alternative | Price |
|---|---|
| A policy language or engine | a second language to review, for one user |
| A file in the home directory | anything that runs as the user can widen it |

Security: a limit cannot be raised without a new build. Complexity: low. ADR-0022, ADR-0041.

## 6. How is JSON validated?

**Typed contracts with strict source generation; schemas are generated from the types.**

| Alternative | Price |
|---|---|
| JsonSchema.Net at run time | four packages in the path of untrusted input, a licence term to track, schema and types can drift |
| Hand-written checks on a DOM | easy to forget a field |

Security: one definition of what is accepted. Complexity: low, prototype exists. ADR-0042.

## 7. Evidence without a database?

**Yes: one directory per session, files written atomically, a manifest at the end.**

| Alternative | Price |
|---|---|
| SQLite | a native library, a schema, and evidence that needs a tool to read |
| One large JSON file | rewriting everything for each step, binary data as text |

Security: ordinary file permissions, 0700. Complexity: low. ADR-0009.

## 8. Are sessions resumed?

**No.** An interrupted diagnostic session is marked and kept. An interrupted change is never continued: the tool shows what happened and how to roll back.

| Alternative | Price |
|---|---|
| Resume after a crash | evidence with two timestamps, and a second path through every state |

Security: no half-applied change is repeated. Complexity: removed. ADR-0018, ADR-0044.

## 9. How does redaction work?

**Known values first, patterns second, a person last.** The tool knows the hostname, user names, home path, MAC addresses, machine id and disk UUIDs of this machine, and replaces them by stable names such as `<HOST_1>`. Patterns then look for addresses, tokens and keys.

| Alternative | Price |
|---|---|
| Patterns only | misses names, which look like any other word |
| Blacking out | Claude can no longer see that two lines mean the same device |
| The local model redacts | cannot be tested, and rewrites evidence |

Security: help, not a guarantee; the export needs a confirmed review. Complexity: medium. ADR-0030, ADR-0041.

## 10. Are Btrfs snapshots a safe baseline?

**For `@` only, and only when checked.** The helper verifies that the snapshot exists, is read-only and comes from `@`.

| Alternative | Price |
|---|---|
| Trust the exit code of the snapshot script | it is 0 also when nothing was done |
| Snapshot all subvolumes | restoring `@home` would undo the user's work |
| An own snapshot scheme | two tools that delete each other's snapshots |

Security: `/boot`, the ESP and firmware variables need their own copy or a clear "not covered". Complexity: medium. ADR-0012, ADR-0044.

## 11. How are snapshots compared?

**Walk both read-only trees, compare type, mode, owner, size, time and link target, then hash the candidates.**

| Alternative | Price |
|---|---|
| Parse `btrfs send` streams | root, a binary format, still needs the trees for content |
| Hash everything | reads the whole root each time |

Security: read-only mounts, no link following. Complexity: medium; the stream stays an option if measurements ask for it. ADR-0014.

## 12. How do repairs get privileges?

**A second small program that the operator starts with `sudo`.** The core prints the command and never runs it.

| Alternative | Price |
|---|---|
| A role of the same binary, started with `sudo` | one file less, and ADR-0033 would allow it as a separate process. But root then runs a program that also holds the plan parser, all collectors and the report |
| polkit action or a root service | a permanent attack surface |
| Setuid helper | the most dangerous of all |

Security: the hash is checked on a root-owned copy, the security key touch of `sudo` proves that a person is there. Complexity: medium. ADR-0044.

## 13. Shell scripts or declarative changes?

**Declarative first.** Six kinds of operations cover files below `/etc`, units, packages, desktop defaults and kernel parameters. Scripts follow in M9, clearly marked, if they are still needed.

| Alternative | Price |
|---|---|
| Scripts only | nobody can say in advance what they touch; no dry run, no translation into the build |
| Ansible or similar | a runtime and a language that is more powerful than the review |

Security: the reviewer sees the effect, not a program. Complexity: medium. ADR-0013, ADR-0029.

## 14. How do repairs reach the build?

**As a patch file against the image repository.** Each declarative operation has exactly one place there, see [contracts](contracts.md#change-set-draft-for-m7).

| Alternative | Price |
|---|---|
| Commit automatically | an unreviewed path from the cloud into the operating system |
| Export the raw diff | mixes the fix with logs, caches and package updates |

Security: output only. Complexity: low for declarative changes, manual work for scripts. ADR-0015, ADR-0032.

## 15. What is the smallest MVP?

**M1 and M2:** `validate`, `diagnose`, `report`, `collectors`, `sessions`, three native collectors, five rules, reviewed export. It answers the example question of the brief and closes the loop with Claude once.

| Alternative | Price |
|---|---|
| M1 alone | a good report that must not be shared yet |
| With sandbox and journal | later, and still without a safe way to share |

Security: no foreign program, no network code, no privileges. Complexity: the lowest that is still useful.
