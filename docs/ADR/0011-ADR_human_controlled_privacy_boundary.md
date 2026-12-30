# ADR-0011: Human Controlled Privacy Boundary

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Logs and configuration may contain personal or security-sensitive data.

## Decision

Classify usernames, hosts, IP and MAC addresses, serial numbers, email addresses, secrets, keys and paths, and help the user to redact them. Keep the raw and the sanitized variant separately. Require an explicit review by a person. Never upload automatically.

## Consequences

The review still takes effort. Automatic redaction is not a guarantee.

## Alternatives considered

Automatic submission to the cloud.

## Acceptance criteria

No diagnostic path starts an upload.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
