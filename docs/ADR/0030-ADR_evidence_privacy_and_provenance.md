# ADR-0030: Evidence Privacy, Integrity and Provenance

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Diagnostics can expose secrets and model output is not evidence.

## Decision

Store raw evidence locally with provenance, timestamps, hashes, capability/version, exit status and redaction state. Export only human-reviewed Markdown; label hypotheses separately and avoid automatic cloud upload.

## Consequences and risks

Manual review adds friction; redaction can omit useful context.

## Alternatives considered

Automatic cloud synchronization.

## Acceptance criteria

Secret fixtures do not leak; report traces to source evidence.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
