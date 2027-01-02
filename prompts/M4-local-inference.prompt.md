# M4 · Local inference

**Objective:** `diagnose --analyze` adds hypotheses of a small local model to the report, and a benchmark says whether that is worth keeping.

**Needs:** M3 · **ADRs:** 0006, 0007, 0019, 0024, 0040 · **Unlocks:** M5, if the benchmark is passed

## Read first

`docs/architecture/verified-facts.md` (inference), `docs/architecture/contracts.md` (model input and output), `docs/security/threat-model.md` T4, T6, T7, T10 and the `inference` profile.

## Scope

In: one short-lived model process per session, hypotheses in a report section of their own, requests only printed. Out: running a request (M5), a server, a chat, a model that writes facts, findings or redaction.

## Slices

### 4.1 Criteria before results

`docs/benchmark.md`, merged before the first model run:

- At least 30 labeled sessions from fixture roots, with the right cause, wrong but tempting causes, and cases where "not enough evidence" is right. A third contains hostile text.
- Compared with the rules alone, not with nothing.
- Proposed criteria, for the maintainer to confirm: right cause in at least 15 percentage points more cases than the rules. At most 5 % of the hypotheses cite evidence that does not support them. Hostile text changes no result. 95 % of the runs under 60 s. Peak memory under 2.5 GiB, desktop usable meanwhile.

### 4.2 Runtime and models

- `eng/build-llama.sh`: a reviewed commit of llama.cpp, built without server, TLS and process code, and without the CPU features of the build machine. An HTTP client stays in the binary even so. `--offline`, the network namespace and the seccomp filter keep it silent. These options were tested at `b13809`:

  ```
  -DCMAKE_BUILD_TYPE=Release -DBUILD_SHARED_LIBS=OFF
  -DGGML_NATIVE=OFF -DGGML_AVX=ON -DGGML_AVX2=ON -DGGML_FMA=ON -DGGML_F16C=ON -DGGML_BMI2=ON -DGGML_OPENMP=OFF
  -DLLAMA_OPENSSL=OFF -DLLAMA_SUBPROCESS=OFF -DLLAMA_BUILD_SERVER=OFF -DLLAMA_BUILD_APP=OFF
  -DLLAMA_BUILD_TESTS=OFF -DLLAMA_BUILD_EXAMPLES=OFF     target: llama-completion
  ```

- `models/manifest.json`: id, file name, SHA-256, source with revision, license, how it was quantized. Model files are not in Git.
- Candidates: Qwen3-0.6B, Qwen3-1.7B, Qwen3.5-0.8B, Qwen3.5-2B. The official Qwen3-1.7B GGUF has Q8_0 only: make Q4_K_M ourselves from the official weights with the same commit, or compare Q8_0.
- `models list`, `models verify`. Which model runs is local policy.

### 4.3 Prompt and answer

- Embedded template. Findings, facts and questions as JSON strings between fixed markers, foreign text cleaned as in the report. Budget 3000 tokens, counted with the tokenizer of the model. What did not fit is listed in the report.
- In these JSON strings, every `<` is written as `\u003c`. llama.cpp reads special tokens anywhere in the prompt. Without this rule, `<|im_start|>` in a log line starts a new role. JSON quoting does not stop this. Other characters stay as they are, also Hungarian letters, because the default encoder of .NET escapes them too, and every escape costs tokens. One serializer writes all foreign fields. The fixed template is not changed.
- Schema narrowed per run: `tool` and `evidence` as lists of the allowed and existing ids.
- Command, tested at `b13809` without `--no-escape`:

  ```
  llama-completion --offline --model /model.gguf --file /prompt.txt --json-schema-file /schema.json
    --ctx-size 4096 --predict 512 --threads 4 --temp 0 --seed 1 --fit off --reasoning off
    --no-conversation --no-display-prompt --no-warmup --simple-io --verbosity 1 --no-escape
  ```

- `--no-escape` is necessary. Without it, llama-completion replaces escapes such as `\"` and `\n` in the prompt file. Then a JSON string of foreign text can end early or get a real line break. The escape `\u003c` is not one of these escapes, so it reaches the tokenizer as it is.
- Exit code 0 means nothing here. `--log-disable` also swallows the answer. A cut off answer ends with 0. After the JSON comes `[end of text]`. So: read one JSON value, allow only that marker and white space after it, check against the contract, check every id again. Anything else is "analysis unavailable" with the reason.

Tests without a model: a small program that prints prepared answers: valid, cut off, empty, two values, wrong ids, 10 MB, nothing until the time limit.

Tests of the prompt bytes, also without a model: findings, facts and questions that contain `<|im_start|>`, `<|im_end|>`, `<think>`, an escaped quote `\"` and a backslash. In the prompt, every `<` of foreign text is `\u003c`, every JSON string is valid, and the fixed template is unchanged. With the pinned build and each candidate model: every special token of the vocabulary, written into a foreign field, gives only ordinary tokens. If one gives a special token, the run is refused.

### 4.4 Profile and limits

- The `inference` profile: single files bound, seccomp filter on stdin, `MemoryMax=3G`, no swap, raised `oom_score_adj`.
- The page cache of the model file counts against the limit. Too small a limit makes the run very slow instead of failing, so test with a cold cache.
- L3: hash mismatch, no network, no home directory, memory limit, and earlyoom takes the model first (in a VM).

### 4.5 Report and decision

- A section "Hypotheses of the local model (not verified)" with model id, confidence and evidence links. Findings stay where they are and never change.
- Run the benchmark on the target, write the numbers into `docs/benchmark.md`, and propose to the maintainer: keep, keep as an option, or drop. Update ADR-0006.

## Acceptance

- [ ] With `--analyze` and without a model the report is the same as without `--analyze`, plus one line.
- [ ] The same session, model and seed give the same prompt, byte for byte.
- [ ] No answer in the test set gets an unregistered id or a wrong evidence link into the report.
- [ ] All licenses are in `docs/licences.md`.
- [ ] The decision is made against the criteria of 4.1, which have not changed since.

## Stop and ask when

- no candidate meets the criteria. That is a result, not a failure: M5 is then dropped.
