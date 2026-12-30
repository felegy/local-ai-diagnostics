---
name: milestone
description: Work on one milestone of the roadmap, one slice at a time, from the entry check to a pull request that is ready for review. Started by the user with a milestone and an optional slice, for example "M1" or "M1 1.2".
argument-hint: "[M0..M10] [slice]"
disable-model-invocation: true
---

# Work on a milestone

Requested: $ARGUMENTS

One run does **one slice** and then stops, also when the next one looks small.

## 1. Entry

Read `CLAUDE.md`, the brief `prompts/<milestone>-*.prompt.md`, everything under its "Read first", and `docs/roadmap.md` (rules for every milestone). Then check:

- The ADRs of the milestone are Accepted (`docs/ADR/README.md` and the files themselves). M0 is the exception: its first slice prepares that.
- The milestone before is merged. For M2 and later it has been used for real; ask if you cannot see it.
- The decisions the brief needs are made (`docs/architecture/review.md`).
- The working tree is clean, and the branch comes from a fresh `main`.

Something is missing? Name it, say who can solve it, and stop. Without a slice in the request, take the first one whose result is not on `main`.

## 2. Plan

Show in at most one page: what the slice delivers, the files, the tests that come first, which contract or threat model row it touches, and what it leaves out. If the brief is wrong or unclear, say it here. **Wait for the go-ahead.**

## 3. Build

- Write the failing tests, then the code. Hostile input before the happy path.
- Use `add-collector`, `change-contract` and `sandbox-profile` where they apply.
- A decision that no ADR covers stops the work: use `adr`, ask, then go on.
- Stay inside the slice. Put what you notice elsewhere on a list for the end.

## 4. Check

1. `run-checks`.
2. `security-audit` on the difference to `main`, if the slice reads foreign bytes, touches files, processes, privacy, the sandbox or a change. Fix real findings with a test each.
3. Go through the acceptance criteria of the brief that belong to this slice. Each needs a command and its output.
4. L3 and L4 tests: give the user the exact command. Do not run them, and do not report them as passed.

## 5. Close

- Documentation in the same change: overview, contracts, CLI, threat model row with its test, the brief itself if it was wrong.
- Commit as the `git` skill says. Prepare the pull request: a title in the format of a commit message, and a text with what changes, **Checked** with output, **Not checked**, open points from step 3. Push only when the user asked for it.
- Report in a few lines what works now that did not work before, and name the next slice. Stop.
