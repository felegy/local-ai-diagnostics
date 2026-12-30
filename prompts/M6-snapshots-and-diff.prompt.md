# M6 · Snapshots and diff

**Objective:** Show what changed between two snapshots of `@`, and what differs from the installed image. Read-only.

**Needs:** M1 · **ADRs:** 0012, 0014, 0029, 0044 · **Unlocks:** M7

## Read first

`docs/architecture/verified-facts.md` (target system). In the image repository `overlay/usr/local/sbin/workstation-snapshot`, `workstation-rollback`, and `write_etc_baseline` in `scripts/install.sh`.

## Scope

In: layout, snapshot list with validity, tree comparison, drift of `/etc`. Out: creating, deleting or restoring a snapshot, privileges, parsing send streams.

## Slices

1. **Layout** (`btrfs.filesystems`, `btrfs.subvolumes`, `btrfs.snapshots`, `btrfs.usage`): from the mount table, `/sys/fs/btrfs` and the subvolume info ioctl. Compare with the expected layout, and report nested subvolumes inside `@`: a snapshot does not contain them.
2. **`snapshots list`**: name, label, time, read-only flag, parent, and whether it can be a baseline. A snapshot is a baseline only if it is read-only and its parent is the current `@`. Labels are free text: a comma, a space or a line break in one is shown escaped and is not an error.
3. **`diff --from --to`**: walk both trees in sorted order without following links; compare type, mode, owner, size, time, link target, extended attributes; hash only the candidates. Classes: added, removed, content, metadata, link. Text differences only for small text files below `/etc`, cleaned and cut like all foreign text.
4. **Noise:** package updates, caches, generated files. Group by package with the dpkg file lists instead of hiding them.
5. **Drift of `/etc`** against `/var/lib/workstation/etc-baseline.sha256`: works without any snapshot and without privileges. Machines installed before 2026-12-07 do not have the file, the laptop most likely among them. Then the drift is unknown, with this reason. Never make the list from today's `/etc` and call it the installed state.
6. **What is not covered**, in every report: `/boot`, ESP, firmware variables, `@home`, `@flatpak`, `@log`, running state.

Without privileges some files cannot be read. They are listed as "not compared", with their number in the first line. The complete comparison runs in the helper of M7.

## Tests

L1 with two directory trees: every class, hard links, device files, a link loop, names with line breaks and invalid UTF-8, a file that vanishes. L4 in a VM with real snapshots: nested subvolume, a snapshot that is not read-only, a snapshot of a former `@` after a rollback.

## Acceptance

- [ ] The comparison of a tree with itself is empty, and the comparison of A with B is the mirror image of B with A.
- [ ] Neither tree changes, access times included.
- [ ] Time and memory for the real `@` on the target are measured. Only if they are not acceptable, open an ADR about send streams.

## Stop and ask when

- the layout on the target differs from `host-facts.md`.
