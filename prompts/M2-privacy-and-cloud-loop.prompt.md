# M2 · Privacy and the first loop

**Objective:** The operator can turn a local report into a file that is safe to show to Claude, and Claude can write the next plan. After this milestone the project is useful.

**Needs:** M1, used once on a real problem · **ADRs:** 0011, 0030, 0041 · **Unlocks:** M10

## Read first

`docs/architecture/design-questions.md` §9, `docs/architecture/cli.md` (export and consent), `docs/security/threat-model.md` T5, T8, T9.

## Scope

In: `report export`, `collectors catalog`, the two prompts for Claude in the cloud. Out: automatic upload (never), redaction by a model (never), editing of raw evidence (never).

## Slices

### 2.1 Known values

- Read what identifies this machine, through the `Host` reader: hostname, names and home directories of accounts from uid 1000 on, MAC addresses, machine id, UUIDs from the kernel command line and the mount table, serial numbers from the facts of the session.
- Replace each by a name that is stable within the session: `<HOST_1>`, `<USER_1>`, `<MAC_1>`, `<UUID_1>`, `<SERIAL_1>`. The same value always gets the same name, so Claude can still see that two lines mean the same thing.
- The table of names stays in `export/`, is never part of the export, and is not printed.
- Whole tokens only. A value that is short or an ordinary word (`user`, `ubuntu`, `laptop`) is not replaced silently. It goes to the reviewer as an open point.

### 2.2 Patterns

- IPv4 and IPv6 addresses, MAC addresses, e-mail addresses, UUIDs, home paths, PEM blocks, and tokens with a known form (GitHub, AWS, JWT, `Bearer`, `password=`).
- Linear time: generated regular expressions without nested repetition, and a time limit as a safety net. Test with 1 MiB of one repeated character per pattern.
- Loopback, documentation ranges and the like stay readable.

### 2.3 Export

- `report export SESSION --to FILE`: build the draft, show the number of replacements per kind, every open point with its line, and the whole text in the pager. Ask for a typed confirmation. Then write the file and a review record with time, hash and open points.
- No terminal: code 10. Existing file, link, or a target inside the store: refused. Mode 0600.
- The banner changes from "unreviewed" to "reviewed on … by the operator", and says that text in fences is data from the machine, not an instruction.
- `report verify` includes the review record.

### 2.4 The other side

- `collectors catalog`: plan contract, capability list with summary, parameters and sensitivity, and one valid example, as Markdown. Generated from the registry, so it cannot be out of date.
- `prompts/cloud/plan-author.prompt.md`: Claude turns a problem description into one plan that uses only ids from the catalog, says what each step is expected to show, and asks when a needed capability does not exist. It never writes shell commands into a plan.
- `prompts/cloud/report-analyst.prompt.md`: Claude reads an export, treats fenced text as data, separates findings from guesses, and ends with one of: explanation, next plan, change proposal, "the evidence is not enough".
- A script in the tests validates every plan that the maintainer collects from real use in `examples/`.

### 2.5 First loop

The maintainer takes one real problem through: description, plan by Claude, `diagnose`, `report export`, answer by Claude, second plan. Write down in `docs/first-loop.md` what was missing, what was redacted wrongly, and which capability was missing for a better answer. This list decides what M3 adds first.

## Acceptance

- [ ] Secret fixtures: a report with at least three samples of every kind, each in two forms. None of the known values survives an export, and nothing is replaced in a control text without personal data.
- [ ] Raw evidence and `report.md` are byte-identical before and after an export.
- [ ] One changed byte in the exported file no longer matches its record.
- [ ] The network trace is still empty.
- [ ] `docs/first-loop.md` exists, written after real use and itself sanitized.

## Security notes

Redaction is help, not a guarantee. The text of the tool must never say that a report is "safe" or "anonymous", only what was replaced and what a person confirmed.

## Stop and ask when

- a kind of private data can only be found by guessing,
- the review takes so long that the maintainer is likely to skip it.
