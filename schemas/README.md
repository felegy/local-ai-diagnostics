# Schemas

Contracts for the documents that cross a trust boundary, as JSON Schema 2020-12. Their meaning is in [contracts](../docs/architecture/contracts.md).

The contract types in C# are the source of a schema ([ADR-0042](../docs/ADR/0042-ADR_strict_typed_contracts_generated_schemas.md)). The files change over to that one at a time:

| File | State |
|---|---|
| `diagnostic-plan.v1.schema.json` | output of the contract types |
| `evidence-record.v1.schema.json` | a hand-written target, until a later slice of M1 |
| `model-analysis.v1.schema.json` | a hand-written target, until M4 |

Do not edit an output file by hand. Change the type, [update the file](../docs/development.md#schemas), and read the difference.
