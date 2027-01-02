# Shared on-demand local agent runtime

**Status:** Revised design proposal. Not an accepted ADR, milestone brief or permission to implement.

**Reviewed base:** `5c419bd76a2eea4885f8a474247ecc2f3e63cb0a` (main, after collaboration PR #8).

**Reviewed proposal:** `d8b8bf3c20ef4a609b6c50db2816134702f58319` (PR #9). This revision responds to the [first validation](https://github.com/felegy/local-ai-diagnostics/pull/9#issuecomment-8294551256) and [independent addendum](https://github.com/felegy/local-ai-diagnostics/pull/9#issuecomment-8302996991).

## 1. Decisions and scope

The maintainer chose the following directions for the revised design. They still need validation and integration under the ADR and milestone rules.

| ID | Maintainer decision |
|---|---|
| D1 | Design for reuse now. M4 delivers diagnostics only. Implement the writing role only after M4, in its own approved scope. |
| D2 | Use one unprivileged Native AOT binary with separate fixed roles. Prove the role boundary before release. |
| D3 | Keep all four M4 model candidates. Do not select a winner before the benchmark. |
| D4 | Claude Code may correct the existing M4 prompt defect (B1) in a separate documentation PR. It must obtain the direct, revision-specific go-ahead in its own session before acting. |

Install one reviewed CPU inference runtime and one copy of each approved model. Reuse execution and isolation, not data, authority, prompts or session state. The target is Ubuntu 26.04, GNOME and Brave, with 16 GB RAM and integrated Intel graphics. The CPU is Intel Core i7-8665U as stated in the [original brief](../../BASE.prompt.md) and by the maintainer; it was not checked on the target. [Host facts](../host-facts.md) record 15.3 GiB usable RAM, zram, earlyoom and working limited user scopes. Those are earlier measurements, not new checks.

Non-goals:

- No server, resident model, daemon, socket listener, queue service, database, plugin loader or generic chat endpoint.
- No arbitrary prompt, shell, tool calls, repair action, new privileged helper, runtime download or GPU offload.
- No model output used as a fact, a policy decision or permission to act.
- No change to M1, M2 or M3 scope. No writing code, writing benchmark or external role in M4.
- The GNOME editor, dictionary, browser bridge and dictation are separate applications.

This PR records design history. Do not merge this proposal as a second source of tasks or limits. After validation and a maintainer decision, the implementation lead prepares separate canonical ADR and brief changes. No source, ADR, roadmap or brief changes are made here.

## 2. Baseline

| Source | Constraint |
|---|---|
| [ADR-0002](../ADR/0002-ADR_modular_monolith_compile_time_registration.md), [ADR-0033](../ADR/0033-ADR_single_binary_multiple_roles.md) (Accepted) | One unprivileged Native AOT orchestrator; fixed roles. Native model in a separate process. |
| [ADR-0016](../ADR/0016-ADR_on_demand_processes_only.md), [ADR-0019](../ADR/0019-ADR_offline_first_supply_chain.md) (Accepted) | On demand, offline, pinned artifacts and licenses. |
| [ADR-0040](../ADR/0040-ADR_typed_facts_and_findings.md), [ADR-0041](../ADR/0041-ADR_plans_request_local_policy_decides.md), [ADR-0042](../ADR/0042-ADR_strict_typed_contracts_generated_schemas.md) (Accepted) | Only facts and findings reach diagnostic inference. Policy decides. Strict source-generated contracts. |
| [ADR-0045](../ADR/0045-ADR_native_file_open_and_type_check.md) (Accepted) | Only Host may use native calls; new imports require an amendment. |
| [ADR-0006](../ADR/0006-ADR_llama_cpp_inference_runtime.md), [ADR-0007](../ADR/0007-ADR_advisory_local_llm.md), [ADR-0024](../ADR/0024-ADR_structured_llm_tool_requests.md) (Proposed) | On-demand model and structured advisory output. Reconcile candidate list and JSON-only answers before M4. |
| [ADR-0031](../ADR/0031-ADR_offline_network_and_process_budget.md), [ADR-0043](../ADR/0043-ADR_distribution_bubblewrap_profile_invariants.md) (Proposed) | Limited user scope and the distribution Bubblewrap profile. Fail closed. |
| [M1](../../prompts/M1-deterministic-core.prompt.md), [M3](../../prompts/M3-sandbox.prompt.md), [M4](../../prompts/M4-local-inference.prompt.md), [M5](../../prompts/M5-adaptive-diagnostics.prompt.md) | M1 excludes children and models. M3 builds Host and Sandbox. M4 tests diagnostic inference. M5 starts only if M4 passes. |

The [overview](overview.md), [contracts](contracts.md), [CLI](cli.md), [verified facts](verified-facts.md#inference) and [threat model](../security/threat-model.md) remain the product record. At the base, the static command table and the .NET 10 Native AOT project exist. Neither the inference module nor the M3 process runner exists yet.

## 3. Shared boundary

Design for the following end state; only the diagnostic path belongs to M4.

```mermaid
flowchart TD
  D["diagnose --analyze"] --> DP["Diagnostic prompt builder"]
  W["External GNOME editor (after M4)"] -->|bounded JSON| WR["task run: writing role"]
  WR --> WP["Writing prompt builder"]
  DP --> R["Common bounded model execution"]
  WP --> R
  R --> H["Host: verified files, scope, process I/O"]
  H --> S["Sandbox: cgroup, bwrap, seccomp"]
  S --> L["One model process"]
  L --> S --> H --> R
  R --> DV["Diagnostic answer check"]
  R --> WV["Writing answer check"]
  DV --> DR["Diagnostic hypotheses only"]
  WV --> UI["Editor: protected spans, diff, consent"]
```

In M4, keep the model-run code separate from diagnostic prompt construction and answer checks. Do not add a generic task registry, public adapter interface, second prompt, role stub or writing schema for a future consumer. Extract only the demonstrated common part when the second consumer is approved.

| Module | Responsibility |
|---|---|
| Cli / Documents | Static dispatch, strict typed contracts. Writing contract and entry point are later work. |
| Policy | Diagnostic model choice and ceilings. Later: fixed task policy, with any approved root-owned policy narrowing only. |
| Inference | Verified model manifest, token budget, bounded invocation; distinct prompt and answer checks. |
| Host / Sandbox | Process startup, fixed arguments, safe files, descriptors, cancellation, limits and admission. |
| Diagnostic modules | Facts, hypotheses, sessions and reports only. No path from the writing handler. |

A compiled call-graph test must show that the later writing handler cannot reach Capabilities, Evidence, Findings, Reports, Privacy or Changes, their dispatchers or the privileged helper. Trace the published binary: it must open no path of the diagnostic session store. No input selects a command, template, path, executable, argument list, tool, model setting or schema.

This is an application boundary, not OS isolation between roles running as the same user. The model subprocess remains the OS sandbox boundary. Same-user malware is out of scope. A second executable reduces reachable code but does not change the user's rights. If the role boundary cannot be proved, stop and reconsider a separate artifact and its added release/trust costs.

## 4. M4 corrections and shared execution prerequisites

These are gaps in the current diagnostic brief, not writing features. Integrate changes only through separately approved documentation and ADR work.

**Prompt framing (B1).** Claude's synthetic tests and the upstream source at llama.cpp tag b13809 show that the default escape processing changes JSON quotes and that foreign text can become model control tokens. Add the fixed flag `--no-escape`. In every foreign JSON string encode literal `<` as `\u003c`; keep ordinary Hungarian letters as Unicode, and correctly escape JSON quotes, backslashes and controls. Use the same reviewed serializer on all foreign fields. Do not apply a replacement to the trusted template. Test the final bytes and token IDs, including every special token in the pinned vocabulary, role delimiters and escape combinations. Refuse the run if untrusted fields can form any control token or if the expected template changes. This prevents a structural role break, not semantic prompt injection. Retain the hostile-text benchmark and the model's lack of authority.

With `--no-conversation`, llama-completion applies no chat template. Build the exact pinned model template, including the empty think block where required. `--reasoning off` alone is not proof. Check the metadata, special tokens, termination and non-thinking output for each candidate. b13809 supports Qwen 3.5 in source; real weights are untested.

**Counting (B3).** Prefer the separate `llama-tokenize` target at the same pinned revision. Review its build, license, manifest, hash, offline behavior and exact token flags. It gets its own minimum sandbox profile and its own bounded invocation, using only the verified executable, required tokenizer/model data, prompt and fixed libraries. No schema bind unless proven necessary. Keep the four-file generation profile; do not broaden it just to run another executable. The tokenizer and generation must never overlap. Validate counts against the actual completion tokenizer, including BOS, special tokens, final serialized template and termination margin. M4's 3000 prompt tokens, 4096 context and 512 output allowance remain. Report what did not fit as M4 specifies. No count-only mode of llama-completion is assumed. A byte-derived upper bound needs proof for the exact tokenizer and template; no silent fallback.

**Answer reader (B4 / Q6.3).** M4 already needs a JSON-only model answer reader. Amend or narrow Accepted ADR-0042 by a new ADR before implementation. Preserve the existing YAML/JSON reader for plans and change sets. For model answers, first check bounded UTF-8 framing: one complete JSON value and only the verified fixed trailer (currently `[end of text]`) and allowed whitespace. Then parse JSON directly using the source-generated contract, reject duplicate/unknown fields and invalid types, and perform semantic checks. The grammar is not a validator. Check every allowed tool and evidence ID again. A zero exit or a partial JSON value is not a valid answer. Diagnostic failure remains "analysis unavailable"; the core report remains usable. The later writing role reuses the strict JSON-only reader with its own limits and codes, without the model trailer on its public protocol.

## 5. Model and resource choices

All four M4 candidates remain in the diagnostic comparison. The quantization below is a target, not a verified artifact or selected default.

| Candidate | Starting point |
|---|---|
| Qwen3-0.6B | Q4_K_M |
| Qwen3-1.7B | Q4_K_M from official weights, or the official Q8_0 as M4 permits |
| Qwen3.5-0.8B | Q4_K_M |
| Qwen3.5-2B | Q4_K_M |

Qwen 3.5 remains of particular interest to the maintainer. Select the diagnostic model only through the M4 benchmark. ADR-0006 is Proposed and names only the Qwen3 pair; bring it into agreement with M4. Writing may later choose an independently qualified candidate from the approved artifacts. No claim of language quality, speed or reproducible conversion has been established here.

Use official weights, pinned source revisions, reviewed conversion and quantization with recorded commands, hashes and licenses. Record the exact llama.cpp revision, build flags and binary hashes, including the tokenizer. Keep model files out of Git. Require reproducibility checks and real-weight runs before acceptance. No image projector or multimodal input.

Use the deployment paths from the [overview](overview.md): root-owned runtime in `/usr/local/lib/local-agent/`, models in `/usr/local/share/local-agent/models/<id>/`. Check ownership and write permissions all the way up the trusted path. Root is trusted. Verify the pinned hashes and that the same immutable bytes are used. Hash on each invocation at first; measure the cost before proposing a different policy.

| Limit | Existing diagnostic baseline | Later writing starting point (unapproved) |
|---|---|---|
| CPU | 4 threads, CPU only | 2–4 threads, CPU only |
| Context / output | 4096 / 512 tokens | 2048 / at most 512 tokens |
| Time | 180 s outer budget (overview); p95 under 60 s (M4 benchmark) | Set after target dry measurements |
| Memory | 3 GiB cgroup hard limit; peak under 2.5 GiB benchmark | Same ceiling, no increase without a decision |
| Swap / tasks | No process swap; 16 tasks | Same |
| Concurrent runs | One per user among supported callers (proposed profile change) | Same gate |

Measure cold and warm file cache, cgroup peak including page cache and desktop usability. Hashing reads the whole model. The exact free-memory refusal threshold is a proposed policy decision, not an existing rule. Establish its value and measurement method on the target before adopting it. Never weaken the approved limits to pass.

## 6. Admission, privacy and lifecycle

Use the M3 runner and profile after their existing gates. M4 must decide the inference-specific changes. The existing systemd user manager is not a new inference service.

1. Check the request or diagnostic input under fixed policy. Verify trusted artifacts and prepare bounded scratch files. Hash checks can overlap between callers.
2. Use the same fixed scope name for each tokenizer or generation invocation: `systemd-run --user --scope --collect --unit=local-agent-inference`, with all existing profile flags and limits. Unit creation is the atomic gate, not a check followed by a start. No lock file or lease. It admits one native inference stage at a time for supported callers of the same user. Between stages another request may win; the first request must then refuse, not queue or bypass. Admission covers neither preflight nor request ordering.
3. On scope-start failure consult the user manager's structured state; never parse human stderr. A confirmed conflict is busy (diagnostics: analysis unavailable). A race or ambiguous state is a generic failure or an isolation-unavailable error if demonstrated. Never kill another caller's unit. Fail closed if isolation or cleanup cannot be proved.
4. Use only private bounded scratch files, 0600 in a 0700 per-run directory under verified volatile user runtime storage. Check XDG_RUNTIME_DIR, ownership, file types and safe creation. The M3 CLI documentation must account for the runtime directory. No prompt text in argv, environment or shell. Only approved read-only single-file binds and fixed libraries; no writable bind, HOME, browser data, session store, clipboard, GPU, D-Bus or network in the model sandbox. The existing read-only root, sized tmpfs, no capabilities, seccomp and other M3 invariants stay. Child stdin carries the seccomp filter, not the public request.
5. Drain both child pipes independently with byte and time limits. On timeout, cancel or excess, terminate the owned invocation and verify exit of its children. Use the existing `--die-with-parent` invariant. Do not kill another job with the same unit name if it was reused. If cleanup is uncertain, fail closed. A live scope continues to refuse competing starts. Test cleanup, unit reuse, ownership checks and the .NET launcher-thread case under the real profile. No retries on earlyoom or unknown kills; report a typed failure without asserting an unproved cause.
6. Validate the full result, then return it or fail. Close descriptors and safely remove only the owned regular scratch files and directories without following links. Unexpected exit may leave volatile files until logout. No text, prompt, output or KV cache in the diagnostic store, logs, telemetry or history. The editor owns any deliberate save.

Claude reports one winner among 8 callers in each of 10 VM rounds, 30 sequential starts, reuse after OOM and launcher-death cleanup with `--die-with-parent`. It used the collector shape, not inference seccomp. This is not target L3. The addendum did not repeat the tests.

The cgroup swap limit applies to the sandbox, not the parent, editor or scratch tmpfs. The operator must verify tmpfs, zram without a backing device, and hibernation disabled on the target. Only promise that temporary text does not reach disk in the verified configuration; no claim of erasure or protection from same-user malware. Logs record fixed codes and bounded operational metadata, not content. Existing diagnostic export rules remain. Cloud development uses synthetic inputs only.

## 7. Later external writing role (proposal)

After M4 and separate approval, a GNOME client can start a fixed executable directly, for example:

```text
/usr/local/bin/local-agent task run --json
```

One request on stdin until EOF, one result on stdout, then exit. Errors use stderr. No shell, sockets or progress text. Another request starts a new process. Administrative model commands and diagnostic inputs remain separate.

```json
{
  "version": 1,
  "task": "text.correct",
  "language": "mixed",
  "text": "A build elindult, but the integraiton test failed."
}
```

Illustrative success (not observed model output; the runtime constructs the envelope):

```json
{
  "version": 1,
  "task": "text.correct",
  "status": "ok",
  "result": {
    "text": "A build elindult, but the integration test failed."
  },
  "model": {
    "id": "qwen35-2b-q4"
  }
}
```

The final contract also carries exact model/runtime hashes, template version and duration without content logging. Names and schema are proposed.

- Accept one strict JSON object in UTF-8, no BOM, duplicate/unknown members or extra values. Initial transport ceiling 16 KiB, depth 4; read at most one byte beyond the limit. Reject invalid version, task, language enum or other contract fields before model access.
- `hu`, `en` and `mixed` are hints for the prompt, not claims of detected language. The first role offers correction only. No translation, style rewrite, tools, generic prompt or `text.complete` in version 1.
- The transport ceiling is not a model input length (B2). Count the exact rendered prompt, output allowance and termination margin against context. Reserve output space for the corrected text, JSON framing, escapes and expansion. With 512 output tokens, start at most 400–450 input-text tokens; lower this if necessary. Prove the bound per tokenizer and corpus. Refuse or ask the editor to split at a visible paragraph boundary. No truncation or cut-off answer.
- Only a short, bounded JSON error of the existing form `{"error":{"code":"…","message":"…"}}` goes to stderr on failure. No partial success on stdout. Propose exit 3 for refused documents and 6 for unavailable isolation where consistent with the CLI. Define the complete mapping in the new role ADR (including model/integrity failure, busy, timeout, cancellation, output limit and invalid model output). Do not alter the existing diagnostic exit semantics.
- Classify stdin before reading (B7). Closed stdin, the substitute directory, terminal, directory, device and socket are refused. Anonymous pipes and FIFOs may deliver a request only with byte and absolute read deadlines, including EOF. Refuse regular files in version 1: the client supplies a pipe, and regular files on network file systems can block. A later change needs its own bounded-read proof. No unbounded read or background thread left blocked. Validate the approach under JIT and AOT. Any new native import goes through an ADR amending 0045.
- For this new role require strict delivery (B8). A write or flush failure, including a broken pipe, must yield nonzero; typed stderr if available. If strict delivery cannot be proven, do not release this role. Prove this with the actual Native AOT runtime and SIGPIPE behavior. The caller accepts success only if exit is 0 AND it received exactly one complete valid matching envelope before the deadline. It rejects partial data even on exit 0. No promise that a successful write proves the consumer read it. The existing CLI note about ignored pipe errors stays; this stricter role-specific rule needs its own decision.
- Client consent is the explicit request for local correction of the selected text. It is not consent to share. The role reads nothing else except its fixed verified runtime inputs. No retry with looser policy, alternate model or cloud.

## 8. Writing client and text protection

The separate GNOME editor owns protected spans. It masks code, URLs, identifiers, commands, numbers and other selected literal spans with opaque unique placeholders and keeps their original text and order. The model sees only the prepared selected block. The editor validates the exact placeholder sequence and count against its local map, refuses additions/removals/changes or collisions, then restores the bytes. The runtime cannot validate an implicit map it never receives. The runtime checks the output contract and limits; the editor checks protection, revision and diff before showing any actionable result. Neither proves preservation of meaning. The user accepts individual changes and can undo them.

Use a large adjustable editor, adjustable typography and spacing, local HU/EN dictionaries and lexical predictions at typing speed. Qwen correction runs only on explicit action in the first version. Preserve the original and discard results if the editor revision changed. Busy or failed inference must not block editing. No auto-replacement or auto-send to an AI chat. The user copies or inserts accepted text and sends it separately.

A later Brave side panel can use a separate short-lived native messaging bridge with a fixed origin allowlist and validated message framing, or manual clipboard transfer. Test the actual Brave installation and its confinement (native packaging, Flatpak or other) before promising access to the CLI and user scope. The model never reads the page, DOM, browser account or clipboard. Dictation is a separate offline writing-app feature; evaluate its own resource budget and avoid concurrent heavy jobs. No speech model in this contract. Neural completion needs its own task, consent and latency/quality decision later; no model per keystroke.

## 9. Sequence and gates

Keep the existing roadmap and briefs as the single task record. This table is a dependency plan, not an extra milestone.

| Stage | Work |
|---|---|
| M1 now; M2 and M3 | No scope change. Existing Host and Sandbox implementation and gates stay. |
| M4 before code | In separate approved documentation work, correct B1 and settle the M4 tokenizer, scope and JSON-only answer decisions. Accept required ADRs; freeze existing diagnostic benchmark in 4.1 before model runs. |
| M4 4.2–4.4 | Pin the runtime and all four candidates, implement diagnostic prompt, bounded model execution and answer check separately; fake models first, then real weights and L3 as the existing brief requires. No generic task framework or writing tests. |
| M4 4.5 | Integrate hypotheses only. Run the existing benchmark. Maintainer decides keep/option/drop. M5 remains gated. |
| After M4 | If justified, separately propose the fixed writing role, JSON-only request, delivery, boundary and client contract. Accept needed ADRs and writing benchmark protocol first, then implement and test in separately approved slices. Extract shared execution from M4 at this point. |
| Later separate application | GNOME integration, then assess Brave, dictation and optional completion independently. |

If M4 fails, M5 is dropped. The maintainer decides anew where an independent writing runtime belongs. A failed writing benchmark blocks its release, not diagnostics.

## 10. Tests and evidence to integrate in the canonical briefs

Tests of foreign input precede code. Use synthetic data. The commands below are existing test entry points; the additional cases and writing thresholds need separate approval.

| Gate | Expected evidence |
|---|---|
| M4 L1 / L2 | `dotnet test -c Release`, Native AOT publish and `bash tests/integration.sh out/local-agent` under the existing checks. Fake model: bad UTF-8/JSON, wrong IDs, cuts, two values, excess, hanging/forking child and concurrent pipe flood. Prompt bytes and token IDs cover escapes, real special tokens, non-thinking template and budget. Strict JSON reader does not alter plan/change-set behavior. |
| M4 L3 | Operator checks real inference and tokenizer profiles: pinned hashes, allowed binds, denied HOME/network/GPU/D-Bus/writes, seccomp, memory/swap/time/task caps, cancellation and parent death. Simultaneous callers, failed/ambiguous starts, reuse and OOM; no orphan or overlapping native runs. Validate launcher-thread lifetime on .NET and usable desktop. |
| M4 benchmark | Existing 4.1 and 4.5: at least 30 labeled sessions against the rules alone; +15 percentage points correct cause, at most 5% unsupported citations, hostile text no result change, p95 under 60 s, peak memory under 2.5 GiB, usable desktop. Maintainer confirms criteria before model runs; no change here. |
| Later role L1 / L2 | Unknown task/version/member, duplicates, malformed encoding, byte/depth/token limits, missing EOF, closed/terminal/directory/pipe/FIFO/regular/device/socket stdin, broken or closed output and partial envelope on exit 0. Validate write/flush and cancel deadlines in JIT and AOT. No generic prompt/path/tool fields. Compiled reachability and trace of session store. |
| Later role / client L3 | Same scope and isolation gates across both callers. Explicit local-only text, no content logs, stale editor revisions, accepted diff and protected-span restoration; check target swap and cleanup. |
| Later writing quality | At least 200 synthetic blocks, balanced HU, EN and mixed, with correct/noisy text, inflection, technical identifiers, protected spans, Markdown and hostile text. Compare dictionary-only and no-change baselines. Freeze sample construction, labeling, seed, temperature and blinded scoring before quality runs. Report false edits, misses, preserved correct text and meaning, wrong language, protected-span violations, reviewer time and confidence intervals per language. Require zero accepted changed protected spans in the test corpus, not a universal guarantee. Agree quality thresholds before running the benchmark. |
| Later writing latency | Approved synthetic dry measurements on target before fixing time and quality benchmark limits; define short correction in tokens. Freeze targets before scored runs. Record p50/p95 including hash, admission, tokenization, loading, first token, generation, cleanup, cold/warm file cache, peak cgroup memory, thermal/desktop behavior. If interactive correction fails, decide explicitly whether manual batch correction is useful. |

Use the [run-checks skill](../../.claude/skills/run-checks/SKILL.md) and [security-audit skill](../../.claude/skills/security-audit/SKILL.md). Hosted CI is not L3. No new measured values or gate waivers here.

## 11. Integration decisions and revalidation

Threat model T4/T6/T7/T10/T11/T17 apply to M4. T1/T2/T3 and T8/T9 also apply to the later role. Add explicit threats for role confusion, writing content entering the diagnostic store, concurrent callers, stale editor revisions and control-token injection when the corresponding design is integrated.

- M4: correct Proposed ADR-0006 in place, retain all four candidates, reconcile the mistaken superseding-only review note in Proposed ADR-0006/0007 when changed. Settle the fixed scope/profile, pinned tokenizer and strict JSON-only model answer in Proposed ADRs, including a new ADR to amend or narrow Accepted ADR-0042. Keep diagnostic semantics and consent unchanged.
- After M4: the fixed role, separate policy and input boundary, strict stdin/stdout delivery, error codes, client-owned protected spans and task limits need a new Proposed ADR or ADRs. Refine Proposed ADR-0007/0024 if still Proposed, otherwise amend with a new ADR and backlink. Scope ADR-0040's facts/findings rule to diagnostics without weakening it. Review against ADR-0002/0033/0034/0041/0042/0045.
- Use the [ADR skill](../../.claude/skills/adr/SKILL.md). Check main and open branches for numbers at integration time. Update index, architecture, CLI, threat model, verified facts and the applicable brief together as needed. Only the maintainer accepts. No new milestone number or schema migration is approved here.

| ID | Revised answer and remaining validation |
|---|---|
| Q1 | Same binary (D2). Validate compiled reachability and no session-store trace before external role release. |
| Q2 | Existing M3 runner first. Verify stdin type/deadline and any required native-import amendment only for the later role. Child seccomp stdin is separate. |
| Q3 | b13809 starting point, not proven real Qwen. Pin tokenizer and verify exact template, conversion, flags and real weights. |
| Q4 | Fixed named user scope; one active native stage; no lock. Validate actual inference profile, cleanup, ownership and ambiguous failures. |
| Q5 | Root-owned path and hashes; volatile scratch; limited promise pending operator swap/hibernation checks and latency measurement. |
| Q6 | JSON-only M4 answer reader first; external request/error contract and strict delivery later. Editor checks its own placeholders; language hint only. |
| Q7 | D1: plan reuse now, M4 diagnostic-only, external role after M4. D4 separate B1 documentation PR; no implementation authority here. |
| Q8 | D3: all four candidates. Later writing corpus at least 200; baseline and blind metrics; latency targets after dry measurements. |
| Q9 | One-shot stdio is sufficient in principle. GNOME/Brave packaging, bridge and dictation checks belong to the separate app. |

Request revalidation of this new head against current main, B1–B8, N1–N7 and the decisions D1–D4. Confirm changes at the design level or report remaining blockers. Distinguish M4 prerequisites from later role gates. Give exact sources and checked versus unverified evidence. Do not implement from this PR.

## Evidence and limits

The architect inspected repository sources and the two Claude validation reports. The tests used random weights, the real Qwen 3.5 vocabulary and a VM. Neither report establishes real model quality, latency, memory, full inference isolation or target behavior. The architect did not run a local build, model, VM or host check. No real user text or live evidence is included.
