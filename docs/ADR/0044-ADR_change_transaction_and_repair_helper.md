# ADR-0044: Change Transaction Order and Repair Helper

- **Status:** Proposed
- **Date:** 2026-12-30
- **Decision owners:** Project maintainers
- **Related:** amends ADR-0002, ADR-0018; refines ADR-0012, ADR-0013, ADR-0029, ADR-0033

## Context

ADR-0018 takes the snapshot before the authorization, ADR-0013 and ADR-0029 authorize first, and the brief takes it during `prepare`. A snapshot of `@` needs root, so an unprivileged `prepare` cannot take one. An early snapshot also drifts from the state that the repair really changes. `change apply fix.sh` names a path whose content can change after the review. Records under `/var/lib` belong to `@` and disappear with a rollback.

## Decision

- Order: Created, Inspected, Prepared, Authorized, SnapshotCreated, Applying, Applied, Validating, Completed; Failed or Interrupted from any of them.
- `local-agent change prepare` is unprivileged. It copies the artifact into the change session, hashes it and prints the command for the operator. The core never starts `sudo`, `pkexec` or `run0`.
- A second small executable, `local-agent-apply`, runs as root in one transaction: copy the artifact into a root-owned directory, compare the hash of the copy with the approved hash, ask for a typed confirmation, snapshot, verify the snapshot, apply, snapshot again, record.
- Root-owned records live in `/var/log/local-agent/changes/`. That is the `@log` subvolume, so they survive a rollback of `@`.
- Snapshots follow the scheme of the image (`/.snapshots/<time>-<label>`) with a label that is unique to the change, because the image's script keeps only the newest five of a label. The helper checks that the snapshot exists, is read-only and comes from `@`: the script exits 0 also when it did nothing. Rollback stays with `workstation-rollback`.
- Declarative change sets come first. Shell scripts are a later, separate path without a dry run.

## Consequences and risks

Two executables from the change milestone on. The operator types one command more. `/boot` and the ESP are not part of any Btrfs snapshot, so a change that touches them needs a backup of its own.

## Alternatives considered

`sudo` for the core: root for the parser, the policy and the model output. A persistent root service: against ADR-0016. A setuid helper: more risk than `sudo`, which already asks for the security key.

## Acceptance criteria

A wrong hash is refused before the snapshot. A kill at any step never leaves Completed. The records are still there after a rollback in the VM test. The core contains no call to a privilege tool.

## Evidence and limitations

Layout and script behaviour were read from the image repository on 2026-12-30, see `docs/architecture/verified-facts.md`. Nothing was run on the host.
