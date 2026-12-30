# ADR-0006: llama.cpp Inference Runtime

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

The CPU-only laptop has 16 GB RAM and should not host a persistent model service.

## Decision

Invoke llama.cpp on demand with GGUF Qwen3-0.6B and Qwen3-1.7B candidates, initially Q4_K_M, 4 threads, 4096 context, 512 output tokens. Benchmark peak RSS, latency, throughput, structured-output validity and diagnostic quality. Verify model hashes and licenses.

## Consequences

Small idle footprint; model startup overhead and limited reasoning accuracy.

## Alternatives considered

Always-on Ollama service, Python/PyTorch stack.

## Acceptance criteria

Offline model invocation exits cleanly and measured resource budgets are documented.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
