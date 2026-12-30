# M8 · Build export

**Objective:** A change that has proven itself becomes a patch for the image repository, so that a rebuilt machine has it from the start.

**Needs:** M7 · **ADRs:** 0015, 0032 · **Unlocks:** M10

## Read first

The table under "Change set" in `docs/architecture/contracts.md`. In the image repository: `packages/`, `overlay/`, `yip/`, `scripts/verify-rootfs.sh`, `Makefile`.

## Scope

In: `change export ID` for declarative changes, output as a patch and a short description. Out: writing to the image repository, Git commands there, commits, builds.

## Slices

1. **Mapping.** One function per operation, from the applied operation (not from the diff) to a file in the repository. An operation without a place is listed as manual work, never guessed.
2. **Context.** With `--repo DIR` the command reads a checkout, to put a package into the right list, to see that the change is already there, and to find conflicts. It writes only the patch.
3. **Proof.** For each change propose a line for `verify-rootfs.sh` that would fail without it.
4. **Description.** Problem, session and change id, what was measured before and after, what to test. No raw evidence and nothing personal: the text goes through the same redaction and review as a report.
5. **Drift.** `/etc` files that differ from the image and belong to no recorded change are listed as open points, by name only.

## Acceptance

- [ ] `git apply --check` accepts every generated patch on the checkout it was made for.
- [ ] For each operation: apply in a VM, export, build the image with the patch, boot, and the check passes without the change set.
- [ ] The checkout is byte-identical before and after the export.

## Stop and ask when

- the image repository changed its structure.
