# M9 · Script repairs (optional)

**Objective:** Run a reviewed shell script through the same transaction, for the rare repair that no operation covers.

**Needs:** M7 · **ADRs:** 0013, 0029, 0044

Start this only when at least two real repairs could not be expressed as a change set. The first question for each of them is whether a new operation is the better answer.

## Rules

- A script gives up what M7 promises: no dry run, no list of what it touches, no automatic undo, no export. The tool says so before every run.
- Same transaction: hash of a root-owned copy, typed confirmation, verified snapshot, second snapshot, comparison, record.
- The confirmation shows the whole script, cleaned of characters that can hide text. Findings of the static check (downloads, `eval`, `rm -rf`, writes outside `@`, disk and boot tools, `sudo`) stand above it. The check is a reading aid, not a safety statement, and it never says "safe".
- Runs with a fixed interpreter, an empty environment, a time limit, without network by default, and with stdin closed. Output is captured and cut like any other foreign output.
- `/boot`, the ESP and other subvolumes are compared by hash before and after, because no snapshot covers them.
- The export is a checklist for a person, made from the comparison.

## Acceptance

- [ ] All VM cases of M7 again, plus: a script that hides text with control characters, starts a background process, ignores the time limit, tries the network, or edits its own record.
- [ ] Nothing in the core or in the model path can create, change or suggest running a script.
