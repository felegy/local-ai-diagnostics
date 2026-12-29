# ADR-0005: Privilege Separation

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Diagnostic reads and system modifications require different authority.

## Decision

Run orchestrator unprivileged. Gate privileged collectors and repairs through narrowly scoped explicit authorization; never run the LLM as root. Do not require a persistent root daemon for MVP.

## Consequences

Reduced blast radius; some host observations may be unavailable without approval.

## Alternatives considered

sudo for the entire agent.

## Acceptance criteria

MVP collectors run unprivileged and privileged requests cannot be silently escalated.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LIOS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
