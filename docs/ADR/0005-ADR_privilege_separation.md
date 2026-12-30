# ADR-0005: Privilege Separation

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Diagnostic reads and changes to the system need different authority.

## Decision

Run the orchestrator without privileges. Privileged collectors and repairs need an explicit authorization with a narrow scope. Never run the LLM as root. The MVP does not require a persistent root daemon.

## Consequences

A fault can do less damage. Some observations of the host may be unavailable without approval.

## Alternatives considered

`sudo` for the entire agent.

## Acceptance criteria

The MVP collectors run without privileges, and a request cannot gain privileges silently.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
