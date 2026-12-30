# Decisions

All ADRs are **Proposed**. An ADR has to be Accepted before the milestone in the second column starts; the maintainer accepts it, an agent never does. Milestones are in the [roadmap](../roadmap.md).

Where two ADRs overlap, the higher number is the more specific one and wins. The third column names the overlap, so that a pair is read and accepted together.

| ADR | Needed by | Read together with |
|---|---|---|
| [0001](0001-ADR_dotnet_native_aot_primary_platform.md) .NET 10 Native AOT | M1 | 0023 |
| [0002](0002-ADR_modular_monolith_compile_time_registration.md) Modular monolith | M1 | amended by 0044: a second executable from M7 on |
| [0003](0003-ADR_capability_based_collectors.md) Capability-based collectors | M1 | 0039 |
| [0004](0004-ADR_bubblewrap_isolation.md) Bubblewrap isolation | M3 | 0025; amended by 0043: no writable binds |
| [0005](0005-ADR_privilege_separation.md) Privilege separation | M1 | 0044 |
| [0006](0006-ADR_llama_cpp_inference_runtime.md) llama.cpp runtime | M4 | the official Qwen3-1.7B GGUF is Q8_0 only, see [verified facts](../architecture/verified-facts.md#inference) |
| [0007](0007-ADR_advisory_local_llm.md) Advisory local model | M4 | 0024 |
| [0008](0008-ADR_reflection_free_yaml_json_schema.md) YAML, JSON DOM, schema | M1 | amended by 0042: no JsonSchema.Net at run time |
| [0009](0009-ADR_filesystem_evidence_store.md) Filesystem evidence store | M1 | 0030, 0040 |
| [0010](0010-ADR_deterministic_markdown_reports.md) Deterministic reports | M1 | 0040 |
| [0011](0011-ADR_human_controlled_privacy_boundary.md) Human-controlled privacy boundary | M2 | 0030, 0041 |
| [0012](0012-ADR_btrfs_snapshot_change_tracking.md) Btrfs snapshots | M6 | 0029, 0044 |
| [0013](0013-ADR_separate_repair_security_domain.md) Separate repair domain | M7 | 0029, 0044 |
| [0014](0014-ADR_hybrid_filesystem_diff.md) Filesystem diff | M6 | |
| [0015](0015-ADR_reproducible_build_export.md) Build export | M8 | 0032 |
| [0016](0016-ADR_on_demand_processes_only.md) On-demand processes only | M1 | 0031 |
| [0017](0017-ADR_bounded_agentic_reasoning.md) Bounded reasoning | M5 | 0040 |
| [0018](0018-ADR_explicit_session_state_machines.md) Session states | M1, M7 | the order of the change states is superseded by 0044 |
| [0019](0019-ADR_offline_first_supply_chain.md) Offline supply chain | M1 | |
| [0020](0020-ADR_security_regression_testing.md) Security regression tests | M1 | 0026 |
| [0021](0021-ADR_document_contracts_and_untrusted_inputs.md) Untrusted documents | M1 | 0041, 0042 |
| [0022](0022-ADR_schema_validation_vs_authorization.md) Validation is not authorization | M1 | 0041 |
| [0023](0023-ADR_native_aot_quality_gates.md) Native AOT gates | M1 | 0001 |
| [0024](0024-ADR_structured_llm_tool_requests.md) Structured model requests | M4 | 0007 |
| [0025](0025-ADR_capability_specific_sandbox_profiles.md) Sandbox profiles | M3 | 0004, 0043 |
| [0026](0026-ADR_sandbox_security_verification.md) Sandbox verification | M3 | 0020 |
| [0027](0027-ADR_host_integration_optional_sysmon.md) Optional SysMon | when a plan needs it | `sysmon-mcp --check` prints one JSON object and needs no socket: start there |
| [0028](0028-ADR_developer_bundle_reuse_boundary.md) Reuse boundary | M1 | amended by 0043: the distribution's Bubblewrap first |
| [0029](0029-ADR_repair_approval_and_snapshot_scope.md) Repair approval | M7 | 0044; a dry run exists only for declarative changes |
| [0030](0030-ADR_evidence_privacy_and_provenance.md) Evidence privacy | M2 | 0011 |
| [0031](0031-ADR_offline_network_and_process_budget.md) Offline and process budgets | M3 | 0016 |
| [0032](0032-ADR_reproducible_os_feedback_loop.md) OS feedback loop | M8 | 0015 |
| [0039](0039-ADR_collector_execution_classes.md) Collector execution classes | M1 | new |
| [0040](0040-ADR_typed_facts_and_findings.md) Typed facts and findings | M1 | new |
| [0041](0041-ADR_plans_request_local_policy_decides.md) Plans request, policy decides | M1, M2 | new |
| [0042](0042-ADR_strict_typed_contracts_generated_schemas.md) Strict contracts, generated schemas | M1 | new |
| [0043](0043-ADR_distribution_bubblewrap_profile_invariants.md) Distribution Bubblewrap | M3 | new |
| [0044](0044-ADR_change_transaction_and_repair_helper.md) Change transaction and helper | M7 | new |

## Errata

Leftovers from an earlier draft. They do not change a decision:

- ADR-0010 says "in Rust", ADR-0019 says "Pin Cargo.lock". ADR-0001 fixed C#: read "in C#" and "pin `global.json` and `packages.lock.json`".
- "LIOS2" in the brief and in the review notes is read as **LUKS2**. The image repository has LUKS2 with Btrfs and no component called LIOS2.

## Changing a decision

While an ADR is Proposed, correct it in place. After it is Accepted, write a new one that names what it supersedes or amends, and update this table in the same change. The `adr` skill has the format.
