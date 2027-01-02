# Threat model

This page is a promise that a reviewer can check. If the code does not keep a statement here, that is a finding. Design reasons are in the [ADRs](../ADR/README.md), measured facts in [verified facts](../architecture/verified-facts.md).

## What is protected

1. The host: nothing changes without the operator's explicit approval of the exact content.
2. Private data: nothing leaves the machine without the operator's review.
3. The truth of the evidence: what the report calls a fact was measured, and it says how.

## Who is trusted

| Trusted | Not trusted |
|---|---|
| the kernel, root, the installed system packages | plans, change sets and scripts, whoever wrote them |
| the operator and the operator's running session | output of every program, log text, device names, EDID strings |
| this program and its pinned dependencies | the model file, llama.cpp, everything the model writes |
| | Claude in the cloud, ChatGPT, and Claude Code during development |

Out of scope: malware that already runs as the user. It can read the same sources and change the store. Hashes show a change, but they do not prove an author.

## Threats and controls

| # | Threat | Control | Proof | From |
|---|---|---|---|---|
| T1 | A plan asks for something harmful, by malice or by mistake | strict contract, registry, local policy, resolved plan shown before consent | Hostile corpus, and plans with a valid form that the registry refuses (unknown capability, wrong or unknown parameter), against the unit test build and the published binary (`tests/integration.sh`). Unit tests of the consent rule against [its table](../architecture/cli.md#consent). Nothing calls that rule until slice 1.6 of M1, so no test shows consent in a run | M1 |
| T2 | A parameter injects a command or an option | Argument lists, no shell. A parameter fills one whole argument. A leading `-` is refused | Parameter tests per capability. Now: wrong values of `connector` of `graphics.edid`, for example an option, a path or a wildcard, are refused by the unit test build and the published binary. A registry test requires a description and a rule for each parameter. No parameter reaches a program before M3, so no test covers argument lists | M1, M3 |
| T3 | Path traversal or symlinks | Ids checked as a whole string. The reader allows only declared paths. `--host-root` resolves inside its root. Store opened without following links | Traversal and symlink tests. Trace of opened files | M1 |
| T4 | Hostile text in evidence (log line, network name, monitor name) attacks the report or the local model | Clean, cut, long fence. The model gets facts, not logs | log line that closes a fence or forges a heading | M1, M4 |
| T5 | The same text reaches Claude with the report and steers the next plan or change | The report marks foreign text as data. Whatever comes back passes T1 or T13 again | report fixture with instructions inside a log line | M2 |
| T6 | Wrong or hostile model output | No authority. Contract check. Ids checked again. Failure means "analysis unavailable" | malformed, cut off and lying outputs | M4, M5 |
| T7 | A manipulated model file or a parser bug in llama.cpp | pinned hash, root-owned file, inference sandbox with a seccomp filter, no network | Changed hash. Socket and file access from inside | M4 |
| T8 | Private data leaves with a report | sensitivity per capability, known values replaced first, patterns second, review gate, no upload code | Secret fixtures. Network trace stays empty | M2 |
| T9 | The coding agent reads live evidence and so sends it to the cloud | fixture roots only, deny rules, no live runs by the agent | rule in `CLAUDE.md`, settings | M0 |
| T10 | Resource exhaustion by a collector or the model | Time, output, memory, task and disk limits. No swap for limited processes. The model is the first victim when memory runs out | endless output, fork bomb and memory tests. For the plan file: a FIFO, devices, files above the limit and the peak memory of `validate` (`tests/integration.sh`) | M1, M3, M4 |
| T11 | Escape from the sandbox, or a profile that is weaker than it looks | [invariants](#invariants), Bubblewrap checks, fail closed | negative tests on the target | M3 |
| T12 | A host collector becomes the easy way around the sandbox | exception list below, consent by typing the id | registry test: every `host` entry is in the list | M3 |
| T13 | A change does something other than what was reviewed | Declarative operations. Approval of a hash. The root-owned copy is hashed again before use | swapped file between review and use | M7 |
| T14 | The root helper is abused | Tiny, separate binary. Treats the user's session directory as hostile. No plan, no model, no network | symlink, ownership and race tests in a VM | M7 |
| T15 | No usable baseline although the snapshot command succeeded | Check of existence, read-only flag and parent. Label unique to the change | snapshot script that does nothing and exits 0 | M6, M7 |
| T16 | A rollback erases the record of the change | records on `@log` | rollback test in a VM | M7 |
| T17 | Compromised package, SDK, llama.cpp or model | exact versions, lock files, content hashes, a reviewed commit, own quantization, no downloads at run time | Locked restore in CI, and `eng/check-locks.sh` after a new restore and after the publish. Run without network | M1, M4 |

## Sandbox profiles

Both profiles were run with the Bubblewrap build of Ubuntu 26.04. The `collector` profile was also run with AppArmor and with its limits. What was run where is in [verified facts](../architecture/verified-facts.md#sandbox).

### Invariants

1. The root is a new tmpfs, read-only after setup.
2. Every mount destination lies on that tmpfs, never below another bind. This also keeps CVE-2026-87766 out of reach.
3. No writable bind. Output leaves through stdout and stderr.
4. No capabilities, no nested user namespace, a new session, a cleared environment.
5. `/usr/bin/bwrap` belongs to root and nobody else can write it. Version and AppArmor label go into the session.
6. If anything of this cannot be had, the capability is `unavailable` (exit 6). There is no weaker second try.
7. Every argument reaches the program as it was built. There is no shell, and `systemd-run` gets `--expand-environment=no`: without it a `$` in a path or argument is rewritten, and a bind can point to another directory.

### `collector`

```
/usr/bin/systemd-run --user --scope --quiet --collect --expand-environment=no
    -p MemoryMax=256M -p MemorySwapMax=0 -p OOMPolicy=kill -p TasksMax=32 --
/usr/bin/bwrap
    --unshare-user --unshare-pid --unshare-ipc --unshare-net --unshare-uts --unshare-cgroup-try
    --disable-userns --cap-drop ALL --new-session --die-with-parent
    --clearenv --setenv LC_ALL C.UTF-8 --setenv PATH /usr/bin --hostname sandbox
    --ro-bind /usr /usr --symlink usr/bin /bin --symlink usr/lib /lib --symlink usr/lib64 /lib64
    --proc /proc --dev /dev
    --size 1048576 --tmpfs /dev/shm --size 16777216 --tmpfs /tmp
    <read-only binds of the capability>
    --remount-ro / --chdir / --
<absolute program> <fixed arguments>
```

`OOMPolicy=kill` ends the whole sandbox when its memory is used up. Without it a pipeline can lose one part, go on, and look complete.

A capability adds only its own read-only binds. For the journal these are the journal directory and `/etc/machine-id`.

What a sandboxed program still sees of the host: `/proc/cmdline`, `/proc/version`, CPU and memory figures, and `/usr`. That is why `system.kernel` is `personal`.

### `inference`

The same with these differences: only `/usr/lib` and `/usr/lib64` instead of `/usr`, no `PATH`, four single files bound read-only (program, model, prompt, schema), a seccomp filter that denies at least `socket`, passed on stdin with `--seccomp 0`, `MemoryMax=3G`, `TasksMax=16`, and a raised `oom_score_adj` (`choom`), so that earlyoom and the kernel pick the model before the desktop.

### Host collectors

Exceptions to the sandbox. Each needs an entry before it is merged.

| Capability | Why not sandboxed | What it can reach | Fields it returns |
|---|---|---|---|
| none yet | | | |

## When something fails

| Failure | Result |
|---|---|
| Bubblewrap missing, blocked or not owned by root | sandboxed capabilities are `unavailable`, exit 6 or 5 |
| User scope with limits cannot be created | the same |
| Collector over its time or output limit | killed, record with `timeout` or `truncated` |
| Collector killed by somebody else | record with `failed`. The warning names the memory limit as the likely cause, not as a fact: earlyoom and the operator can do the same |
| Model missing, wrong hash, no memory, bad answer | the report is made without hypotheses |
| Crash or power loss | `Interrupted`, never `Completed`. A change session offers only `diff` and the rollback steps |
| Redaction finds nothing | the review is still required |

## Residual risks

- The deny rules for the coding agent cover its file tools and simple commands, not every program it starts. Developing in a container or VM without the session store is the stronger form.
- Redaction misses what it does not know. The operator's review is the control, not the tool.
- Bubblewrap and the kernel are the sandbox. A kernel bug breaks it.
- `/boot`, the ESP and firmware variables are outside every snapshot.
- A plan can ask for a harmless looking set of collectors whose combination says much about the user. The resolved plan is shown for that reason.
