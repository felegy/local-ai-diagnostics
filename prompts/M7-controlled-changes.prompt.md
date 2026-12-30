# M7 · Controlled changes

**Objective:** Apply a reviewed, declarative change set in one root transaction, with a verified snapshot before it and a record that survives a rollback.

**Needs:** M3, M6 · **ADRs:** 0005, 0013, 0018, 0029, 0033, 0044 · **Unlocks:** M8, M9

This is the most dangerous milestone. Refine this brief and have it reviewed before any code.

## Read first

`docs/architecture/contracts.md` (change set draft), `docs/security/threat-model.md` T13 to T16, `docs/ADR/0044-…`, and the snapshot and rollback scripts of the image repository.

## Scope

In: the change set contract, `change prepare`, `change show`, `change diff`, the helper `local-agent-apply`, the six kinds of operations, VM tests. Out: shell scripts (M9), automatic rollback, changes without a snapshot, changes to `/home`, `/usr`, `/boot` or the disk layout by `write_file`.

## Slices

1. **Contract.** Freeze change set v1. Paths: absolute, normalized, only below `/etc`, never `sudoers*`, `pam.d`, `shadow`, `passwd`, `crypttab`, `fstab`, `apparmor.d`, `local-agent`. The deny list lives in the helper, not only in the core.
2. **`change prepare`.** Copy, hash, inspect. Show for each operation: before, after, what it touches outside `@`, how it is undone, and where it would go in the image repository. Print the command for the operator. Exit code 10.
3. **`local-agent-apply`.** Second project, second binary, as small as possible. It is not a role of `local-agent` (decision 6 of the review; ADR-0033 alone would allow that). Steps in the order of ADR-0044. It treats the session directory of the user as hostile: opened without following links, one copy, hash of the copy, everything after that from the copy. It asks on the terminal for the change id, typed.
4. **Snapshot.** Call the image's script with a label that is unique to the change, then look for the new snapshot and check read-only flag and parent. No valid snapshot: stop before the first change. An operation that touches `/boot` also needs a verified copy of `/boot`; until that exists, `kernel_parameter` is refused.
5. **Operations,** one pull request each, `write_file` first. Each has: dry run, apply, check, undo. Write to a temporary name in the same directory, then rename, and keep owner, mode and extended attributes.
6. **Record and diff.** Second snapshot, full comparison from M6 with root rights, the plan in `validate:` run again by the core as the user. Records below `/var/log/local-agent/changes/`, root, 0700, and a copy without contents for the user.
7. **Rollback plan.** Print the exact steps with `workstation-rollback` and the undo of single operations. Never run them.

## Tests (L4, VM only)

| Case | Expected |
|---|---|
| artifact swapped after `prepare`, or during `apply` | refused, nothing changed |
| session directory replaced by a link, or owned by another user | refused |
| snapshot script does nothing and exits 0 | refused before the first change |
| disk full, power cut after each step | never `Completed`; `change show` says what is certain |
| rollback after a change | the system is as before, the record is still there |
| an operation on a denied path | refused by the helper, also with a manipulated core |

## Acceptance

- [ ] The core has no code that starts `sudo`, `pkexec`, `run0` or a setuid program, checked by a test over the sources.
- [ ] The helper has no network code, no plan parser and no model code, and its size is in the pull request.
- [ ] Every row above ran in a VM made from the image, output attached.
- [ ] The `security-audit` skill ran on the whole helper in a fresh session, and a person read every line of it.

## Stop and ask when

- an operation cannot be undone,
- anything needs root in the core.
