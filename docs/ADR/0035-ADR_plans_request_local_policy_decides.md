# ADR-0035: Plans Request, Local Policy Decides

- **Status:** Proposed
- **Date:** 2026-12-30
- **Decision owners:** Project maintainers
- **Related:** refines ADR-0021, ADR-0022, ADR-0030

## Context

The example plan in the brief sets `analysis.model`, `output.redact_sensitive_data` and `output.include_raw_evidence`. Plans come from the cloud and are untrusted, so they must not weaken a local decision. `diagnose --output report.md` would also put an unreviewed report outside the private store.

## Decision

A plan names capabilities, their parameters, optional steps and questions. It has no field for the model, limits, sensitivity, redaction or an output path. Unknown fields are rejected.

Model and limits come from compiled-in policy. From the sandbox milestone on, a root-owned `/etc/local-agent/policy.json` may narrow them, never widen them.

`diagnose` writes only into the private session store. `report export` is the only command that writes a file meant for sharing. It builds the redacted draft, shows what was replaced and what still looks suspicious, asks for a typed confirmation on a terminal, and records the hash of the exact text that was reviewed.

## Consequences and risks

The example plan of the brief is no longer valid: `output` and `analysis.model` go away. The operator has one more step before sharing. Redaction stays assistance, not a guarantee.

## Alternatives considered

Keep the fields as hints that can only tighten: more rules to explain, no gain. Leave review to discipline: the raw report is then the easiest file to share.

## Acceptance criteria

A plan with `output` or `analysis.model` fails with exit code 3. Export without a terminal fails with exit code 10. A file changed after the review no longer matches its record.

## Evidence and limitations

Design decision. Rejection of unknown fields was shown with a prototype, see `docs/architecture/verified-facts.md`.
