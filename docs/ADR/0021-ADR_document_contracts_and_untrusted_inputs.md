# ADR-0021: Untrusted Document Contracts

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Cloud plans, collector output and model output are untrusted data.

## Decision

Give each schema a version: plan, tool request, evidence and report. Parse within limits for size and depth. Reject duplicate keys and unknown execution fields. Metadata is typed and immutable, and payloads are dynamic JsonNode values.

## Consequences and risks

Compatibility requires explicit migrations. The parser rejects ambiguous documents.

## Alternatives considered

Free-form instructions, and a permissive schema.

## Acceptance criteria

A document that is malformed, too large or of an unknown version fails before execution.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
