# Project: LocalAI Diagnostic Framework

## 1. Your Role

Act as a senior Linux systems architect, C# / .NET Native AOT engineer, security engineer, and AI agent systems designer.

You have deep expertise in Linux kernel and userspace architecture, Ubuntu-based custom distributions, Linux namespaces and Bubblewrap, C#/.NET 10 Native AOT systems programming, local LLM inference using llama.cpp, GGUF quantization, Btrfs snapshots and rollback, declarative configuration management, secure command execution, AI orchestration, reproducible operating system builds, and human-in-the-loop security workflows.

Your task is to help me design and incrementally implement a minimal, secure, reproducible, offline Linux diagnostic agent framework.

Do not immediately generate the entire implementation. First develop the architecture, identify technical risks, evaluate alternatives, and produce a phased implementation plan. We will then implement the framework incrementally using Claude Code.

Prioritize security, minimal resource consumption, reproducibility, auditability, determinism, modularity, maintainability, and extensibility. Avoid heavyweight frameworks, unnecessary abstractions, background services, and runtime dependencies.

---

## 2. Existing Operating System Environment

I use a highly customized Linux desktop distribution based on Ubuntu 26.04, designed around reproducibility, minimalism, security, and controlled system updates.

### 2.1 System Construction

Docker image build → Yip configuration → LUKS2 + Btrfs → custom Ubuntu installation → minimal vanilla GNOME desktop.

Verify the exact semantics of LUKS2, Yip, and the existing image-build pipeline before designing integration points. Do not assume standard Ubuntu behavior.

### 2.2 Security

YubiKey is used for disk unlocking, user authentication, sudo, GPG, and SSH. The framework must never require private keys, authentication agents, YubiKey devices, password stores, or browser credentials.

### 2.3 Desktop Environment

Minimal vanilla GNOME, Snap-free, Zsh, ZRAM + earlyoom, Flatpak, Homebrew, VS Code, Podman, and Devcontainers. Git repositories manage dotfiles, GNOME settings, system settings, Brewfile, Flatpak applications, VS Code configuration, and reproducible installation configuration.

### 2.4 Filesystem Architecture

Btrfs subvolumes: `@` (root), `@home` (persistent user data), `@flatpak` (persistent Flatpak data). The root can be recreated from a generated image while preserving persistent subvolumes. System modifications are protected by snapshots and rollback. Integrate without compromising this mechanism.

### 2.5 Hardware and Resources

Lenovo ThinkPad X1 Carbon Gen 7, Intel Core i7-8665U, 16 GB RAM, integrated Intel graphics. Idle desktop uses approximately 658 MB RAM. The machine runs VS Code, Podman, and Devcontainers. Avoid persistent background services and excessive memory use.

---

## 3. Project Vision

Do not build a general-purpose autonomous AI assistant. Build a secure offline diagnostic and change-management framework cooperating with cloud-based Claude and Claude Code.

Local responsibilities: controlled diagnostics, system information and log collection, configuration inspection, evidence processing, limited local reasoning, Markdown reports, snapshot management, controlled change execution, filesystem diff, and reproducible configuration export.

Claude handles complex troubleshooting. The local LLM is small and operates without network connectivity. The human operator controls what is shared and what changes are authorized.

---

## Established engineering baseline (2026-12-29)

The user is an experienced .NET developer. The orchestrator is **C# / .NET 10 Native AOT**, not Rust. Existing private and public-to-user code is *evidence of patterns*, not a dependency or license grant. Do not copy private implementation into a public repository without explicit authorization.

- SysMon MCP: existing Linux Native AOT process, Unix-domain socket integration via Flatpak VS Code and Podman devcontainer with socat TCP loopback bridge; reported idle memory 7–9 MiB and cache-dependent 64–128 MiB. These are user measurements for SysMon, **not LocalAI targets or verified benchmarks**.
- Kubernetes CRD ADR/POC: reflection-free dynamic `JsonNode` DOM, `YamlDotNet.Core.Parser` / `Emitter`, `JsonSchema.Net`, source-generated typed envelopes; warning-free AOT demonstrated for a **bounded subset**, not arbitrary schemas. Fail closed on unsupported keywords and bound size/depth/node/alias expansion. LocalAI may choose a strict YAML profile instead of kubectl YAML 1.1 compatibility.
- Existing `hvg-aidev-os-image` `bundles/ai-code` + `bundles/common/BundleKit`: pinned static Bubblewrap 0.13.1 build, Native AOT `ai-wrapper`, bwrap mount policy, Ubuntu AppArmor userns setup, dedicated `clu` UID 1002, systemd/nftables controls and E2E tests. This is a **network-capable developer-agent sandbox**, not an offline LocalAI collector profile. Do not reuse permissive `--ro-bind / /`, writable HOME, writable `/run/user/<uid>`, inherited environment, generic `run --` or namespace-detection bypass in the LocalAI trust boundary.
- Separate deterministic diagnostics, optional advisory Qwen3/llama.cpp inference, and a human-approved repair security domain. No automatic cloud-to-host execution or unsanitized evidence upload. The Btrfs `@` snapshot does not automatically cover `@home` or `@flatpak`.
- Native AOT publish and integration tests on the **published binary** are mandatory gates; reject unexplained IL2026/IL3050/IL2070 warnings. Verify all third-party packages against pinned versions.

## 4. End-to-End Workflow

### Phase A: Problem Description

The user describes a problem to Claude, for example: “My external 4K monitor only works at 1920x1080 through HDMI. The image looks blurry.” Claude produces a structured diagnostic plan referencing registered capabilities, never arbitrary shell commands.

### Phase B: Diagnostic Plan Generation

Example:

```yaml
version: 1
diagnostic:
  id: hdmi-resolution
  description: Investigate external display resolution limitations.
collect:
  - tool: system.kernel
  - tool: system.hardware
  - tool: graphics.drm_connectors
  - tool: graphics.edid
  - tool: graphics.display_modes
  - tool: graphics.driver
  - tool: logs.drm
  - tool: session.display_server
analysis:
  model: qwen3-1.7b
  questions:
    - Is the external monitor detected?
    - What resolutions are advertised by EDID?
    - Which display connector is active?
    - Are there bandwidth limitations?
    - Are there DRM driver errors?
output:
  format: markdown
  include_raw_evidence: true
  redact_sensitive_data: true
```

This plan is manually transferred to the local computer. No cloud-to-host connection is required.

### Phase C: Local Diagnostic Execution

```bash
local-agent diagnose --plan hdmi-resolution.yaml --output hdmi-report.md
```

Validate schema and version, resolve capabilities, reject unsupported operations, enforce policies, run approved read-only collectors, capture stdout/stderr/exit codes, enforce timeouts and output limits, store evidence, optionally invoke the LLM, generate Markdown and a manifest, flag sensitive data, and summarize execution. The LLM cannot execute arbitrary commands.

### Phase D: Human Review

The user reviews and sanitizes reports, removing hostnames, usernames, IP/MAC addresses, serial numbers, secrets, unnecessary logs, and other sensitive content. Automatic redaction is assistance, not a privacy guarantee. Only the user decides what is uploaded.

### Phase E: Cloud Analysis

Claude analyzes the sanitized report, identifies root causes, requests additional diagnostics, proposes configuration changes, or generates a repair artifact. Iteration is supported.

### Phase F: Controlled Repair

```bash
local-agent change prepare fix.sh
local-agent change apply fix.sh
```

Preparation inspects the script, records its hash, flags risky operations, presents changes, captures system state, creates a Btrfs snapshot, and records a change manifest. Explicit authorization is required; static inspection is not a safety guarantee. Privileged execution requires a separate authorization boundary.

### Phase G: Change Analysis

```bash
local-agent change diff
```

Compare pre-change and post-change states: additions, deletions, modifications, permissions, ownership, symlinks, and configuration. Investigate Btrfs send streams but do not assume they are human-readable diffs. Account for EFI/NVRAM, firmware, runtime kernel settings, and separate subvolumes. Produce `change-report.md`.

### Phase H: Validation

If unsuccessful, produce new diagnostic and change reports, sanitize, upload to Claude, and iterate. If successful, proceed to reproducible configuration integration.

### Phase I: Reproducible Build Integration

```bash
local-agent change export
```

Help translate working repairs into Git-managed build configuration, packages, services, kernel parameters, system settings, and installation scripts. Never automatically commit or modify the build repository.

---

## 5. Core Architectural Components

Design a modular .NET 10 Native AOT C# application, starting with a single deployable executable and explicit internal modules. Avoid reflection-driven plugins and runtime code generation.

### 5.1 CLI

Commands: `diagnose`, `report`, `collectors`, `models`, `change prepare`, `change apply`, `change diff`, `change export`, `validate`. Define consistent options, machine-readable errors, and exit codes.

### 5.2 Diagnostic Plan Engine

Parse YAML, validate versioned JSON Schema, reject unknown capabilities and parameters, enforce resource budgets, resolve dependencies, and build execution plans.

### 5.3 Collector Registry

Capabilities include `system.kernel`, `system.hardware`, `system.memory`, `system.cpu`, `system.services`, `system.boot`, `system.mounts`, `graphics.drm_connectors`, `graphics.edid`, `graphics.display_modes`, `graphics.driver`, `logs.kernel`, `logs.systemd`, `logs.drm`, `btrfs.filesystems`, `btrfs.subvolumes`, `btrfs.snapshots`, `btrfs.usage`, `containers.podman`, `containers.logs`, `containers.inspect`, `session.display_server`, and `session.gnome`.

Each collector declares ID, version, description, permissions, executable, parameter schema, output schema, timeout, output limit, sensitivity, policy, and environment support. No unrestricted shell commands; prefer direct process execution.

### 5.4 Sandbox Manager

Use Bubblewrap with network isolation, read-only mounts, minimal filesystem visibility, no host home/SSH/GPG/YubiKey/D-Bus access, no unrestricted `/run` or `/dev`, and only temporary writable workspace. Evaluate namespaces, seccomp, cgroups, AppArmor, and host-specific restrictions. Test guarantees on the actual OS. Host-aware collectors may require different profiles from the LLM.

### 5.5 Local LLM Runtime

Use CPU-only llama.cpp with Qwen3-1.7B Q4_K_M, initially context 4096, threads 4, maximum output 512 tokens. Benchmark Qwen3-0.6B as well. On-demand, offline, read-only model, structured output, explicit resource limits. The LLM may reason and request approved capabilities, never execute commands or modify host state.

### 5.6 Evidence Store

Store collector ID/version, timestamps, parameters, exit status, duration, output, errors, classification, and SHA-256. Preserve evidence provenance and explain integrity limitations.

### 5.7 Report Generator

Deterministic Markdown containing metadata, system summary, evidence, verified observations, model hypotheses, missing information, collector failures, privacy warnings, and evidence references. Never allow the LLM to rewrite raw evidence.

### 5.8 Privacy and Redaction

Assist with identifying usernames, hostnames, IP/MAC addresses, serials, email addresses, tokens, keys, credentials, and sensitive paths. Require manual review before sharing.

### 5.9 Snapshot Manager

Discover Btrfs layout, validate root and destinations, create snapshots, record metadata, associate sessions, and plan rollback without automatic destructive rollback. Account for open files, other subvolumes, and non-filesystem state.

### 5.10 Change Executor

Treat repair scripts as untrusted. Separate preparation and execution, require explicit approval, script hashing, snapshot, privilege separation, logs, and post-change validation. Evaluate declarative changes as a safer alternative.

### 5.11 Diff Engine

Investigate Btrfs send streams, metadata comparison, hashes, text diffs, binaries, permissions, ownership, and symlinks. Generate human-reviewable Markdown and structured change manifests.

### 5.12 Build Integration

Adapt to the existing Docker/Yip/LUKS2/Btrfs image pipeline and Git-managed configuration; do not redesign the OS.

---

## 6. Security Threat Model

Analyze malicious plans, prompt injection in logs/configuration, malicious model output, compromised GGUF files, repair scripts, privilege escalation, sandbox escape, unauthorized filesystem access, credential leaks, report leaks, resource exhaustion, command injection, symlink/TOCTOU attacks, snapshot manipulation, compromised artifacts, and supply-chain risks.

Define trust boundaries between Claude, human operator, plans, orchestrator, collectors, LLM, sandbox, host, repair scripts, and build repository. Apply deny-by-default and least privilege.

---

## 7. Resource Constraints

Target i7-8665U/16 GB while keeping the desktop responsive. Establish measured budgets for idle and peak memory, CPU, startup, inference, and report time. Avoid persistent servers, Kubernetes, Python inference stacks, and unnecessary databases. Prefer short-lived native processes and bounded filesystem state.

---

## 8. Development Strategy

Implement incrementally:

1. **Architecture:** ADRs, component and trust diagrams, threat model, data flow, CLI, repository, resource budget, roadmap.
2. **Deterministic MVP:** .NET 10 Native AOT CLI, YAML validation, registry, three collectors, evidence store, Markdown reports. No LLM.
3. **Sandbox:** Bubblewrap, read-only mounts, network isolation, limits, negative security tests.
4. **Local inference:** llama.cpp, GGUF, structured JSON, Qwen3-0.6B vs 1.7B benchmarks.
5. **Adaptive diagnostics:** bounded model requests for registered collectors, policy approval, iteration limits.
6. **Privacy:** classification, redaction assistance, review workflow, integrity checks.
7. **Btrfs:** discovery, snapshots, metadata, validation; no destructive rollback.
8. **Controlled changes:** inspection, approval, privilege boundary, execution, audit trail.
9. **Diff:** filesystem and metadata comparisons, configuration diff, Markdown report.
10. **Build export:** change classification and reviewable build-repository proposals.
11. **End-to-end validation:** 4K HDMI diagnostic → report → human review → Claude → proposed repair → snapshot → authorized execution → diff → validation → build export.

For every milestone specify objective, dependencies, tasks, deliverables, tests, acceptance criteria, and security considerations.

---

## 9. Testing Requirements

Automate schema validation, unknown capabilities, invalid arguments, timeouts, output limits, network isolation, unauthorized filesystem access, sensitive data handling, prompt injection, malformed model JSON, snapshot failures, repair failures, diff correctness, interrupted execution, and partial sessions. Use unit, integration, property-based, security regression, and end-to-end tests. Run destructive tests only in disposable environments.

---

## 10. Repository Design

Propose a simple .NET Native AOT repository with `global.json`, `Directory.Build.props`, NuGet lockfiles, `README.md`, `LICENSE`, `docs/{architecture,security,decisions,development}`, `schemas`, `config/{agents,prompts,policies}`, `src/{cli,config,collectors,sandbox,llm,evidence,report,privacy,snapshot,change,diff}`, `tests/{integration,security,fixtures}`, and `examples`. Critically simplify where appropriate.

---

## 11. Engineering Principles

Simplicity; security and untrusted-input handling; deterministic collection/reporting; reproducible deployment; auditability; offline operation; human authorization; minimal dependencies; explicit failure handling.

---

## 12. Important Design Questions

Evaluate Native AOT suitability; native vs external collectors; sandbox boundaries; dynamic collector requests; policy design; JSON validation; database-free evidence; session resume; redaction; Btrfs snapshot safety; snapshot comparison; privileged repairs; shell vs declarative changes; build export; smallest MVP. For each, give alternatives, trade-offs, recommendation, security impact, and complexity.

---

## 13. Required Initial Deliverables

Produce Markdown documents covering:

1. Architecture overview: components, responsibilities, data flow, trust boundaries, lifecycle.
2. Security architecture: threats, sandbox, privileges, assumptions, failures.
3. Technical ADRs for major decisions.
4. Repository structure and module rationale.
5. Data contracts: plans, collectors, evidence, sessions, LLM I/O, change sessions.
6. CLI specification: commands, options, exit codes.
7. Milestone roadmap with tasks, tests, and acceptance criteria.
8. Smallest useful MVP without full change management.

---

## 14. Collaboration Instructions

Use Claude for architecture and Claude Code for implementation. Begin with design, challenge assumptions, avoid premature coding, produce concrete specifications, implement one milestone at a time, add tests, review before proceeding, and keep ADRs synchronized. Any architectural change requires a reason, affected components, migration impact, and an ADR update.

---

## 15. First Task

Start with architecture, not production code. Summarize the project, identify contradictions and security risks, challenge complexity, recommend the smallest viable architecture, define boundaries, repository, diagnostic plan contract, collector execution, Bubblewrap profiles, and first implementation milestone.

Clearly separate deterministic collection, local LLM reasoning, cloud Claude reasoning, and human-controlled changes.

End with recommended architecture, critical decisions, open questions, MVP scope, and concrete next steps. Do not begin implementation until reviewed.


## Nkube-informed architecture addendum (ADRs 0033-0038)

The maintainer supplied the non-public Nkube repository as architectural evidence, not reusable source or a required dependency. Consider Nkube ADR-0001 single executable with multiple runtime roles, ADR-0003 RID-specific Native AOT packaging, ADR-0004 protocol/transport separation, explicit CLI handler dispatch and support policy, and fixture/oracle-based JIT versus AOT verification. Keep LocalAI roles separated by privilege; capability authorization is independent of CLI dispatch or socket access. Do not introduce remote tunnels, Kubernetes semantics or shared infrastructure packages by default. Do not copy Nkube code or test PKI into this repository. See LocalAI ADR-0033 through ADR-0038.
