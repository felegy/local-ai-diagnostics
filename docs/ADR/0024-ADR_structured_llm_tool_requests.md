# ADR-0024: Structured and Bounded Local LLM Requests

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

Qwen3 can suggest hypotheses, but it cannot be an authority.

## Decision

llama.cpp runs offline in a separate bwrap profile. Accept only structured JSON proposals that pass the schema validation and refer to registered read-only capabilities. Enforce a maximum number of iterations and budgets for tokens and time. There are no automatic repairs. The deterministic report labels the hypotheses of the model.

## Consequences and risks

The local model may hallucinate. Inference may be disabled.

## Alternatives considered

Generated shell commands, and autonomous agent frameworks.

## Acceptance criteria

Model output cannot cause a call of an unregistered tool or a write action.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
