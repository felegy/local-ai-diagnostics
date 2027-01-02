# Architecture

LocalAI Diagnostics is one short-lived command line program that turns a plan into evidence, facts, findings and a report. It has no server, no database, no plugin loader and no network code. A local model is optional. A separate root program, which the operator starts, makes changes to the system.

Contents: [who decides what](#who-decides-what) · [trust boundaries](#trust-boundaries) · [pipeline](#diagnostic-pipeline) · [capabilities](#capabilities) · [modules](#modules) · [sessions](#sessions) · [budgets](#budgets) · [deployment](#deployment-on-the-image) · [repository](#repository)

## Who decides what

| | Decides | Sees | Can cause at most |
|---|---|---|---|
| Core (deterministic) | what is allowed, what is a fact | everything that was collected | read-only collection |
| Local model | nothing | findings and facts within a token budget | a report section labeled as hypothesis. From M5 on also a request that policy checks |
| Claude in the cloud | nothing on the host | the text the operator exported | a plan or change set that the operator carries in |
| Operator | consent, sharing, every change | everything | the only one who moves data out or changes the host |

ChatGPT and Claude Code count as cloud. An agent that develops this project must not run it against the live host or read the session store, because its context leaves the machine. It works with fixture roots. See [CLAUDE.md](../../CLAUDE.md).

## Trust boundaries

```mermaid
flowchart LR
  claude["Claude (cloud)<br/>untrusted author"]
  operator(["Operator"])
  subgraph laptop["Laptop"]
    core["local-agent<br/>user rights, no network code"]
    store[("Session store<br/>0700 in the home directory")]
    subgraph sandbox["Bubblewrap, no network"]
      tool["Collector program"]
      model["llama-completion"]
    end
    hosttool["Host collector<br/>(exception, needs consent)"]
    apply["local-agent-apply<br/>root, one transaction"]
  end
  image[("Image repository")]

  claude -->|plan, change set| operator
  operator -->|plan| core
  core <--> store
  core -->|fixed arguments| tool
  tool -->|stdout| core
  core -->|facts, findings| model
  model -->|JSON proposal| core
  core -->|fixed arguments| hosttool
  hosttool -->|stdout| core
  store -->|reviewed export| operator
  operator -->|sanitized report| claude
  operator -->|sudo and hash| apply
  core -->|patch file| operator
  operator -->|commit| image
```

Everything that enters the core is data: plans, collector output, model output, log text. None of it can name a program, a path to run, a limit or a policy. The threats and controls are in the [threat model](../security/threat-model.md).

## Diagnostic pipeline

```mermaid
flowchart TD
  plan["Plan bytes"] --> parse["Strict parse and type check"]
  parse --> resolve["Registry and policy<br/>resolved plan"]
  resolve --> consent{"Operator agrees?"}
  consent -->|no| stop["Exit 4, nothing collected"]
  consent -->|yes| collect["Collectors, one after another"]
  collect --> artifact["Artifacts, hashed"]
  artifact --> facts["Facts (typed)"]
  facts --> findings["Findings (rules)"]
  findings --> report["report.md"]
  findings -.->|"--analyze"| llm["Local model"]
  llm -.->|hypotheses| report
```

- `validate` runs the first two steps and prints the resolved plan: what will run, what it reads, and how sensitive it is. It collects nothing and asks for no consent.
- Collectors run in plan order, one at a time. There is no dependency graph and no parallelism, because both cost determinism and save almost nothing.
- Artifacts are never changed. Facts, findings and the report can be rebuilt from them, byte for byte.
- A failed collector does not stop the session. It becomes an entry under "Not collected", and the outcome is `partial`.

## Capabilities

The brief names 23. M1 has three. If a real problem needs another one, add it with the `add-collector` skill. Classes are defined in [ADR-0039](../ADR/0039-ADR_collector_execution_classes.md).

| Capability | Class | Source | As the desktop user | Sensitivity | From |
|---|---|---|---|---|---|
| `system.kernel` | native | `/proc/sys/kernel/osrelease`, `/proc/sys/kernel/tainted`, `/etc/os-release`, `/proc/cmdline` | yes | personal: LUKS and filesystem UUIDs | M1 |
| `graphics.drm_connectors` | native | `/sys/class/drm/card*-*/` | yes | low | M1 |
| `graphics.edid` | native | `/sys/class/drm/card*-*/edid` | yes | personal: monitor serial number | M1 |
| `graphics.driver` | native | `/sys/class/drm/card*/device`, `/sys/module/i915/parameters` | mostly, some parameters are root-only | low | M3 |
| `graphics.display_modes` | native | DRM get ioctls on `/dev/dri/card*` | for the user at the screen | low | M3 |
| `logs.kernel`, `logs.drm`, `logs.systemd` | sandboxed | `journalctl` on the journal files | no, see [decision 3](review.md#decisions-for-the-maintainer) | personal | M3 |
| `system.mounts` | native | `/proc/self/mountinfo` | yes | personal | M3 |
| `system.memory`, `system.cpu`, `system.hardware` | native | `/proc`, `/sys` | yes, but serial numbers are root-only | low | on demand |
| `system.boot` | native | `/sys/firmware/efi`, `/proc/cmdline` | mostly | personal | on demand |
| `system.services` | host | `systemctl` over the system bus | yes | personal | on demand |
| `session.display_server` | native | session variables | yes | low | on demand |
| `session.gnome` | host | session bus | yes | personal | on demand |
| `btrfs.filesystems`, `btrfs.usage` | native | `/sys/fs/btrfs` | yes | low | M6 |
| `btrfs.subvolumes`, `btrfs.snapshots` | native | subvolume info ioctl, `/.snapshots` | names yes, full list no | low | M6 |
| `containers.podman`, `containers.logs`, `containers.inspect` | host | `podman` with a field list | yes | secret-prone: environment variables | last |

SysMon (ADR-0027) can become a `host` capability through `sysmon-mcp --check`, which prints one JSON object and exits. That needs no socket and no MCP client.

## Modules

One executable does everything that runs without privileges ([ADR-0033](../ADR/0033-ADR_single_binary_multiple_roles.md)). It has one role today, the command line. If there is ever an adapter role, it gets a fixed entry point and its own list of capabilities. No role grants a right. The model and the repair helper are separate processes, as ADR-0033 asks, and separate programs ([ADR-0044](../ADR/0044-ADR_change_transaction_and_repair_helper.md)).

There is one project, with one namespace per module. No test enforces the last column yet. Some tests enforce less than that. One refuses a .NET assembly reference that is not on a short list, so the use of `System.Net.Sockets` or `System.Diagnostics.Process` fails the tests. Another one searches the sources for the texts `System.Net` and `System.Reflection`. It does not find reflection that needs neither text, for example `typeof(T).GetMethods()`. A third group of tests, `NativeImportTests`, reads the compiled program. It refuses a native import that is not in its list or not in `Host`, other ways into native code or raw memory, `AllowUnsafeBlocks`, and native libraries in the build files. A new import needs an ADR that amends [ADR-0045](../ADR/0045-ADR_native_file_open_and_type_check.md). None of these tests sees any other boundary between two modules.

| Module | Does | From | Must not |
|---|---|---|---|
| `Cli` | command table, arguments, consent, exit codes | M1 | contain rules or parsing |
| `Documents` | strict YAML and JSON, contract types, limits | M1 | touch the file system |
| `Policy` | registry lookup, limits, sensitivity, resolved plan, consent rule | M1 | read anything from a plan as permission |
| `Capabilities` | descriptors, native collectors, parsers | M1 | read a path that is not declared |
| `Host` | bounded reader for regular files, with the only native imports ([ADR-0045](../ADR/0045-ADR_native_file_open_and_type_check.md)), and the root-prefixed reader. From M3 the only place that starts processes | M1 | use a shell, `PATH` or the inherited environment, or depend on another module |
| `Evidence` | session directory, states, hashes | M1 | change an artifact |
| `Findings` | rules over facts | M1 | read files or the clock |
| `Reports` | Markdown from stored data | M1 | read the clock or the live host |
| `Privacy` | known values, patterns, pseudonyms, export | M2 | write an export without confirmation |
| `Sandbox` | Bubblewrap arguments, limits, checks | M3 | fall back to no sandbox |
| `Inference` | prompt budget, model run, output check | M4 | pass on unchecked output |
| `Btrfs` | layout, snapshot checks, tree comparison | M6 | delete a snapshot |
| `Changes` | prepare, change set, build proposal | M7 | start a privilege tool |

`LocalAgent.Apply` (M7) is a second project and a second binary. It contains the change set reader, the snapshot check and nothing else.

Nothing references `System.Net`.

## Sessions

```mermaid
stateDiagram-v2
  [*] --> Created
  Created --> Validated
  Validated --> Collecting
  Collecting --> Analyzing: --analyze
  Collecting --> Reporting
  Analyzing --> Reporting
  Reporting --> Completed
  Created --> Failed
  Validated --> Failed
  Collecting --> Interrupted
  Analyzing --> Interrupted
  Reporting --> Interrupted
  Completed --> [*]
```

The session directory is created after the consent, so a refused plan leaves nothing behind. `Completed` carries an outcome: `complete` or `partial`. An interrupted diagnostic session is not resumed. Collection is cheap and read-only, so a new session is simpler and has consistent timestamps. The partial evidence stays readable. Change sessions have their own states, see [ADR-0044](../ADR/0044-ADR_change_transaction_and_repair_helper.md).

```
~/.local/state/local-agent/sessions/20261230T101502Z-hdmi-resolution-7f3a/     0700
  session.json            header, states, outcome, tool versions
  plan.yaml               the bytes that were given
  resolved-plan.json      what policy made of it
  evidence/E003-graphics.edid/
    record.json           capability, parameters, times, status, limits, hashes
    raw/                  artifacts
    facts.json
  findings.json
  analysis/               M4: prompt, model id and hash, raw answer, checked answer
  report.md
  manifest.json           SHA-256 of every file above, written on completion
  export/                 M2: reviewed text, review record, local pseudonym table
```

Files are written to a temporary name, flushed and renamed. Hashes show a change, but they do not prove who made the files. The store is in `@home`, so it survives a rollback of the root file system.

## Budgets

Starting limits, enforced in code from the milestone that adds the part. Replace them with measured values from the target.

| | Limit |
|---|---|
| Core, three native collectors | 32 MiB peak RSS, 100 ms without waiting for the operator |
| Plan | 64 KiB, depth 8, 2000 nodes, 10 steps |
| Collector | 30 s, 1 MiB stdout, 64 KiB stderr, 256 MiB, 32 processes |
| Model run | 180 s, 4 threads, 4096 tokens context, 512 tokens output, 3 GiB, no swap |
| Follow-up rounds (M5) | 3 rounds, 4 extra collector calls |
| Session | 16 MiB on disk |

ADR-0017 has one limit of ten collector calls. The example plan already uses eight, so follow-ups get their own small budget.

## Deployment on the image

| File | Place |
|---|---|
| `local-agent` | `/usr/local/bin` |
| `local-agent-apply` (M7) | `/usr/local/sbin` |
| `llama-completion` (M4) | `/usr/local/lib/local-agent/` |
| Models (M4) | `/usr/local/share/local-agent/models/<id>/`, root-owned |
| Policy (M3, optional) | `/etc/local-agent/policy.json`, root-owned |
| Change records (M7) | `/var/log/local-agent/changes/`, root, 0700, on `@log` |

They come in as files of the image build (`overlay/` or a build stage). The image takes the very file that passed the checks, identified by its SHA-256, and does not build a second one ([ADR-0036](../ADR/0036-ADR_aot_artifact_distribution_and_gates.md)). This repository never writes to the image repository.

## Repository

```
CLAUDE.md                     rules for coding agents
AGENTS.md                     entry point for other coding agents
docs/collaboration/           approved agent workflow, or proposal until accepted
.claude/skills/               recurring work; .agents/skills links to it
prompts/                      one brief per milestone
docs/ADR/                     decisions, index with the milestone that needs them
docs/architecture/            this page, review, contracts, CLI, design questions, verified facts
docs/security/                threat model, sandbox profiles
docs/roadmap.md
schemas/                      generated from the contract types
examples/                     plans and records that CI validates
eng/                          scripts for people and CI
src/LocalAgent/               one project, folders are the modules above
src/LocalAgent.Apply/         M7
tests/LocalAgent.Tests/       unit and property tests, fixtures/
tests/integration.sh          checks on the published binary
tests/host/                   checks that need the real system, started by a person
tests/vm/                     checks that write to the system, only in a VM
```

The brief proposes eleven source directories plus `config/{agents,prompts,policies}`. One project is enough: the modules share one release and one trust level, and separate assemblies add nothing but project files. Prompt templates for the local model are embedded resources, because they are part of the tested behavior.

Build conventions follow [sysmon-mcp](https://github.com/felegy/sysmon-mcp) (same author, MIT): exact SDK in `global.json`, central package versions, lock files, warnings as errors, xUnit v3, fixture roots, an integration script against the published binary. Its `ProcFs`, `SystemCommand`, `MountInfoParser` and `JournalAccess` can be ported.
