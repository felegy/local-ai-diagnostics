# ADR-0030: Evidence Privacy, Integrity and Provenance

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Diagnostics can expose secrets, and model output is not evidence.

## Decision

Store raw evidence locally, with provenance, timestamps, hashes, the capability and its version, the exit status and the redaction state. Export only Markdown that a person reviewed. Label hypotheses separately. Avoid automatic upload to the cloud.

## Consequences and risks

The manual review takes effort. Redaction can remove useful context.

## Alternatives considered

Automatic synchronization with the cloud.

## Acceptance criteria

Secrets in the fixtures do not leak. Every report can be traced to its source evidence.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
