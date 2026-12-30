---
name: adr
description: Write, amend or supersede an architecture decision record in docs/ADR and keep its index in step. Use when a change needs a decision that no ADR covers, when an ADR contradicts another one or the code, or when the user asks to record a decision.
---

# Decisions

## When

Write one when the answer binds later work and somebody could reasonably have chosen otherwise: a new dependency, execution class, trust boundary, privilege, contract version, storage place or limit that others rely on. Do not write one for a name, a file split or something a test already fixes.

Read `docs/ADR/README.md` first. Is it covered? Is it covered twice? The higher number wins.

## How

- **Proposed:** correct it in place. **Accepted:** never change the decision. Write a new ADR that says `amends` or `supersedes`, and add one line to the old one that points to it.
- **Only the maintainer accepts.** Prepare the change of the status and ask.
- File name `NNNN-ADR_short_name_in_snake_case.md`. One decision per file, about 300 words.
- The next free number, counted after `git fetch` over `main` and open branches. `ls docs/ADR | cut -c1-4 | grep -E '^[0-9]+$' | sort | uniq -d` must print nothing.

```markdown
# ADR-NNNN: Title

- **Status:** Proposed
- **Date:** YYYY-MM-DD
- **Decision owners:** Project maintainers
- **Related:** amends ADR-…; refines ADR-…

## Context
The problem and the facts. What is measured, what is assumed.

## Decision
What holds from now on, in sentences that a test or a reviewer can check.

## Consequences and risks
Also the price, and who pays it.

## Alternatives considered
Each with the reason against it.

## Acceptance criteria
How to see that it holds.

## Evidence and limitations
Where the facts come from, and what nobody has tried.
```

The brief asks for four things with every architectural change: the reason, the affected parts, the way for existing data and code, and the ADR. Put the third into "Consequences".

## In the same change

- a row in `docs/ADR/README.md`: needed by which milestone, read together with what
- `docs/architecture/` and the threat model, where they say something else now
- `docs/architecture/verified-facts.md`, if a fact was checked
- the brief of the milestone

Before asking for acceptance, look for the strongest reason against the decision and write it under "Consequences and risks".
