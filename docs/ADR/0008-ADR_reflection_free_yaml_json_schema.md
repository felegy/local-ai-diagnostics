# ADR-0008: Reflection-Free YAML, JSON DOM and Schema Validation

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** amended by ADR-0042: no JsonSchema.Net at run time, and YAML aliases are refused instead of limited

## Context

Plans and evidence have dynamic payloads that are unknown at compile time. The private Kubernetes CRD POC proves a bounded processing pattern that works with AOT.

## Decision

- JsonNode, JsonObject and JsonArray are the canonical dynamic DOM.
- System.Text.Json reads typed envelopes with source generation.
- YamlDotNet.Core.Parser and Emitter handle YAML, with explicit rules for scalars.
- JsonSchema.Net validates a supported subset of JSON Schema 2020-12.
- The YAML profile is strict. It limits size, depth, nodes and aliases, and it rejects duplicate keys.
- An unsupported feature gives an explicit diagnostic.

## Consequences and risks

The DOM and the schema validation can allocate memory. The parser bridge requires adversarial tests. The semantics of YAML scalars must be specified and stable. Schema validation is not authorization.

## Alternatives considered

Serializers that use reflection, `Dictionary<string,object>`, and YAML loaders without checks.

## Acceptance criteria

- The AOT publish has no warnings.
- JIT and native builds have the same semantics in tests.
- Fuzz tests and tests with malicious YAML pass.
- An unknown schema keyword fails closed. This applies only if JsonSchema.Net comes back (ADR-0042).
- Where it is required, tests show that a numeric token survives a round trip exactly.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
