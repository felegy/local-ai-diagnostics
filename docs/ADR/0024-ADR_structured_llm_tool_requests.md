# ADR-0024: Structured and Bounded Local LLM Requests

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Qwen3 can suggest hypotheses but cannot be an authority.

## Decision

llama.cpp runs offline in separate bwrap profile. Accept only schema-validated structured JSON proposals referring to registered read-only capabilities. Enforce max iterations, token/time budgets and no automatic repairs. Deterministic report labels model hypotheses.

## Consequences and risks

Local model may hallucinate; inference may be disabled.

## Alternatives considered

Shell-command generation; autonomous agent frameworks.

## Acceptance criteria

No unregistered tool call or write action can be induced by model output.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
