# ADR-0042: Strict Typed Contracts with Generated Schemas

- **Status:** Proposed
- **Date:** 2026-12-30
- **Decision owners:** Project maintainers
- **Related:** amends ADR-0008; refines ADR-0021, ADR-0023

## Context

ADR-0008 validates with JsonSchema.Net at run time. That pattern comes from Kubernetes CRDs, whose schemas are unknown at compile time. Here every contract is known at compile time (ADR-0002), and .NET 10 source generation can reject unknown members and duplicate properties itself.

## Decision

- Pipeline: YAML bytes → `YamlDotNet.Core.Parser` events → `JsonNode` → source-generated record.
- Serializer options: `UnmappedMemberHandling = Disallow`, `AllowDuplicateProperties = false`, `RespectNullableAnnotations`, `RespectRequiredConstructorParameters`.
- YAML profile: one document. No anchors, aliases, tags, merge keys or null. `true`, `false` and JSON integers are typed, every other plain scalar is a string. JSON input passes through the same parser.
- Limits and patterns are attributes on the contract types. A small validator enforces them, and `JsonSchemaExporter` writes `schemas/*.json` from the same types. CI fails when the files differ.
- JsonSchema.Net is not a run-time dependency. It comes back if an external collector brings its own schema.

## Consequences and risks

One run-time package. Schema and validator cannot drift apart. Aliases are refused instead of bounded, so there is no expansion to limit. `UseSystemResourceKeys` must stay off, because it turns validation messages into resource names.

## Alternatives considered

JsonSchema.Net at run time: four packages in the path of untrusted input (with JsonPointer.Net, Json.More.Net, Humanizer.Core), and its NuGet binaries carry a maintenance-fee EULA for revenue-generating users from US$ 10,000 a year. JSON-only plans: no YAML parser, but no comments for the human reviewer.

## Acceptance criteria

The hostile corpus is rejected with a position. AOT publish without IL warnings. JIT tests and the native binary give the same verdicts. The schema check runs in CI, and an independent validator accepts the examples.

## Evidence and limitations

A prototype did all of this under Native AOT on 2026-12-30, see `docs/architecture/verified-facts.md`. It used the YamlDotNet 18.1.2 sources, not the NuGet package.
