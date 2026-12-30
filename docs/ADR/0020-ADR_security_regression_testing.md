# ADR-0020: Security Regression Testing

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Isolation and authorization claims need executable evidence.

## Decision

Test malformed plans, unknown tools, path traversal, symlinks, injection, unauthorized reads/writes, network isolation, resource limits, malformed model output, snapshot failures and repair authorization. Run destructive tests only in disposable VMs or test filesystems.

## Consequences

Higher test effort with meaningful security assurance.

## Alternatives considered

Documentation-only security claims.

## Acceptance criteria

Every security-sensitive feature has negative regression tests.

## Review notes

Validate this proposed decision against the actual Ubuntu 26.04-based build, LUKS2/Yip integration, host security policy and Btrfs layout before marking it Accepted. Changes require a superseding ADR.
