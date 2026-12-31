# Decisions

Each file states its own status. An ADR has to be Accepted before the milestone in the second column starts. The maintainer accepts it, and an agent never does. The first slice of M0 prepares this for the rows M0 and M1, except ADR-0035, which the maintainer accepted in slice 0.3. Milestones are in the [roadmap](../roadmap.md).

Where two ADRs overlap, the higher number is the more specific one and wins. The third column names the overlap, so that a pair is read and accepted together.

| ADR | Needed by | Read together with |
|---|---|---|
| [0001](0001-ADR_dotnet_native_aot_primary_platform.md) .NET 10 Native AOT | M0 | 0023, 0036 |
| [0002](0002-ADR_modular_monolith_compile_time_registration.md) Modular monolith | M1 | 0033. Amended by 0044: a second executable from M7 on |
| [0003](0003-ADR_capability_based_collectors.md) Capability-based collectors | M1 | 0034, 0039 |
| [0004](0004-ADR_bubblewrap_isolation.md) Bubblewrap isolation | M3 | 0025. Amended by 0043: no writable binds |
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
| [0019](0019-ADR_offline_first_supply_chain.md) Offline supply chain | M0 | 0036 |
| [0020](0020-ADR_security_regression_testing.md) Security regression tests | M1 | 0026, 0037 |
| [0021](0021-ADR_document_contracts_and_untrusted_inputs.md) Untrusted documents | M1 | 0041, 0042 |
| [0022](0022-ADR_schema_validation_vs_authorization.md) Validation is not authorization | M1 | 0035, 0041 |
| [0023](0023-ADR_native_aot_quality_gates.md) Native AOT gates | M0 | 0001, 0036, 0037 |
| [0024](0024-ADR_structured_llm_tool_requests.md) Structured model requests | M4 | 0007 |
| [0025](0025-ADR_capability_specific_sandbox_profiles.md) Sandbox profiles | M3 | 0004, 0043 |
| [0026](0026-ADR_sandbox_security_verification.md) Sandbox verification | M3 | 0020 |
| [0027](0027-ADR_host_integration_optional_sysmon.md) Optional SysMon | when a plan needs it | `sysmon-mcp --check` prints one JSON object and needs no socket: start there |
| [0028](0028-ADR_developer_bundle_reuse_boundary.md) Reuse boundary | M0 | 0038. Amended by 0043: the distribution's Bubblewrap first |
| [0029](0029-ADR_repair_approval_and_snapshot_scope.md) Repair approval | M7 | 0044. A dry run exists only for declarative changes |
| [0030](0030-ADR_evidence_privacy_and_provenance.md) Evidence privacy | M2 | 0011 |
| [0031](0031-ADR_offline_network_and_process_budget.md) Offline and process budgets | M3 | 0016 |
| [0032](0032-ADR_reproducible_os_feedback_loop.md) OS feedback loop | M8 | 0015 |
| [0033](0033-ADR_single_binary_multiple_roles.md) One binary, several roles | M1 | 0002. It asks for a separate process and security domain for the repair runner, and 0044 goes further and makes it a program of its own |
| [0034](0034-ADR_protocol_semantics_transport_separation.md) Protocol apart from transport | M1 | 0003, 0039: one request and one result for all classes. Its socket tests apply only once an adapter uses a socket |
| [0035](0035-ADR_generated_cli_and_explicit_dispatch.md) Command table and dispatch | M0 | 0022, 0041. It has the result of the evaluation in slice 0.3 of M0. |
| [0036](0036-ADR_aot_artifact_distribution_and_gates.md) AOT artifact and packaging | M0 | 0019, 0023 |
| [0037](0037-ADR_oracle_based_behavioral_compatibility.md) Tests against oracles | M1 | 0020, 0023, 0042 |
| [0038](0038-ADR_nkube_reuse_and_private_code_boundary.md) Nkube reuse boundary | M0 | 0028 |
| [0039](0039-ADR_collector_execution_classes.md) Collector execution classes | M1 | 0003, 0004, 0025, 0031 |
| [0040](0040-ADR_typed_facts_and_findings.md) Typed facts and findings | M1 | 0009, 0010, 0017, 0024 |
| [0041](0041-ADR_plans_request_local_policy_decides.md) Plans request, policy decides | M1, M2 | 0021, 0022, 0030 |
| [0042](0042-ADR_strict_typed_contracts_generated_schemas.md) Strict contracts, generated schemas | M1 | 0008, 0021, 0023 |
| [0043](0043-ADR_distribution_bubblewrap_profile_invariants.md) Distribution Bubblewrap | M3 | 0004, 0025, 0026, 0028 |
| [0044](0044-ADR_change_transaction_and_repair_helper.md) Change transaction and helper | M7 | 0002, 0012, 0013, 0018, 0029, 0033 |
| [0045](0045-ADR_native_file_open_and_type_check.md) Native file open and type check | M1 | 0001, 0023, 0039 |

0033 to 0038 were written after a look at Nkube, a private project of the maintainer. In their "Evidence" lines a number such as ADR-0003 is one of Nkube's, not one of this list.

## Changing a decision

While an ADR is Proposed, correct it in place. After it is Accepted, write a new one that names what it supersedes or amends, and update this table in the same change. The `adr` skill has the format. Take the next number that is free on `main` and in open branches: 0033 to 0038 were once given twice.
