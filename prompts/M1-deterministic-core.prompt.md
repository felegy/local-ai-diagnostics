# M1 · Deterministic core

**Objective:** `local-agent diagnose --plan examples/hdmi-resolution.yaml` collects with three native collectors, stores the evidence, derives findings by rules, and writes a local report that can be rebuilt byte for byte.

**Needs:** M0 · **ADRs:** 0001, 0002, 0003, 0005, 0008, 0009, 0010, 0016, 0018, 0020, 0021, 0022, 0023, 0033, 0034, 0035, 0037, 0039, 0040, 0041, 0042, 0045 · **Unlocks:** M2, M3, M6

## Read first

`docs/architecture/contracts.md` and `docs/architecture/cli.md` in full, because they are the specification. `docs/architecture/overview.md` for modules and the session layout. `docs/security/threat-model.md`, T1 to T5 and T10.

## Scope

In: `validate`, `diagnose`, `report show`, `report verify`, `collectors list`, `collectors show`, `sessions list`, `completion`. `system.kernel`, `graphics.drm_connectors`, `graphics.edid`. The five display rules. Out: child processes, sandbox, redaction, export, model, policy file. A command of a later milestone is an unknown command.

## Slices

### 1.1 Strict documents

- Module `Documents`: YAML events to `JsonNode` with the profile of `contracts.md`, then source-generated records. One error type with a stable code, message, line and column.
- Limits and patterns as attributes on the contract types, checked by one small validator.
- A test compares `schemas/diagnostic-plan.v1.schema.json` with the types, and `UPDATE_SCHEMAS=1` rewrites it. Remove `null` from optional members in the transform. The hand-written file in the repository is the target. Done: the schema of the plan is now [output of the types](../docs/development.md#schemas), with the same bytes as the hand-written file.
- `validate` only parses and checks for now. Done: it reads the plan file with the reader in the module `Host` ([ADR-0045](../docs/ADR/0045-ADR_native_file_open_and_type_check.md)), and it says that the tools were not compared with the registry. Slice 1.2 added this comparison.

Tests: each row of this table is a file and an expected code, run against the JIT build and the published binary.

| Input | Input |
|---|---|
| unknown field, also `output` and `analysis.model` | duplicate key, in YAML and in JSON |
| `Version` instead of `version` | `version: 2`, `version: "1"` |
| `optional: yes` | null, `~`, empty value |
| alias, anchor, tag, merge key | nested alias expansion |
| two documents | depth 9, 2001 nodes, 64 KiB + 1 byte, scalar of 4097 characters |
| invalid UTF-8, NUL byte, BOM | id with `../`, a slash, a trailing line break, 64 characters |

Done: the files run against the JIT build in the unit tests and against the published binary in `tests/integration.sh`.

Then a mutation test: 20 000 seeded byte changes of valid plans. Each ends in a plan or in the error type, in bounded time.

### 1.2 Registry and policy

- Static table of descriptors, no discovery. A test checks: unique ids, one class, native entries declare `reads`, every limit is within the global one. Done: `CapabilityRegistry` in the module `Capabilities`, with the three capabilities of M1.
- Resolved plan: steps with descriptor version, parameters, limits, sensitivity. An unknown id refuses the whole plan and lists the known ids. Done: `PlanResolver`, with the code `plan.unknown_capability`.
- Request and result types as in `contracts.md`, the same for every class (ADR-0034). Native collectors use them from the first one on. Done for the types. No collector exists until slice 1.3.
- Consent as a pure function of sensitivity, `--yes` and terminal, tested against the table in `cli.md`. Done: `ConsentRule`. Nothing calls it until slice 1.6.
- `collectors list`, `collectors show`, and the resolved plan in `validate`. Done.
- Negative test: a plan whose `tool` is the name of a command, an option or a handler is refused, either for a wrong form (`plan.pattern`) or as an unknown capability (`plan.unknown_capability`), and with nothing else (ADR-0035). The real names, such as `validate` or `--plan`, have a wrong form, because an id has two parts with a dot between them. Done: a unit test tries the real names of the command table. The files have names of that kind in the form of an id, and they run against the JIT build in the unit tests and against the published binary in `tests/integration.sh`.
- A tool id has no maximum length in the plan contract. Decide in this slice if it gets one. Decided on 2027-01-02: the contract gets none, and the schema does not change. A test limits the ids in the registry to 64 characters.
- The resolved plan must show the `params` of each step, because `validate` does not show them now. Done: in the text and in the JSON output.

### 1.3 Reader and collectors

- `Host` reader: bound to a root and to the declared patterns of one descriptor. Refuses other paths, anything that is not a regular file, and more bytes than the limit. With `--host-root` a link must not lead out of the root.
- Decide and document a rule for symbolic links before the reader is written. The entries of `/sys/class/drm` and the file `/etc/os-release` are normally symbolic links, and their targets are outside the declared patterns. The rule must say what the reader does with such a link. The fixture roots need links of this kind, and T3 in `docs/security/threat-model.md` and the list of opened files in `tests/integration.sh` must agree with the rule.
- `system.kernel`, `graphics.drm_connectors`, `graphics.edid`: collect bytes, store them, parse them with a pure function. Facts as in `contracts.md`.
- EDID: base block with checksum, detailed timings, name and serial descriptors. CTA-861 extension with video codes, the HDMI block including its own 4K codes (`HDMI_VIC` 1 to 4), and the maximum TMDS clocks. HDMI 1.4 monitors announce 4K at 30 Hz there, so without it a rule draws the wrong conclusion. Count blocks that were not decoded.
- `modes` in sysfs has names without refresh rates. Do not invent one.

Tests: fixture roots under `tests/LocalAgent.Tests/fixtures/roots/`, all synthetic, cross-checked once with `edid-decode`:

| Root | Shows |
|---|---|
| `hdmi-mode-offered` | 4K in the EDID and in the list |
| `hdmi-mode-filtered` | 4K and 2560x1440 in the EDID, but the list ends at 1920x1080. This is the form of a real case on the laptop |
| `hdmi-not-advertised` | EDID ends at 1920x1080 |
| `hdmi-4k30-vsdb-only` | 4K only through `HDMI_VIC` |
| `edid-bad-checksum`, `edid-truncated`, `edid-empty` | unreadable EDID |
| `edid-unknown-extension` | "cannot tell" |
| `nothing-connected` | only the internal panel |
| `hostile-names` | a monitor name with a line break, control characters and backticks |
| `fifo-and-links` | a FIFO as `edid`, a link that leaves the root |

A mutation test on EDID bytes: the parser never throws, never reads outside the buffer.

### 1.4 Sessions

- Directory 0700, files 0600, whatever the umask. Write to a temporary name, flush, rename. State changes are persisted before the step begins.
- `manifest.json` last. `Completed` only with a manifest.
- `sessions list` and `report verify`: hashes, then rebuild facts, findings and report and compare.
- SIGINT and SIGTERM end in `Interrupted`, code 130.

Test: kill the published binary with SIGKILL after a random delay, 200 times. Each session is either verifiable or not `Completed`, and `sessions list` never fails.

### 1.5 Findings and report

- The five rules and `cannot_tell` from `contracts.md`, as pure functions with a table test over the fixture roots.
- Report as specified: banner, order, dynamic fences, evidence links, "Not collected", the `--host-root` banner.
- `report show`.

Test: a line in foreign text with a longer run of backticks than the fence, a heading, an HTML comment and bidi characters cannot change the structure. Compare golden files, and rebuild each twice.

### 1.6 `diagnose` and gates

- Put it together with consent, exit codes and `--json`.
- Decide which id the operator types if several capabilities of a plan need a typed id. `docs/architecture/cli.md` does not say it. Write the decision there.
- `completion zsh` and `completion bash` from the command table. Snapshot tests for help and completion.
- `tests/integration.sh`: all of `cli.md` that exists, against the fixture roots. `strace` proves no network call and no opened host path outside the declared ones and the runtime's own (keep that list in the script, with a reason per line). Peak memory and time against the budgets.
- Measure on the target and replace the starting limits in `overview.md`.

## Oracles

A parser is not tested against its own output (ADR-0037). The tools run in CI or once by hand, never in the program. Differences that we want are listed next to the test.

| Part | Reference |
|---|---|
| YAML structure and scalar text | an independent parser without type rules (PyYAML `BaseLoader`), for every accepted plan |
| YAML types | the table in `contracts.md`: a fixed list of spellings with the expected type |
| Schemas and examples | an independent JSON Schema validator |
| EDID | `edid-decode`, once per fixture. The reviewed values stay in the test |
| Report | golden files that a person has read |
| JIT and Native AOT | the same corpus gives the same verdicts, facts and bytes |

## Acceptance

- [ ] `diagnose` on `hdmi-mode-filtered` ends with 0 and finding `display.mode_filtered` that links E002 and E003. The other roots give the finding in the table.
- [ ] `report verify` passes on a finished session and fails with 7 after one changed byte in any file.
- [ ] A plan with an unknown capability ends with 3 before any file of the host is opened.
- [ ] Peak memory below 32 MiB, and no run-time package except YamlDotNet.
- [ ] The maintainer ran it once on the target, and the report answered the question or said what is missing.

## Security notes

- In .NET `$` in a pattern also matches before a final line break. Use `\z`, or an id with a line break becomes a directory name.
- The EDID holds the serial number of the monitor, and the kernel command line holds disk UUIDs. That is why these capabilities are `personal`, and why every fixture is synthetic.
- Do not run `diagnose` without `--host-root` in an agent session, because the output leaves the machine.

## Stop and ask when

- a contract in `contracts.md` turns out not to work,
- a rule needs a value that these three collectors cannot give.
