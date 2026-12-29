# ADR-0011: Human Controlled Privacy Boundary

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Logs and configuration may contain personal or security-sensitive data.

## Decision

Classify and assist redaction of usernames, hosts, IP/MAC, serials, email, secrets, keys and paths. Preserve raw and sanitized variants separately, require explicit human review, and never upload automatically.

## Consequences

Review effort remains; automatic redaction is not a guarantee.

## Alternatives considered

Automatic cloud submission.

## Acceptance criteria

No diagnostic path initiates outbound uploads.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LIOS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
