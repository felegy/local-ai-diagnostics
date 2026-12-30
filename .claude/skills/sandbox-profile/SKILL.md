---
name: sandbox-profile
description: Create, change or debug the Bubblewrap profiles and resource limits of local-agent. Use when a sandboxed collector or the model needs a file, fails only inside the sandbox, when bwrap, AppArmor, cgroup or seccomp behaviour matters, or after an update of Bubblewrap.
---

# Sandbox profiles

The profiles and their invariants are in `docs/security/threat-model.md#sandbox-profiles`, the measured behavior in `docs/architecture/verified-facts.md#sandbox`. The argument builder in module `Sandbox` is the only place that knows them.

## Never use

- a writable bind, `--bind /`, `--ro-bind / /`, `/run`, `/run/user`, a home directory, all of `/etc`, `/dev` from the host
- a mount destination below another bind. This keeps CVE-2026-87766 out of reach, which Ubuntu's build of Bubblewrap still has
- `--unshare-user-try`, `--not-a-security-boundary`, a second try with fewer options, an option or variable to switch the sandbox off
- a check that asks "am I in a sandbox?" through `/proc/self/uid_map`

## Give a program one more file

1. Find out what it opens: `strace -f -e trace=file <program>` outside the sandbox, with synthetic data.
2. Bind exactly this file or directory read-only, at the same path, on the root tmpfs. Entries in `/sys/class` are links into `/sys/devices`: bind both, or read the value natively.
3. Say in the descriptor why it is needed and what else becomes visible.
4. Is it a socket, `/run` or something writable? Then this is no longer a `sandboxed` capability. Stop and ask.

## A program fails only inside

| Sign | Usual cause |
|---|---|
| "No such file" for a program that exists | missing loader: `/lib64`, or a library outside `/usr` |
| Empty or strange values, no error | the value belongs to the namespace: mounts, processes, network, hostname. Make it `native` |
| "Read-only file system" | It wants a cache or state directory. Look for an option. `/tmp` is the only place |
| Permission denied on a bound file | the user cannot read it outside either. Group rights survive the user namespace, new rights do not appear |
| `setting up uid map: Permission denied` | AppArmor: `/usr/bin/bwrap` without its profile, or another binary |
| Exit code 137 that we did not cause | memory limit of the scope. earlyoom and the operator can do the same, so the record does not claim it |
| "Cannot fork" | task limit of the scope. Nothing is killed |
| An argument or path arrives changed, empty or as several | `systemd-run` without `--expand-environment=no` rewrites every `$` |
| Exit code 1, and it is not clear from whom | `systemd-run`, `bwrap` and the program all use it. Try the same chain with `/usr/bin/true` |
| Hangs | it waits for stdin or a terminal. Stdin is closed or carries the seccomp filter |

## Limits

- Order: `systemd-run --user --scope` with the limits, then `bwrap`, then the program. The scope starts the program in place, so our child is `bwrap`, and killing it ends the whole PID namespace.
- `--expand-environment=no` always. It is what keeps the arguments as they were built.
- `MemorySwapMax=0` always. Swap is zram here, so swapped memory is still memory.
- `OOMPolicy=kill` always. The default ends with 143 or 137 by chance, and `continue` lets a pipeline go on without one of its parts.
- File pages count against `MemoryMax`. For the model this includes the model file.
- Rely on `cpu`, `memory` and `pids` only. The laptop also has `io` and `cpuset`, a plain installation does not.

## Seccomp

Only for the model, and as an addition. The filter is a small deny list built at compile time and passed on stdin (`--seccomp 0`), because .NET cannot hand over another descriptor. Test that the program still gets an empty stdin afterwards.

## Tests

- L1: the invariant checker on every argument list the builder can make, and on prepared bad ones.
- L3, by the user: `tests/host/sandbox.sh` and `limits.sh`. Every negative check has a control outside the sandbox that succeeds. Without the control it may fail for another reason.
- After an update of Bubblewrap, AppArmor, systemd or the kernel: run L3 again and correct `verified-facts.md`.

A change of an invariant is a new decision: use the `adr` skill.
