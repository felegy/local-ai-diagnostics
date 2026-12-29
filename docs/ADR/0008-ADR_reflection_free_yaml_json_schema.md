# ADR-0008: Reflection-Free YAML, JSON DOM and Schema Validation

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Plans and evidence have dynamic payloads unknown at compile time. The private Kubernetes CRD POC proves a bounded AOT-compatible processing pattern.

## Decision

Use JsonNode/JsonObject/JsonArray as canonical dynamic DOM; System.Text.Json source-generated typed envelopes; YamlDotNet.Core.Parser and Emitter with explicit scalar rules; JsonSchema.Net for validated supported JSON Schema 2020-12 subset. Strict YAML profile, bounded size/depth/node/alias limits, duplicate-key rejection, explicit diagnostics for unsupported features.

## Consequences and risks

DOM and schema validation can allocate; parser bridge requires adversarial tests. YAML scalar semantics must be specified and stable. Schema validation is not authorization.

## Alternatives considered

Reflection serializers, Dictionary<string,object>, unchecked YAML loaders.

## Acceptance criteria

AOT warning-free publish; JIT/native semantic parity tests; fuzz and malicious YAML tests; schema unknown-keyword fail-closed; exact numeric token roundtrip tests where required.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
