# ADR-0020: Security Regression Testing

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Claims about isolation and authorization need evidence that can be executed.

## Decision

Test these cases:

- Malformed plans, unknown tools and malformed model output
- Path traversal, symlinks and injection
- Unauthorized reads and writes
- Network isolation and resource limits
- Snapshot failures and the authorization of repairs

Run destructive tests only in disposable VMs or on test file systems.

## Consequences

The tests take more effort, but they give meaningful security assurance.

## Alternatives considered

Security claims that exist only in documentation.

## Acceptance criteria

Every security-sensitive feature has negative regression tests.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
