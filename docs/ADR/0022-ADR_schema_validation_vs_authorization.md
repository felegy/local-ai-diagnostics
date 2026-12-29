# ADR-0022: Separate Schema Validation from Authorization

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

A structurally valid plan can request an unsafe operation.

## Decision

Schema checks shape only. A locally trusted policy checks capability ID, parameter allow-list, path scope, privilege, mount profile, timeout, output budget and human authorization. LLM-supplied policy fields cannot grant rights.

## Consequences and risks

Policy and registry require independent versioning.

## Alternatives considered

Treat schema validity as permission.

## Acceptance criteria

Tests prove valid-but-unauthorized requests are denied.

## Evidence and limitations

These are proposed LocalAI design decisions. Existing SysMon MCP, private Kubernetes CRD POC, and `hvg-aidev-os-image` ai-code sources establish reusable patterns, **not** proof of LocalAI end-to-end security. Private code must not be copied into this repository without permission.
