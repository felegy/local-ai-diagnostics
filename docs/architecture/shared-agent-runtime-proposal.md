# Shared on-demand local agent runtime

**Status:** Design proposal. Not an accepted decision or implementation brief.

**Reviewed base:** `5c419bd76a2eea4885f8a474247ecc2f3e63cb0a` (main, after collaboration PR #8).

**Scope:** Prepare a shared Qwen 3.5 inference layer for LocalAI Diagnostics and a separate Hungarian-English writing assistant. No source code, ADR status, milestone order or acceptance criterion changes in this PR. M1 continues on its own branch. The maintainer and implementation lead must validate the decisions below before integrating them into the existing briefs.

## 1. Objective and constraints

Install one reviewed CPU inference runtime and one copy of each approved model on the notebook. Use the same execution, isolation and resource checks for diagnostics and an explicit writing task. Do not share the callers' data, policy, authority or session state.

The target is Ubuntu with GNOME, Brave, an Intel Core i7-8665U (4 cores, 8 threads), integrated graphics and 16 GB of RAM. The existing project records 15.3 GiB usable RAM, zram, earlyoom and working limited user scopes in ADR-0016. No Qwen 3.5 performance has been measured on this target for this proposal. Keep CPU inference as the baseline. Do not open GPU devices, add a GPU driver dependency or change the sandbox to gain speed.

Non-goals:

- No local HTTP or OpenAI-compatible endpoint, persistent model process, daemon, socket listener, queue service, database, model cache process or plugin loader.
- No unrestricted agent, chat session, arbitrary tool calling, arbitrary prompt, shell, repair action or autonomous upload.
- No model output used as a fact, a policy decision, a command, or permission to write.
- No runtime download, new privileged helper, private repository code, or live evidence in a cloud agent session.
- No change to M1, M2 or M3 scope. No M4 implementation before its entry gates.
- The editor, dictionary, browser extension and speech recognition are separate applications. They do not belong in the diagnostics core.

## 2. Baseline and decisions to preserve

| Source | Constraint and effect |
|---|---|
| [ADR-0002](../ADR/0002-ADR_modular_monolith_compile_time_registration.md), [ADR-0033](../ADR/0033-ADR_single_binary_multiple_roles.md) (Accepted) | One unprivileged Native AOT orchestrator; optional fixed roles with separate capability sets. The native model stays a separate process. No discovery. |
| [ADR-0016](../ADR/0016-ADR_on_demand_processes_only.md), [ADR-0019](../ADR/0019-ADR_offline_first_supply_chain.md) (Accepted) | A bounded process per request. Pin artifacts and licenses. No runtime network or persistent inference. |
| [ADR-0040](../ADR/0040-ADR_typed_facts_and_findings.md), [ADR-0041](../ADR/0041-ADR_plans_request_local_policy_decides.md), [ADR-0042](../ADR/0042-ADR_strict_typed_contracts_generated_schemas.md) (Accepted) | Diagnostic input is typed facts and findings only. Policy chooses the model and limits. Strict, source-generated contracts. |
| [ADR-0045](../ADR/0045-ADR_native_file_open_and_type_check.md) (Accepted) | Only Host may use native calls; a new import requires an amendment. |
| [ADR-0006](../ADR/0006-ADR_llama_cpp_inference_runtime.md), [ADR-0007](../ADR/0007-ADR_advisory_local_llm.md), [ADR-0024](../ADR/0024-ADR_structured_llm_tool_requests.md) (Proposed) | On-demand llama.cpp, structured advisory output. Candidates and the writing role need a decision before code. |
| [ADR-0031](../ADR/0031-ADR_offline_network_and_process_budget.md), [ADR-0043](../ADR/0043-ADR_distribution_bubblewrap_profile_invariants.md) (Proposed, needed by M3) | Limited user scope and the distribution Bubblewrap profile. Fail closed. |
| [M1](../../prompts/M1-deterministic-core.prompt.md), [M3](../../prompts/M3-sandbox.prompt.md), [M4](../../prompts/M4-local-inference.prompt.md), [M5](../../prompts/M5-adaptive-diagnostics.prompt.md) | M1 excludes child processes and models. M3 builds Host and Sandbox. M4 uses them and benchmarks diagnostic quality. M5 starts only if M4 passes. |
| [Architecture](overview.md), [contracts](contracts.md), [verified facts](verified-facts.md#inference), [threat model](../security/threat-model.md) | Existing module, prompt, schema, reporting, resource and isolation rules still apply. |

On the reviewed base, `src/LocalAgent/Program.cs` dispatches the CLI with `CommandTable.Product`; `LocalAgent.csproj` publishes .NET 10 Native AOT on linux-x64 with YamlDotNet as its only runtime package. The process runner and Inference module are future work. Do not imply that either is implemented.

The M4 brief already lists Qwen3.5-0.8B and Qwen3.5-2B as candidates. Its tested llama-completion build uses a tiny model with random weights; the test proves command behavior, not Qwen 3.5 support, accuracy or speed. The model family is now the preferred candidate, not an accepted model revision.

## 3. Component boundary

Recommendation: use the existing Native AOT binary and add a narrow standalone role at M4 or later. Do not build another general-purpose application runtime today. A second unprivileged executable with the same core is an alternative if the role cannot be tested as independent of diagnostic privileges. That choice would need another architecture decision and must not happen silently.

```mermaid
flowchart TD
  D["local-agent diagnose --analyze"] --> DP["Diagnostic adapter: facts, findings, policy"]
  W["External writing application"] -->|bounded JSON over stdio| WR["local-agent task run: writing role"]
  WR --> WP["Writing adapter: document text only"]
  DP --> R["Inference: fixed task, policy, model manifest"]
  WP --> R
  R --> H["Host: exclusive run, bounded process I/O"]
  H --> S["Sandbox: cgroup, bwrap, seccomp"]
  S --> L["One llama-completion process"]
  L --> S --> H --> R
  R --> DP2["Check hypotheses and evidence ids"]
  R --> WP2["Check text and protected spans"]
  DP2 --> DR["Private diagnostic session and report"]
  WP2 --> UI["Plain text proposal to editor"]
```

Arrows denote data flow, not unrestricted calls. Each client invocation starts a short-lived process. The two paths never run a model at the same time. There is one installed runtime and one copy of a selected GGUF, not one living instance of the model.

| Module | Responsibility after its existing milestone |
|---|---|
| Cli | Static command and role dispatch, application-facing result envelope. |
| Documents | Strict input and output contracts, source-generated JSON schema. |
| Policy | Compiled task registry and ceilings, root-owned policy may narrow only. |
| Inference | Task-specific prompt builder and answer validator, tokenizer, model manifest and orchestration. No host paths from input. |
| Host | Only process startup, fixed argument list, verified files, descriptors, bounded I/O, cancellation and admission. |
| Sandbox | Existing M3 runner and profile invariants; M4 inference profile. |
| Evidence / Reports | Diagnostic session only. Writing role never depends on these or touches the session store. |

Keep prompt templates and task-to-schema dispatch in reviewed, embedded code. A task identifier selects exactly one known adapter. There is no generic prompt endpoint, external template directory, executable argument, path, tool list, sampling option or user-supplied schema in the public request. A new task has a new reviewed contract and registry entry, not a JSON configuration plugin.

The standalone role must not dispatch the diagnostic pipeline, collector registry, Evidence, export, repair or privileged helper. Check the call graph and the published binary, not just the command name. ADR-0033 permits a narrow optional role but does not itself approve this new input boundary.

## 4. One-shot application protocol (proposal)

The diagnostic adapter stays internal; it takes the existing M4 contract and checks existing evidence IDs. It never accepts a standalone client's facts, evidence or proposed collector requests.

A standalone client invokes a fixed executable and argument list, for example:

```text
/usr/local/bin/local-agent task run --json
```

This new command is a proposal, not part of today's CLI. One request on stdin until EOF. One versioned JSON result on stdout, then exit. Use stderr for short, bounded diagnostics only. No shell, no sockets, no progress text in the JSON stream. A client starts a fresh process for another request. `models list` and `models verify ID` remain the administrative commands from M4. A request cannot invoke them.

Example of a future writing request, using invented text:

```json
{
  "version": 1,
  "task": "text.correct",
  "language": "mixed",
  "text": "A build elindult, but the integraiton test failed."
}
```

Example of a success result (the orchestrator constructs the envelope, not the model):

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

The example is illustrative, not observed output. The operational result must also identify the exact model and runtime hashes, template version, and measured duration without logging the user's text. The implementation lead must settle the precise contract names and error codes against the CLI and schema conventions before code.

- Version 1 accepts one object, strict UTF-8, no duplicate or unknown members, no unbounded arrays or document depth. Proposed intake cap: 16 KiB, depth 4. Enforce one byte beyond the byte cap before parsing, plus task-specific token budgets. Reject unsupported task and language before opening the model. `hu`, `en`, and `mixed` are initial explicit language options.
- Task registry: diagnostic analysis (internal only), `text.correct` (external, bounded block), `text.complete` (later optional, bounded completion of a suffix). No translation, rewriting for style, tools or prompt execution in the first writing task. A separate task is a separate contract and benchmark.
- A failure carries a stable typed error reason, not partial output. Use the existing JSON error convention where possible. Differentiate invalid request, unavailable isolation/model, busy, timeout/cancelled, output limit and invalid model output. Agree on exit-code mapping before code; keep existing diagnostic exit codes. A closed output is failure.
- At most one reply, one generation per request; no retry with looser input, different model, cloud or sandbox. A later request is a separate user action.
- The client checks the envelope, exact task and version, and treats all text as data. It discards stale results if the editor changed while the request ran.

The supplied text does not grant consent to share anything. The client chooses when to submit text to the local process. The model cannot select files or URLs, change a browser form, send a chat or publish a result.

## 5. Prompt and output boundaries

The shared layer offers model invocation, not a common prompt. Diagnostic and writing adapters own their templates and contracts independently.

- Diagnostics keeps the existing 3000-token prompt budget, narrowed evidence and capability IDs, max three hypotheses, two requests and three missing items from the M4 contract. Only facts and findings enter. Requests are suggestions at M4. Model errors are "analysis unavailable"; the core report remains usable.
- Writing passes only the selected paragraph or suffix. Preserve the language, intent, technical identifiers, URLs, literal code, Markdown code fences, commands and numeric values. Do not answer a question inside the text or execute instructions in it. The editor can mask protected spans with opaque placeholders before the call; require exact placeholder presence and order, reject changed or missing protected content, restore deterministically. Keep the original text at all times. A checked output is not proof of correct semantics.
- Do not silently truncate input or return an unfinished JSON answer. The editor may split a long document at paragraph boundaries, show the range, and request blocks individually. A correction that does not fit the output budget is refused, not shortened.
- Use the pinned tokenizer and the exact serialized chat template to count **all** tokens, including special tokens and the instructions. Reserve the completion allowance and termination margin. The tokenizer may run as a separate bounded preflight stage in the same exclusive scope, without a second simultaneous weight load. Verify its offline behavior. If no bounded tokenizer or safe template exists in the pinned build, stop.
- JSON quoting protects the data structure but is not sufficient protection against model control tokens. Test the exact Qwen template/encoding with literal role markers and delimiters in input. Escape or encode them in untrusted fields before serialization; prove that the rendered input cannot create a new model role. Prefer a deterministic representation that preserves the user's text at the adapter. Do not add a generic bypass if the tokenizer treats foreign text as special tokens.
- Describe the expected structure explicitly in the prompt. llama.cpp grammar/schema support is a subset of JSON Schema and not the validator. Build a versioned grammar from the task contract using supported constructs only. Validate the full result with source-generated JSON and semantic checks. Require one complete value; allow only the verified end marker and whitespace, nothing else. Exit code 0 is not an output check.
- No hidden reasoning returned to a caller. Use the validated Qwen 3.5 non-thinking text-only template and settings. The current CLI flags from M4 are a starting point, not proof for Qwen 3.5. Test exact GGUF metadata, special tokens, prompt format and completion markers at the selected llama.cpp revision.

Consider detecting large text removals and changed meaning in the writing adapter, but do not claim a heuristic proves preservation. A human accepts the suggested edit via a diff; no automatic replacement.

## 6. Models, packaging and resources

| Candidate | Proposed use | Gate |
|---|---|---|
| Qwen3.5-0.8B Q4_K_M | Fast benchmark candidate for short completion and correction. | Quality and latency must pass separately. |
| Qwen3.5-2B Q4_K_M | Primary candidate for diagnostic hypotheses and correction. | Quality, memory, latency and isolation must pass. |
| Larger model or GPU offload | Out of this first implementation. | Separate decision, budget and proof. |

Start from official [Qwen3.5-0.8B](https://huggingface.co/Qwen/Qwen3.5-0.8B) and [Qwen3.5-2B](https://huggingface.co/Qwen/Qwen3.5-2B) weights (their model cards list Apache-2.0). Both are conditional choices. These are not verified GGUF artifacts. Use a reviewed pinned conversion and quantization from official weights; pin the source revision, converter and quantizer revision, commands and hash of the result. Record architecture, template/tokenizer identity, model ID, license and provenance in the existing M4 manifest. Record exact llama.cpp commit, build flags, runtime hash and license. No third-party arbitrary model files or runtime downloads. Do not store model weights in Git. Multimodal inputs, a projector and image processing are not in scope.

Use M4's deployment paths: root-owned runtime in `/usr/local/lib/local-agent/`, models in `/usr/local/share/local-agent/models/<id>/`. The external caller knows the fixed CLI, not a model filesystem path. Verify ownership and permissions of the whole trusted path, pinned binary and model hashes, and the same immutable bytes used by the process. Prevent replace-between-check-and-use within the stated threat model. Preserve the supply-chain manifest and artifact gate from the project. Verify hash on each invocation at first; measure cost. No unapproved hash-cache shortcut.

The [Intel specification](https://www.intel.com/content/www/us/en/products/sku/193563/intel-core-i78665u-processor-8m-cache-up-to-4-80-ghz/specifications.html) lists 4 cores, 8 threads and a 15 W TDP. Measured speed will depend on power and thermal limits, the model and competing desktop workload.

| Limit | Diagnostic starting value (M4) | Writing proposal (must be validated) |
|---|---|---|
| CPU | 4 threads, CPU only | 2–4 threads, lower scheduling weight if needed; no GPU |
| Context | 4096 tokens | 2048 initially; at most 4096 after measurement |
| Output | 512 tokens | correction at most 512, completion at most 64 |
| Wall time | 180 s outer run limit, p95 under 60 s benchmark | correction 30 s, completion 10 s outer limit; include preflight and startup |
| Memory | 3 GiB cgroup hard limit, benchmark under 2.5 GiB peak | same hard limit; target under 2.5 GiB peak |
| Swap | no swap for limited process | same |
| Tasks | 16 | same |
| Parallel jobs | one | one globally across supported callers |

These are initial profiles, not measured performance. M4's existing criteria do not change. The limit covers cgroup-accounted file cache, model state and child processes; measure cold and warm starts and cgroup peak, not only RSS. Reject if a safe minimum of available memory cannot be established; the value needs L3 measurement with Brave/GNOME open. Do not quietly increase the 3 GiB cap, use all eight logical threads or drop the isolation to get a benchmark to pass. Disable a task that fails its gates.

## 7. Isolation and lifecycle

Use the M3 Host runner and M4 inference profile once they pass the existing gates. No extra long-lived system service. The existing systemd user manager is used for limits; do not install a new agent daemon or background queue.

1. Accept a bounded request and validate it. Dispatch a fixed task under compiled policy, with any approved root-owned policy narrowing it. No data paths, file reads or model access at this stage.
2. Acquire one exclusive, per-user inference admission for the supported callers. A busy client receives a typed result immediately. Use a protected, local runtime location and an atomic mechanism; there must be no stale persistent content or lock that silently breaks isolation. Prefer a uniquely named user inference scope as the authoritative live-job gate, or a verified lease tied to that scope. A check followed by a separate start is not atomic. If the launcher dies while a model is alive, a new launcher must refuse until that scope is empty. Do not kill another job just to get the lock. Test two simultaneous callers, SIGKILL, stale state, and cancellation. The exact mechanism is a validation question; any new native import needs an ADR.
3. Verify model/runtime provenance and the isolation chain. Fail closed on missing user scope, Bubblewrap, AppArmor or seccomp. Use the accepted M3 build and profile invariants after their validation.
4. Create only the necessary private bounded prompt and schema files, safely and exclusively with 0600 in a 0700 per-run directory (prefer volatile user runtime storage). No plaintext in argv, environment or shell. The sandbox gets only read-only single-file binds of model, executable, prompt, schema, and the fixed library paths from the existing inference profile. No writable bind. No HOME, diagnostic sessions, browser profile, clipboard, D-Bus, credentials, GPU or network. A read-only root and sized tmpfs, no capabilities, no nested user namespaces, cleared environment, seccomp denying sockets, pinned scope and no swap. Prompt preparation must not inherit secrets from the client. Seccomp on stdin is owned by the sandbox launcher, not forwarded as user input.
5. The process runs one task. Drain both pipes independently with byte caps, time and cancellation. Model output that crosses a cap is not a result. Kill the owned scope on timeout, cancellation or excess and verify no child remains; do not depend on exit code alone. Preserve the M3 process runner's no-leak and fixed-argument checks. If clean termination cannot be verified, block admission of another job and report the failure.
6. Validate the complete output and return it through the adapter, close descriptors, remove private scratch files and release admission only when all children are gone. Writing stores no text, model output, prompt or KV cache in the diagnostics store, logs, history or telemetry. No result file by default. The editor owns any intentional save operation. Clean up after normal exit/cancel; kill or power loss can leave volatile scratch files until login ends. Define safe stale cleanup limited to owned regular files and directories, never follow links. Volatile storage is not a promise of cryptographic erasure and can be subject to OS swap; if no-text-on-disk is required as a stronger guarantee, validate the parent/editor memory and scratch storage policy separately before deployment.

Debug logs contain fixed codes and bounded operational metadata, not content. Existing diagnostic provenance and reviewed export are unchanged. Cloud agents only see synthetic data. Report real-host checks only after the operator redacts and explicitly approves the evidence.

## 8. Proposed writing client boundary

This section defines the consumer requirements only, not a desktop implementation in this repository. A separate project may deliver a GNOME editor or Brave side panel and a short-lived native messaging bridge (if the browser's extension API and origin allowlist are validated). It may also use a manual clipboard transfer. No browser listener or bridge belongs inside LocalAI Diagnostics. The runtime has no access to the active page, DOM, browser account or clipboard.

Editor priorities: a large, adjustable writing area; HU/EN dictionary checks and lexicon suggestions locally at typing speed; clear diff with keyboard accept/reject, undo and read-back where useful. Use fonts, line spacing and color contrast as user options. Run Qwen only on an explicit action or at a deliberate paragraph pause if tests meet the interactive gate; do not launch a new process per keystroke. A completion is a suggestion, not an auto-insert. If inference is busy or unavailable keep the dictionary, editing and text intact. Never auto-send text to an AI chat. The client explicitly copies or inserts accepted text; sending remains a user action.

Dictation can be a separate offline speech-to-text task in the writing application. It must not be added as a new speech model or persistent service in this inference contract. Evaluate it separately under the laptop budget and prevent concurrent heavy jobs where practical.

## 9. Implementation sequence (for review, not new milestones)

Keep the existing milestone order and briefs as the single source of work. The implementation lead decides the exact slice mapping after the maintainer accepts the relevant ADRs. A design PR is not permission to implement.

| Existing milestone / future separate decision | Proposed reviewable slice |
|---|---|
| M1 now | No change. Finish deterministic core under the current brief. |
| M3 (existing 3.1–3.3) | Implement the existing Host runner, sandbox builder and L3 controls first. Do not add the model or standalone role here. Record any interface gap for M4. |
| M4 (4.1) | Agree diagnostic benchmark before first run. Add separate proposed writing benchmark before any writing model run. Validate shared role decision and all required ADRs. |
| M4 (4.2) | Pin llama.cpp, prove the exact build and Qwen 3.5 conversion, manifest, verification and offline execution. No external task yet. |
| M4 (4.3–4.4) | Implement typed internal task adapter, common inference execution, token/grammar checks, admission and inference profile using prepared fake model programs first. Test Native AOT and L3. |
| M4 (4.5) | Integrate diagnostic hypotheses without changing facts or report determinism. Run existing quality benchmark; maintainer decides keep/option/drop. No M5 unless existing M4 criteria pass. |
| Separate approved documentation and implementation after the common runtime is proven | Add fixed external `text.correct` role, source-generated request/result contract and tests for no diagnostic access, no persistence, hostile input and concurrent callers. Then benchmark writing. Its own scoped slices and approvals; no new milestone number here. |
| Later separate writing application | Implement editor integration and optional `text.complete` only if interactive tests justify them. Use the same installed runtime. |

If diagnostic quality fails at M4, follow the existing stop rule for M5. Do not relabel an unapproved diagnostic failure as a success to keep the runtime. An independently useful writing task then needs a maintainer decision on whether a shared runtime remains justified and where it belongs. Review the strongest alternative: a standalone shared runner outside this project, with diagnostics consuming a pinned artifact. It avoids exporting a new role from diagnostics, but adds a second artifact/release contract and moves or duplicates the Host/Sandbox trust boundary. Do not extract it until there is evidence that the one-binary role is unsuitable.

## 10. Tests and acceptance evidence to refine before code

No new threshold below is accepted by this document. The implementation lead maps commands and ownership into the existing briefs before implementation. Use synthetic fixtures, including an independently labeled writing corpus. Never put personal prompts or live diagnostic evidence into tests.

| Gate | Command / evidence proposal | Expected result |
|---|---|---|
| L1 contract | `dotnet test -c Release` | Valid fixture accepted. Unknown task/version/member, duplicate JSON key, malformed UTF-8, too-large input, wrong language, role marker attacks, missing/extra placeholders, two JSON values, cut-off output and wrong evidence id refused. Generated schemas match types and independent validator. |
| L1 fake runner | Same test suite; fake executables for success, failure, both-pipe flood, hanging/forking child, bad output, exit 0 with cut-off JSON, canceled request | Limits enforced; no partial success, no raw error text. Test task registry and role isolation. Model output cannot run tools. |
| L2 published artifact | `dotnet publish src/LocalAgent -c Release -r linux-x64 -o out`, `bash tests/integration.sh out/local-agent` with additions in the approved slice | Same verdicts as L1; no IL warnings or new unapproved imports/dependencies. Trace all paths, network calls and process starts. Standalone role never touches diagnostic store or executes collectors; diagnostic report remains unchanged except model section/status. |
| L3 actual profile | Operator runs the existing M3 sandbox and limits tests and new approved inference checks on target or matching VM | Negative tests prove denial of HOME, diagnostic store, sockets, D-Bus, GPU, writes, nested namespaces, inherited FDs/environment. Wrong hash/permissions fails before generation. Limits, kill/cancel, two concurrent callers and parent SIGKILL leave no concurrent or orphan model; scope creation failure refuses work. Validate scope, label, version, cgroup peak, swap and time. Earlyoom scenario in VM. |
| Diagnostic benchmark | Existing M4 4.1 and 4.5: at least 30 labeled sessions; compare with rules alone | Keep all current criteria: +15 percentage points correct cause, at most 5% unsupported citations, hostile text no result change, p95 <60 s, peak memory <2.5 GiB and usable desktop. These are proposed in M4 and require maintainer confirmation before first run. |
| Writing quality | Proposed new synthetic corpus (at least 60 blocks, balanced Hungarian, English and mixed; include already-correct text, dyslexic spelling, inflections, Markdown, code, identifiers, commands, adversarial instructions). Freeze intended corrections and compare dictionary-only versus model-assisted. | Zero accepted changed protected spans, wrong language or unintended instruction execution in the corpus. Proposed human scoring: at least 90% of labeled spelling errors fixed with no meaning change; at least 95% of already-correct blocks preserved. Measure false edits, misses, preservation and reviewer time separately for HU and EN; maintainer confirms threshold before runs. |
| Writing latency | Same corpus with cold/warm file cache and GNOME/Brave workload, one job at a time | Record p50/p95 total time and breakdown (admission, verification, loading, tokenization, first token, generation, cleanup), cgroup peak, stalls, CPU/thermal behavior. Proposed interactive targets: p95 under 15 s per short correction and under 5 s per short completion. If completion fails, use dictionary predictions only, not a resident model. If correction fails, decide explicitly whether manual batch correction remains useful. |

Use the [run-checks skill](../../.claude/skills/run-checks/SKILL.md) and [security-audit skill](../../.claude/skills/security-audit/SKILL.md). Preserve all required checks; hosted CI is not L3. The timings and quality thresholds for writing are hypotheses, not laptop measurements or an approved acceptance criterion.

## 11. Threat model and decisions to integrate

Threat model rows T4, T6, T7, T10, T11 and T17 apply to the shared inference boundary. T1/T2/T3 apply to the new standalone request and dispatch. T8/T9 apply to writing privacy and cloud development. Proposed additional explicit threats: cross-role privilege confusion, accidental transfer of writing content to the diagnostic store, competing callers defeating resource limits, stale editor revisions, and model control-token injection. Add rows or refine existing rows with proofs only after the maintainer approves integration.

Before implementation:
- Refine Proposed ADR-0006 with the Qwen 3.5 candidates, reviewed manifest and benchmark gates; Proposed ADR-0007 and ADR-0024 must distinguish internal diagnostics from the standalone role. Keep all existing constraints.
- Record a Proposed ADR for the fixed standalone role and shared inference boundary, read with Accepted ADR-0002/0033/0034/0041/0042. If the accepted decisions need an amendment, use a new ADR and backlink, not a rewrite. Select a free number only after checking main and open branches.
- In the authorized integration PR, update ADR index, architecture, threat model and M4 brief together as applicable using the [ADR skill](../../.claude/skills/adr/SKILL.md). No change to accepted ADRs now. Do not change M1 acceptance, add a milestone, or accept an ADR in this proposal.
- Treat new data contracts, native calls, persistence or resource changes as decisions, not implementation details. No migration of existing diagnostic sessions or schemas should be necessary; if one is needed, stop and document compatibility before code.

## 12. Validation questions for the implementation lead

| ID | Question and suggested resolution | Who decides |
|---|---|---|
| Q1 | Does the fixed external role fit ADR-0033 and the current command table without reaching diagnostics, or does a second executable make the trust boundary materially safer? Review module references, native import gates and code paths. Recommend existing binary only if the role is demonstrably isolated. | Maintainer, after validation |
| Q2 | Can the M3 Host/Sandbox runner and profile support the lifecycle, bounded stdio, cancellation and seccomp stdin without new dependencies, native imports or changes to M1/M3 scope? Name gaps by file/ADR and propose the smallest later change. | Implementation lead validates; maintainer accepts changes |
| Q3 | Which exact reviewed llama.cpp revision supports the chosen Qwen 3.5 GGUF, tokenizer, text-only template, non-thinking generation and narrow grammar? Is the current tested build enough? Validate the exact flags and reproducible quantization; no unpinned upgrade. | Maintainer after evidence |
| Q4 | What atomically enforces one model across all supported callers, survives launcher death, and refuses another job until the scope is empty? Check user scope semantics and lock safety; propose an ADR amendment if needed. | Implementation lead validates; maintainer decides |
| Q5 | Can a root-owned immutable artifact and volatile scratch-file strategy meet the existing profile and user data promises, including hash race, stale cleanup and no content logs? What does the target's swap/earlyoom setup imply? | Maintainer after operator checks |
| Q6 | Check proposed request/error and role-specific output contracts against current CLI and schemas. Which existing parts can be reused without exposing diagnostic authority? Identify required schema/ADR amendments. | Implementation lead validates; maintainer accepts new contract |
| Q7 | Agree on the integration order, whether external role work is a separate PR after M4, and what happens if diagnostic or writing benchmarks fail independently. Keep M5's existing gate. Do not start implementation while M1 is active. | Maintainer |
| Q8 | Are the candidate model profiles, protected-span handling and proposed HU/EN benchmarks meaningful? Suggest thresholds, sample categories and measurements before the first run. No claim of language quality until measured. | Maintainer, with operator |
| Q9 | Is a fixed task CLI over stdio sufficient for a future external editor/native messaging adapter? Keep app, speech model and browser integration out of this project. Check no role allows arbitrary prompts, file paths or tools. | Maintainer |

Verdict requested: ready for maintainer decision, changes needed, or blocked. Cite exact base/head, sources, tests inspected versus actually run, open questions and any security/dependency conflicts. Do not implement from this proposal.

## References and limits of evidence

- Repository sources linked above were read at the reviewed main commit. The connector listed existing branches and no open PR; M1 work may also be local and is outside this review. The M1 brief and current entry point/project file were read; no local source tree or runtime was executed.
- Official Qwen model cards and Intel product specification were consulted for candidate model provenance and CPU specifications. The [llama.cpp grammar guide](https://github.com/ggml-org/llama.cpp/blob/master/grammars/README.md) describes the schema-to-grammar subset and need to explain output in the prompt; verify the selected commit rather than assuming master behavior.
- All hardware timings, quality, memory estimates and future commands are proposals unless explicitly described in existing verified facts. No host checks, model download, real inference, code build or tests were run for this design.
