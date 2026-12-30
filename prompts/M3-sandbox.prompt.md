# M3 · Sandbox and foreign tools

**Objective:** External programs run in Bubblewrap with hard limits, or not at all. The first use is the journal.

**Needs:** M1 · decision 3 of [the review](../docs/architecture/review.md#decisions-for-the-maintainer) · **ADRs:** 0004, 0020, 0025, 0026, 0031, 0034, 0039, 0043 · **Unlocks:** M4, M7

## Read first

`docs/security/threat-model.md` with both profiles and the invariants, `docs/architecture/verified-facts.md` (sandbox), `docs/host-facts.md`. The `sandbox-profile` skill.

## Scope

In: process runner, `collector` profile, limits, `logs.kernel` and `logs.drm`, three more native capabilities, negative tests on the target. Out: the model profile (M4), Podman, D-Bus, a policy language.

## Slices

### 3.1 Process runner

- In module `Host`, the only place that starts a process. A unit test searches the sources for others.
- Absolute path, argument list, empty environment except what the caller names, `/` as working directory, stdin closed or a given byte array.
- Reads stdout and stderr at the same time, keeps up to the limit and drains the rest, so that the child does not block. Ends the child at the time limit and waits for it.
- Gives the same result type as a native collector (ADR-0034): status or reason, bytes, `truncated`, duration, exit code, program version.

Tests: endless output on both pipes, no output, a child that ignores SIGTERM, a double-forked grandchild, a missing program.

### 3.2 Profile and limits

- Builds the argument list of the `collector` profile in `threat-model.md`. A checker proves the invariants on every generated list, also for wrong input in the tests.
- Before use: `/usr/bin/bwrap` belongs to root, is not writable by others, and starts. Result and version go into the session.
- Wrapped in a user scope with `MemoryMax`, `MemorySwapMax=0` and `TasksMax`. If the scope cannot be created, the capability is `unavailable`.
- No fallback, no option to switch the sandbox off.

### 3.3 Negative tests on the target

`tests/host/sandbox.sh` and `tests/host/limits.sh`, started by a person. Each check has a control that shows the opposite outside of the sandbox, otherwise it proves nothing.

| Inside the sandbox | Expected |
|---|---|
| read the home directory, `~/.ssh`, `/run/user`, `/etc/shadow` | does not exist |
| connect to the D-Bus, Podman and SysMon sockets, also abstract ones | fails |
| TCP and DNS to loopback and outside | fails |
| new user namespace, mount, `ptrace` of the parent | fails |
| write anywhere except `/tmp` and `/dev/shm`, and more there than the limit | fails |
| more memory, more processes, more time than allowed | killed, and nothing is left running |
| descriptors, environment, hostname | only 0 to 2, two variables, `sandbox` |
| AppArmor label | contains `unpriv_bwrap` |

### 3.4 Journal

- `logs.kernel` and `logs.drm`: `journalctl` with a fixed template (`--directory`, current boot, JSON, a line limit), journal directory and machine id bound read-only.
- Keep time, priority, unit or subsystem and message. The message field is not always a string: null when it is too long, a list of numbers when it is not printable UTF-8, a list of strings when the field repeats. `logs.drm` filters in our parser, not with a pattern from the plan.
- Without access the record is `denied` with the fix as decided in decision 3. `journalctl` may only print a notice about it, so check stderr and not just the exit code (see `JournalAccess` in sysmon-mcp).
- If decision 3 is "file from the operator": `diagnose --attach logs.kernel=FILE`, `origin: operator`, same parser.

### 3.5 More native capabilities

`graphics.driver`, `graphics.display_modes` (DRM get ioctls; whoever opens the card while no compositor runs becomes master, so give that role up at once), `system.mounts`. Take first what `docs/first-loop.md` asked for. Use the `add-collector` skill for each, one pull request per capability.

### 3.6 In a VM

Run L3 in the QEMU harness of the image repository, so that it can be repeated without the laptop. Propose the needed hook there as a patch; do not push to that repository.

## Acceptance

- [ ] All of 3.3 passes on the target. The output is in the pull request.
- [ ] With `bwrap` made unusable (a VM, or a wrong owner in a test build) `diagnose` gives 5 or 6 and a clear reason, and native collectors still work.
- [ ] A plan with `logs.drm` works on the target, or says `denied` with the fix.
- [ ] `overview.md` has measured time and memory for a sandboxed collector.

## Security notes

Weaken the profile once on purpose (network, home directory, a capability) and see that the negative tests turn red. Never commit that version.

## Stop and ask when

- AppArmor, the user scope or the journal behave differently from `host-facts.md`,
- a tool needs a writable bind, a socket or `/run`: that is a `host` collector and needs an ADR.
