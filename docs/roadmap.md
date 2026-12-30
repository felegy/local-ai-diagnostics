# Roadmap

Eleven milestones. Each has a brief in [`prompts/`](../prompts) with objective, tasks, tests, acceptance criteria and security notes. This page has the order and the rules that hold for all of them.

| | Milestone | After it you can | Brief §8 | Needs |
|---|---|---|---|---|
| **M0** | [Baseline](../prompts/M0-baseline.prompt.md) | rely on checked facts and an empty but complete build | 1 | the maintainer's [decisions](architecture/review.md#decisions-for-the-maintainer) 1 and 2 |
| **M1** | [Deterministic core](../prompts/M1-deterministic-core.prompt.md) | run a plan with three collectors and read a local report with findings | 2 | M0 |
| **M2** | [Privacy and the first loop](../prompts/M2-privacy-and-cloud-loop.prompt.md) | give Claude a reviewed report and get a new plan back | 6 | M1 |
| | **MVP = M1 + M2** | | | |
| **M3** | [Sandbox and foreign tools](../prompts/M3-sandbox.prompt.md) | collect journal logs and use external programs safely | 3 | M1, decision 3 |
| **M4** | [Local inference](../prompts/M4-local-inference.prompt.md) | see hypotheses of a local model, and know whether they are worth it | 4 | M3 |
| **M5** | [Adaptive diagnostics](../prompts/M5-adaptive-diagnostics.prompt.md) | let the model ask for a few more collectors | 5 | M4 passed its benchmark |
| **M6** | [Snapshots and diff](../prompts/M6-snapshots-and-diff.prompt.md) | see what changed between two snapshots | 7, 9 | M1 |
| **M7** | [Controlled changes](../prompts/M7-controlled-changes.prompt.md) | apply a reviewed change set with snapshot and record | 8 | M3, M6 |
| **M8** | [Build export](../prompts/M8-build-export.prompt.md) | turn a proven change into a patch for the image repository | 10 | M7 |
| **M9** | [Script repairs](../prompts/M9-script-repairs.prompt.md) | run a reviewed shell script when nothing else fits. Optional | 8 | M7 |
| **M10** | [End to end](../prompts/M10-end-to-end.prompt.md) | trust the whole way from problem to rebuilt image | 11 | M2, M8 |

```mermaid
flowchart LR
  M0 --> M1 --> M2
  M1 --> M3 --> M4
  M4 -->|benchmark passed| M5
  M1 --> M6
  M3 --> M7
  M6 --> M7 --> M8 --> M10
  M7 -.-> M9
  M2 --> M10
```

After M3 there are two independent tracks: the model (M4, M5) and the changes (M6 to M9).

## Changes to the order of the brief

- **Privacy from sixth to second place.** The first report is written to be shown to Claude.
- **Diff before changes.** It is read-only and shows what a change did.
- **Changes split in two.** Declarative first, scripts later and only if still needed.
- **The model has a stop.** M5 starts only when M4 met criteria that were written down before the benchmark.

## Rules for every milestone

1. **One milestone at a time, one slice at a time.** A slice is one pull request that builds, passes the checks and could stay on `main` alone.
2. **Entry:** the ADRs that need it are Accepted ([index](ADR/README.md)), and the milestone before is merged and has been used once for real.
3. **Exit:** all acceptance criteria shown by a command and its output, the threat model row for each new part marked with its test, documentation in the same pull request.
4. **A new decision stops the work.** It becomes an ADR first. A brief that turns out wrong is corrected in the same pull request.
5. **A criterion is not weakened to pass.** If it cannot be met, say so and stop.

## Test levels

| Level | Runs | Where | Command |
|---|---|---|---|
| L1 | unit and property tests | everywhere, CI | `dotnet test` |
| L2 | the published binary against fixture roots, traced | everywhere, CI | `tests/integration.sh` |
| L3 | sandbox, limits, real reads | the target, or a VM made from the image | `tests/host/*.sh`, started by a person |
| L4 | everything that writes to the system | only a VM or a spare machine | `tests/vm/*.sh`, started by a person |

CI cannot prove L3: a hosted runner has another AppArmor setup, and switching the restriction off to get a green run would test the wrong system. The output of an L3 or L4 run goes into the pull request.

The image repository already boots its image in QEMU with a self test on the serial console. M3 and M7 use that harness.
