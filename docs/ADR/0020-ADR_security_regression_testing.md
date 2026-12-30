# ADR-0020: Security Regression Testing

- **Status:** Accepted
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

Compared on 2026-12-30 with the [host facts](../host-facts.md) and the [verified facts](../architecture/verified-facts.md). The sandbox and the limits work on the target. A hosted CI runner has another AppArmor setup, so the sandbox tests run on the target or in a VM (level L3 in the [roadmap](../roadmap.md#test-levels)). Not checked: the tests themselves, because none exist yet. After acceptance, a change requires a superseding ADR.
