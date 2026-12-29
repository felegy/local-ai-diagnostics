# ADR-0021: Untrusted Document Contracts

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Cloud plans, collector output and model output are untrusted data.

## Decision

Version each plan, tool request, evidence and report schema. Parse under size and depth bounds; reject duplicate keys and unknown execution fields. Typed immutable metadata + dynamic JsonNode payloads.

## Consequences and risks

Compatibility requires explicit migrations; rejects ambiguous documents.

## Alternatives considered

Free-form instructions and permissive schema.

## Acceptance criteria

Malformed, oversized and unknown-version documents fail before execution.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
