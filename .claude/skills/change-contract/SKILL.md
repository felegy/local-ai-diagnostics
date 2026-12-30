---
name: change-contract
description: Change a document contract of local-agent safely, that is the plan, evidence record, facts, findings, session, model answer, change set or the JSON output. Use when adding, renaming or restricting a field, touching the YAML profile or a limit, when a schema file changes, or when an old document no longer loads.
---

# Change a contract

The rules are in `docs/architecture/contracts.md`, the reasons in ADR-0040 to ADR-0042. The C# type is the source. `schemas/*.json` is output.

## 1. What kind of change?

| Change | Version |
|---|---|
| New optional field | stays |
| New required field, removed or renamed field, narrower or wider check, other meaning | new version, migration note in `contracts.md` |
| New fact | the version of the capability stays |
| Fact with another meaning or unit | new version of the capability |
| Limit of the parser (size, depth, nodes) | stays, but threat model T10 and the tests change |

A document that comes from outside gets no field that grants something: no model, limit, path for output, sensitivity, redaction, program or privilege. If a field does that, it belongs into local policy (ADR-0041).

## 2. Change it

1. Type and attributes. Optional means absent, never null.
2. If attributes cannot express the rule (a relation between two fields), extend the semantic validator.
3. Run the tests: the schema test fails and shows the difference. Read it, then update the file with `UPDATE_SCHEMAS=1 dotnet test`.
4. `examples/`, the tables in `contracts.md`, and from M2 on the prompts in `prompts/cloud/`.

## 3. Prove it

- One file per new way to be wrong in the corpus of refused documents, with the expected code and position.
- The corpus gives the same verdicts with the JIT build and with the published binary.
- An independent validator accepts the examples against the generated schema.
- For stored documents (evidence, session): a sample written by the last release still loads, or is refused with a message that says which version it needs. `report verify` on an old session is the test.
- The mutation test still ends every input in a document or in the error type.

## Traps

- `$` in a .NET pattern also matches before a final line break. Use `\z`.
- YAML has more than one spelling for the same value. Only `true`, `false` and JSON integers are typed, everything else is a string, and `no` is the string "no".
- `JsonSchemaExporter` marks optional members as nullable. The transform removes that, because the parser refuses null.
- An attribute that nobody reads looks like a check. Each one needs a test that fails without it.
- Validation is not authorization. A valid document can still be refused by policy, with code 4 and not 3.
