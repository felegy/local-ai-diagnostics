# M0 · Baseline

**Objective:** Checked facts about the target, accepted decisions, and an empty program that passes every gate the real one will have to pass.

**Needs:** decisions 1 and 2 of [the review](../docs/architecture/review.md#decisions-for-the-maintainer) · **ADRs:** the M0 and M1 rows of [the index](../docs/ADR/README.md) · **Unlocks:** M1

## Read first

`docs/architecture/review.md`, `docs/architecture/overview.md`, `docs/architecture/verified-facts.md`. For the build conventions the repository [sysmon-mcp](https://github.com/felegy/sysmon-mcp) (MIT, same author): `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `nuget.config`, `src/SysMon/SysMon.csproj`, `src/SysMon/PackageDownloads.targets`, `.github/workflows/ci.yml`, `tests/integration.sh`, `tests/glibc.sh`.

## Scope

In: decisions, host facts, build, CI, `--version` and `--help`. Out: any feature. No plan parser, no placeholder commands.

## Slices

### 0.1 Decisions

- The maintainer accepts or changes the ADRs that M0 and M1 need, except ADR-0035. That one waited for its evaluation in slice 0.3, and the maintainer accepted it on 2026-12-30. An agent prepares the edit and never sets `Accepted` itself.
- Add `LICENSE` as decided.

### 0.2 Host facts

- The maintainer runs `eng/host-facts.sh` on the target, reads the output, and commits it as `docs/host-facts.md`.
- Compare it with `verified-facts.md`. For each difference: what it changes in the design, and which ADR it touches. Move confirmed lines out of "Not verified".
- State on 2026-12-30: done. Both outputs are compared. ADR-0043, which M3 needs, got one more invariant. No other decision changes.

### 0.3 Build

- Take over the conventions of sysmon-mcp: exact SDK with `rollForward: disable`, central package versions, lock files, nuget.org only, warnings as errors, pinned hashes for the packages that the SDK downloads for itself. A publish for `linux-x64` must not change the lock files (ADR-0036). `PackageDownloads.targets` shows one way.
- `src/LocalAgent/LocalAgent.csproj`: assembly `local-agent`, Native AOT, invariant globalization, size optimization, stripped symbols, the 4 MB gen0 budget. Different from sysmon-mcp: only `linux-x64`, and `UseSystemResourceKeys` stays off.
- `tests/LocalAgent.Tests` with xUnit v3 on Microsoft.Testing.Platform.
- YamlDotNet as the only run-time package, pinned, license noted in `docs/licences.md`.
- One static command table with explicit handlers, `local-agent --version` (with the commit) and `--help` made from the table, with a snapshot test. An unknown command or option ends with code 2.
- Evaluate this table against generated CLI metadata, and write the result into ADR-0035. State on 2026-12-30: written. The ADR chooses the table and says when to look at a generator again. The maintainer accepted the ADR on 2026-12-30.

### 0.4 Gates

- `tests/integration.sh BINARY`: version, help, code 2, `strace` shows no network system call, glibc requirement, size and peak memory printed. State on 2026-12-30: done.
- CI on pull requests: build, test, publish, integration, locked restore. Actions pinned by commit, least permissions. State on 2026-12-31: done, in `.github/workflows/ci.yml`. The first run of [pull request #3](https://github.com/felegy/local-ai-diagnostics/pull/3), on commit `cc35de5`, was green in both jobs.
- One artifact (ADR-0036): the publish job stores the binary with its SHA-256, the commit and the list of its dependencies. Tests, packages and the image take this file, nobody builds a second one. `tests/integration.sh` prints the hash of what it tested. State on 2026-12-31: in that run, the build job stored the artifact and the integration job tested the stored binary. All 49 checks passed. No package or image exists yet.
- Show each gate red once, on a branch that is thrown away: a reflection-based `JsonSerializer` call, a changed lock file, a socket in the program. A gate that was never red proves nothing. State on 2026-12-31: done. The reflection call was red in the step "Build", and the lock file in the step "Lock files match the projects". The socket was red in the steps "Test" and "Integration test". The branches are deleted, and the text of pull request #3 links the three runs.
- Repair the lost error message when stdin and stdout are closed and stderr is open. One tested idea, not a decision: look at the descriptors first, then hold `/dev/null` in the closed ones among 0 to 2. State on 2026-12-30: done. The program holds the root directory `/` instead, because a chroot can lack `/dev/null`, and this way costs less.
- Repair the missing output without a usable `/proc/self/fd`. One tested idea, not a decision: ask the descriptor itself with `fstat` (`File.GetUnixFileMode` on a `SafeFileHandle` that does not own it), so `/proc` is not necessary. State on 2026-12-30: done. The program uses this idea.
- `tests/integration.sh` covers closed stdout, closed stdin plus stdout, and an empty `/proc`. It checks the text on stderr and the exit code. Before this slice, no test failed if the program opened a file before it looked at the descriptors. State on 2026-12-30: done. A check of the order of the system calls now fails in that case.

## Acceptance

- [ ] The ADRs for M0 and M1 are Accepted, `LICENSE` exists, and ADR-0035 has the result of its evaluation.
- [ ] `docs/host-facts.md` is from the target and holds nothing that identifies a person or a machine.
- [ ] A fresh clone builds with the documented commands only. `dotnet publish` prints no `IL` warning.
- [ ] CI is green, and the pull request links the three red runs. The hash in the test log is the hash of the stored artifact.
- [ ] `docs/development.md` has the commands, the SDK rule and the layout.

## Security notes

The repository is public. No output from a real machine goes into it except `docs/host-facts.md`, and that only after the maintainer has read it. Nothing from private repositories: no code, no keys, no test certificates, no further file names (ADR-0028, ADR-0038). The maintainer switches on GitHub's secret scanning with push protection.

## Stop and ask when

- a host fact contradicts an ADR,
- YamlDotNet cannot be restored with a locked hash, or the AOT publish warns.
