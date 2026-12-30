# ADR-0006: llama.cpp Inference Runtime

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

The laptop has 16 GB RAM and only a CPU for inference. A persistent model service is not acceptable on it.

## Decision

Start llama.cpp on demand. The candidates are Qwen3-0.6B and Qwen3-1.7B as GGUF. The initial values are Q4_K_M, 4 threads, 4096 context and 512 output tokens. Benchmark peak RSS, latency, throughput, the validity of structured output, and diagnostic quality. Verify the hashes and licenses of the models.

## Consequences

Nothing large stays in memory when the program is idle. Each start of the model takes time, and its reasoning has limited accuracy.

## Alternatives considered

An Ollama service that is always on, and a Python/PyTorch stack.

## Acceptance criteria

The model runs offline and exits cleanly. The measured resource budgets are documented.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
