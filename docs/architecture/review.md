# Review of the brief and the ADRs

Result of the first task in [`BASE.prompt.md`](../../BASE.prompt.md) (§15), 2026-12-30. The brief and its 32 ADRs hold together: the split into a deterministic core, an advisory model and a human-controlled repair path is right and stays. This page lists what did not fit, what was cut, and what the maintainer has to decide. Nothing is implemented yet.

## In short

- The useful minimum is smaller than planned: **three native collectors, a strict plan, an evidence store, a report, and a reviewed export.** It needs neither the sandbox nor the model.
- **Privacy moves to second place.** The first report is made to be shown to Claude, so review and redaction have to exist before that, not four milestones later.
- **Findings by rules come before the model.** The example problem (4K over HDMI) is answered by comparing two lists. The model has to beat that to be worth its 1 to 2 GB.
- **The diff comes before the changes.** It is read-only, and it is the tool that shows what a change did.

## Contradictions and how they are resolved

| # | Conflict | Resolution |
|---|---|---|
| 1 | ADR-0010 generates reports "in Rust", ADR-0019 pins `Cargo.lock`; ADR-0001 fixes C# | leftovers, corrected |
| 2 | "LIOS2" in the brief and in 17 ADRs; the image has LUKS2 with Btrfs and nothing called LIOS2 | a typing error for LUKS2, corrected |
| 3 | Collectors come before the sandbox, but ADR-0004 and ADR-0031 require isolation and fail closed | the first milestone has only native collectors, no foreign program runs: ADR-0039 |
| 4 | The example plan chooses the model and can switch redaction off; ADR-0022 lets no plan grant rights | these fields are removed: ADR-0041 |
| 5 | `diagnose --output` writes an unreviewed report anywhere; ADR-0030 exports only reviewed text | `report export` is the only way out: ADR-0041 |
| 6 | Up to 1 MiB per collector (ADR-0017), but 4096 tokens of context (ADR-0006) | a layer of typed facts and findings: ADR-0040 |
| 7 | Snapshot before authorization (ADR-0018), after it (ADR-0013, ADR-0029), or during `prepare` (brief) | authorize, snapshot, apply, in one root transaction: ADR-0044 |
| 8 | `change apply fix.sh` names a path, ADR-0029 approves a hash | apply by id from a root-owned copy: ADR-0044 |
| 9 | One executable (ADR-0002), but a separate repair domain (ADR-0013) | a second, small one from the change milestone on: ADR-0044 |
| 10 | The brief knows `@`, `@home`, `@flatpak`; the image also has `@log`, `@snapshots`, ext4 `/boot` and the ESP | records go to `@log`; `/boot` needs its own backup |
| 11 | MVP collectors are unprivileged (ADR-0005), but the installed user cannot read kernel messages | [decision 3](#decisions-for-the-maintainer) |
| 12 | A dry run is required for repairs (ADR-0029); a shell script has none | declarative changes first, scripts later and without that promise |
| 13 | No state for "done, but one collector failed" (ADR-0018) | `Completed` with outcome `complete` or `partial` |
| 14 | The end-to-end test ends in a repair; the laptop's HDMI port cannot do 4K at 60 Hz | a second scenario with a real repair, see [M10](../../prompts/M10-end-to-end.prompt.md) |

Nine pairs of ADRs overlap. They are not merged; the [index](../ADR/README.md) names the pairs and says which one wins.

## What was cut

| From the brief | Now |
|---|---|
| Dependencies between collectors | plan order, one after another |
| Resuming a diagnostic session | a new session; the old evidence stays readable |
| JSON Schema validation at run time | strict typed contracts, schemas generated from them |
| Eleven source directories, `config/` tree | one project with namespaces |
| Policy files from the start | compiled-in table; a root-owned file may narrow it from M3 on |
| A pinned Bubblewrap build with its own AppArmor profile | the system's Bubblewrap; the pinned build is the fallback |
| Parsing Btrfs send streams | compare two read-only trees; the stream only if that is measurably too slow |
| All 23 capabilities | three, then on demand |
| An MCP client for SysMon | `sysmon-mcp --check`, if at all |

## Decisions for the maintainer

The design uses the recommendation until the maintainer says otherwise.

| # | Question | Recommendation | Needed by |
|---|---|---|---|
| 1 | Accept the ADRs that the [index](../ADR/README.md) lists for M0 and M1? | yes, after M0 has written down its result for ADR-0035 | M0 |
| 2 | Licence? The repository is public and has none, so nobody else may reuse it | MIT, like the image and SysMon repositories | M0 |
| 3 | How do `logs.*` read kernel messages? | Add the user to `systemd-journal` in the image. That is less than a stock Ubuntu gives its first user (`adm`), and it needs no root code here. The price: every program of the user can then read the system journal. The alternative is a file that the operator exports with `sudo` for each case. On the laptop the messages are not readable today. The group was tried in a VM with the same versions and is enough, also inside the sandbox | M3 |
| 4 | Is the local model worth it? | Decide after the benchmark in M4, with the criteria written down before | M4 |
| 5 | Model track or change track first after M3? They do not depend on each other | the model first, as in the brief; swap them if repairs are needed sooner | after M3 |
| 6 | Is the repair helper a program of its own (ADR-0044), or a role of the same binary, which ADR-0033 would allow? | a program of its own: root then runs only the code that a change needs | M7 |

Smaller defaults that are easy to change now and hard later: the program is called `local-agent` as in the brief, the namespace is `LocalAgent`. "LocalAI" is not used in code or paths, because an established project for local inference has that name.

## The Nkube ADRs

ADR-0033 to ADR-0038 came after this review. They fit the design; this is what they changed in it:

| ADR | Effect |
|---|---|
| 0033 One binary, several roles | One executable for all unprivileged work. For the repair runner it asks for a separate process; ADR-0044 goes further with a second, small program: [decision 6](#decisions-for-the-maintainer) |
| 0034 Protocol apart from transport | One request and one result type from M1 on, before there is a second way to run a collector. No socket until an adapter needs one |
| 0035 CLI metadata and dispatch | One static command table with snapshot tests for help and completion. A generator only if the table becomes a burden |
| 0036 AOT artifact and packaging | The file that was tested is the file that is packaged and installed, identified by its hash |
| 0037 Tests against oracles | M1 names an independent reference for each parser and lists where we differ on purpose |
| 0038 Nkube reuse boundary | Nkube is evidence only: no code, no test keys, no shared package |

## Risks

| Risk | What reduces it |
|---|---|
| The model does not help at this size | rules first, benchmark with a stop criterion, everything works without it |
| Unprivileged reads are not enough for real problems | each gap shows up as "Not collected" with the reason; a file from the operator can fill it |
| The sandbox behaves differently on the target than in the lab | `eng/host-facts.sh` before M1, negative tests on the target in M3 |
| The project grows faster than its use | capabilities on demand; a milestone starts only when the one before is in use |

## Next steps

1. Read this page and answer decisions 1 and 2. Decision 3 can wait until M3.
2. Run `eng/host-facts.sh` on the laptop once more, with the external display connected. The first run confirmed the sandbox; the memory limit and a connected display are open ([verified facts](verified-facts.md#not-verified)).
3. Start `/milestone M0` in Claude Code. It begins with the ADRs and that output.
