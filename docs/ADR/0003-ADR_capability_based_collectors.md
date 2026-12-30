# ADR-0003: Capability Based Collectors

- **Status:** Proposed
- **Date:** 2026-12-29
- **Decision owners:** Project maintainers

## Context

Plans from the cloud and output from the model are untrusted. They cannot authorize arbitrary commands.

## Decision

Use an explicit, versioned registry of collectors. Each collector declares its ID, schema, permissions, native implementation or executable, timeout, output budget, sensitivity and sandbox profile. Reject unknown capabilities and unknown parameters. Pass arguments to external tools as a vector, without shell interpolation.

## Consequences

The attack surface is smaller, but there is less freedom for ad hoc commands. Somebody must implement and review each capability.

## Alternatives considered

Unrestricted Bash, and a generic shell tool for the LLM.

## Acceptance criteria

The program rejects requests for unknown executables and malformed parameters before it runs anything.

## Review notes

Before you mark this ADR as Accepted, validate it against the actual build based on Ubuntu 26.04, the LUKS2/Yip integration, the security policy of the host, and the Btrfs layout. Changes require a superseding ADR.
