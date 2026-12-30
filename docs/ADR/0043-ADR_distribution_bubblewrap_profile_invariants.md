# ADR-0043: Distribution Bubblewrap and Profile Invariants

- **Status:** Proposed
- **Date:** 2026-12-30
- **Decision owners:** Project maintainers
- **Related:** amends ADR-0004, ADR-0028; refines ADR-0025, ADR-0026

## Context

ADR-0028 lists a pinned static Bubblewrap build as reusable. Ubuntu 26.04 already installs Bubblewrap with Flatpak and enables the AppArmor profile `bwrap-userns-restrict` for `/usr/bin/bwrap`. It allows the user namespace and strips capabilities from the children. A binary at another path has no profile, and `kernel.apparmor_restrict_unprivileged_userns=1` blocks it.

The distribution build has one known gap: 0.11.1-1ubuntu0.3 lacks the fix for CVE-2026-87766 (upstream 0.12.0). Ubuntu reverted it after a Flatpak regression (USN-8779-2). The flaw needs a mount destination that is created below untrusted content.

## Decision

Use `/usr/bin/bwrap`, by absolute path, after checking that it belongs to root and that nobody else can write it. Every profile keeps these invariants:

1. The sandbox root is a new tmpfs, made read-only after setup.
2. Every mount destination lies on that tmpfs, never below another bind.
3. No writable bind mounts. Output leaves through stdout and stderr only.
4. No nested user namespaces, no capabilities, a new session, a cleared environment.
5. Every argument reaches the program as it was built: no shell, and `systemd-run` with `--expand-environment=no`.

If the host lacks the AppArmor profile or a profile cannot keep the invariants, use a pinned build of at least 0.12.0 with an AppArmor profile derived from Ubuntu's, never `flags=(unconfined)`.

## Consequences and risks

Security updates arrive with the system. The version can differ between hosts, so each session records it. Invariant 3 replaces the "narrowly scoped writable output" of ADR-0004.

## Alternatives considered

The pinned build as default: has the fix, but needs its own AppArmor profile and its own CVE watch. Unprivileged Podman: a daemonless container engine is still far more code than needed.

## Acceptance criteria

Tests check the invariants on the generated argument list. Negative tests pass on the target. The AppArmor label of the child contains `unpriv_bwrap`. Bubblewrap version and label are part of the session record.

## Evidence and limitations

Package versions, the shipped AppArmor profile and the changelog were read from the Ubuntu archive on 2026-12-30. On the laptop the label of a sandboxed program is `bwrap//&unpriv_bwrap (enforce)`, with no capabilities ([host facts](../host-facts.md)). Invariant 5 comes from a test in a VM with the same versions: without the option a bind path with `${HOME}` in its name bound another directory.
