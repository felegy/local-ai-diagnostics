# ADR-0022: Separate Schema Validation from Authorization

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

A plan with a valid structure can still request an unsafe operation.

## Decision

The schema checks only the shape. A policy that is trusted locally checks the capability ID, the parameter allow-list, the path scope, the privilege, the mount profile, the timeout, the output budget and the authorization by a person. Policy fields that an LLM supplies cannot grant rights.

## Consequences and risks

The policy and the registry require independent versions.

## Alternatives considered

Treat a valid schema as permission.

## Acceptance criteria

Tests prove that a valid but unauthorized request is denied.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
