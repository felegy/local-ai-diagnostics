# Schemas

Contracts for the documents that cross a trust boundary, as JSON Schema 2020-12. Their meaning is in [contracts](../docs/architecture/contracts.md).

Until M1 these files are hand-written targets. In M1 `diagnostic-plan` and `evidence-record` become output of the contract types ([ADR-0036](../docs/ADR/0036-ADR_strict_typed_contracts_generated_schemas.md)), and `model-analysis` follows in M4. After that nobody edits them by hand: change the type, regenerate, review the difference.
