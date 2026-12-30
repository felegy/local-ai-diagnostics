# ADR-0027: Optional SysMon MCP Integration

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers
- **Related:** LocalAI Diagnostics architecture baseline

## Context

SysMon MCP is an existing Native AOT program. It gives read-only host telemetry through a Unix socket, and a bridge makes the telemetry available in devcontainers.

## Decision

Treat SysMon as an optional, versioned evidence adapter. It is not a mandatory service, and it does not grant any permission implicitly. Expose only one socket and only the operations that are narrowly authorized. Diagnostics must work without it.

## Consequences and risks

The availability of the socket and its authentication must be validated. Do not bind all of `/run/user`.

## Alternatives considered

Embed SysMon, or mount the whole runtime directory.

## Acceptance criteria

Integration tests pass with and without SysMon. Unauthorized access to the socket is denied.

## Evidence and limitations

This ADR is a proposal for the design of LocalAI. SysMon MCP, the private Kubernetes CRD POC and the ai-code sources of `hvg-aidev-os-image` show patterns that can be reused. They do not prove the end-to-end security of LocalAI. Do not copy private code into this repository without permission.
