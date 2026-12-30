# ADR-0033: Collector Execution Classes

- **Status:** Proposed
- **Date:** 2026-12-30
- **Decision owners:** Project maintainers
- **Related:** refines ADR-0003, ADR-0004, ADR-0025, ADR-0031

## Context

The brief builds collectors before the sandbox, while ADR-0004 and ADR-0031 require isolation and fail closed. A sandbox also changes what a collector sees: inside a new mount and PID namespace `/proc/self/mountinfo` lists the mounts of the sandbox. A sandboxed `system.mounts` would report wrong facts without any error.

## Decision

Every capability declares exactly one class at compile time:

- `native`: C# code in the core process that reads declared paths through a root-prefixed reader. The reader refuses every path the descriptor does not declare. No child process.
- `sandboxed`: an external program in the `collector` Bubblewrap profile, with a fixed argument template.
- `host`: an external program or socket that cannot work in the sandbox (D-Bus, Podman). Cleared environment, absolute path, cgroup limits, an entry in `docs/security/threat-model.md`, and the operator's consent at run time.

Prefer them in this order. The first milestone ships `native` only. A `sandboxed` capability never falls back to `host`.

## Consequences and risks

The first milestone needs no sandbox and stays within ADR-0031. Native parsers belong to the trusted base, so they must handle any byte sequence. Each `host` collector is an exception that has to be argued for.

## Alternatives considered

One sandbox for everything: wrong facts, or holes for D-Bus and `/run`. Sandbox before the first collector: delays the first useful report and protects nothing while only our own code reads sysfs.

## Acceptance criteria

A registry test proves one class per capability, declared reads for `native`, a fixed template for the others. A trace of the published binary shows that a native run opens only declared host paths and makes no network system calls. Without a working sandbox a `sandboxed` capability ends as `unavailable`, exit code 6.

## Evidence and limitations

The mount table effect and the profile were checked with the Bubblewrap build of Ubuntu 26.04 on 2026-12-30, see `docs/architecture/verified-facts.md`. AppArmor and cgroup behaviour still need the real host.
