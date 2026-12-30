---
name: add-collector
description: Add or change a diagnostic capability (collector) of local-agent. Use for a new entry such as graphics.driver or logs.kernel, a new fact in an existing one, or when a report says that a value is missing. Covers the choice of the execution class, descriptor, facts, parser, fixtures and tests.
---

# Add a collector

One capability per pull request. The contract is in `docs/architecture/contracts.md`, the planned list in `docs/architecture/overview.md#capabilities`.

## 1. Is it needed?

Name the real question and the fact that answers it. If an existing capability is one field away, extend that one. No collector "for completeness".

## 2. Choose the class

| Question | Then |
|---|---|
| Does the kernel show the value in `/proc`, `/sys` or a get-only ioctl? | `native` |
| Does the format belong to a tool (the journal)? | `sandboxed` |
| Does it need D-Bus, a socket or Podman? | `host`: stop, it needs an ADR and an entry in the threat model |

**Would the sandbox change the answer?** Mounts, processes, network, hostname and user ids look different inside. Such a value is `native`, or the result is wrong without any error. Inconvenience is never a reason for `host`.

Check who can read the source **as the desktop user on the target**, not as root and not in a container.

## 3. Descriptor

Fill every field. Rules:

- `reads` as narrow as possible: `/sys/class/drm/card*-*/edid`, not `/sys/class/drm/**`.
- `argv` is a fixed template with an absolute program. A parameter fills one whole argument, is checked as a whole string, and never starts with `-`.
- Fewest parameters possible. A parameter that the plan's author cannot know (a connector name) is optional and means "all".
- `sensitivity` with a reason:

| Class | Examples |
|---|---|
| `low` | versions, sizes, modes, states |
| `personal` | serial numbers, UUIDs, host and user names, addresses, paths below the home directory, log lines |
| `secret_prone` | environment variables, command lines of processes, configuration of accounts |

Leave out what is not needed instead of classifying it higher. Never read `/proc/<pid>/environ` or `cmdline`.

## 4. Facts

- Names end in their unit: `_mib`, `_khz`, `_ms`. Numbers are numbers.
- `null` with a warning for "not readable" and "not there", and the difference is visible.
- Foreign text only where a person needs it, through the shared cleaning, with a length limit.
- Lists have a limit and a count of what was dropped.

## 5. Parser

A pure function from bytes to facts. It accepts any bytes, never throws, never loops without a bound, and reports what it did not understand. Port from `sysmon-mcp` where a parser exists (`MountInfoParser`, `MemInfoParser`, `ZramParser`, `PsiParser`).

## 6. Fixtures and tests

Synthetic only. Take the *form* from a real file and invent the values. At least:

- normal, a second hardware variant, source missing, permission denied
- empty, cut off in the middle, over the limit
- hostile text: line break, backticks, control and bidi characters, invalid UTF-8
- mutation test over the bytes

Add the new paths with a reason to the allow-list of the trace in `tests/integration.sh`. For `sandboxed` add the program to `tests/host/sandbox.sh`.

## 7. Does it change a finding?

If the value answers a question directly, write a rule with a table test, and with "cannot tell" for the null case. Otherwise do not.

## 8. Documentation

The capability table in `overview.md` (source, access, sensitivity). `collectors show ID` on the published binary has to read like an answer to "when do I use this?": Claude sees only that text when it writes a plan.

Then `run-checks`.
