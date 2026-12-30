# M0 · Baseline

**Objective:** Checked facts about the target, accepted decisions, and an empty program that passes every gate the real one will have to pass.

**Needs:** decisions 1 and 2 of [the review](../docs/architecture/review.md#decisions-for-the-maintainer) · **ADRs:** the M1 rows of [the index](../docs/ADR/README.md) · **Unlocks:** M1

## Read first

`docs/architecture/review.md`, `docs/architecture/overview.md`, `docs/architecture/verified-facts.md`. For the build conventions the repository [sysmon-mcp](https://github.com/felegy/sysmon-mcp) (MIT, same author): `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `nuget.config`, `src/SysMon/SysMon.csproj`, `src/SysMon/PackageDownloads.targets`, `.github/workflows/ci.yml`, `tests/integration.sh`, `tests/glibc.sh`.

## Scope

In: errata, host facts, build, CI, `--version` and `--help`. Out: any feature. No plan parser, no placeholder commands.

## Slices

### 0.1 Decisions

- The maintainer accepts or changes the ADRs that M1 needs. An agent prepares the edit and never sets `Accepted` itself.
- Correct the [errata](../docs/ADR/README.md#errata) in place, after the maintainer has confirmed that "LIOS2" means LUKS2, and then remove that section.
- Add `LICENSE` as decided.

### 0.2 Host facts

- The maintainer runs `eng/host-facts.sh` on the target, reads the output, and commits it as `docs/host-facts.md`.
- Compare it with `verified-facts.md`. For each difference: what it changes in the design, and which ADR it touches. Move confirmed lines out of "Not verified".

### 0.3 Build

- Take over the conventions of sysmon-mcp: exact SDK with `rollForward: disable`, central package versions, lock files, nuget.org only, warnings as errors, pinned hashes for the packages that the SDK downloads for itself.
- `src/LocalAgent/LocalAgent.csproj`: assembly `local-agent`, Native AOT, invariant globalization, size optimization, stripped symbols, the 4 MB gen0 budget. **Different from sysmon-mcp:** only `linux-x64`, and `UseSystemResourceKeys` stays off.
- `tests/LocalAgent.Tests` with xUnit v3 on Microsoft.Testing.Platform.
- YamlDotNet as the only run-time package, pinned, licence noted in `docs/licences.md`.
- `local-agent --version` (with the commit) and `--help`; an unknown command or option ends with code 2.

### 0.4 Gates

- `tests/integration.sh BINARY`: version, help, code 2, `strace` shows no network system call, glibc requirement, size and peak memory printed.
- CI on pull requests: build, test, publish, integration, locked restore. Actions pinned by commit, least permissions.
- Show each gate red once, on a branch that is thrown away: a reflection-based `JsonSerializer` call, a changed lock file, a socket in the program. A gate that was never red proves nothing.

## Acceptance

- [ ] The ADRs for M1 are Accepted, `LICENSE` exists, no "Rust", "Cargo" or "LIOS2" is left in the ADRs except where they describe history.
- [ ] `docs/host-facts.md` is from the target and holds nothing that identifies a person or a machine.
- [ ] A fresh clone builds with the documented commands only. `dotnet publish` prints no `IL` warning.
- [ ] CI is green, and the pull request links the three red runs.
- [ ] `docs/development.md` has the commands, the SDK rule and the layout.

## Security notes

The repository is public. No output from a real machine goes into it except `docs/host-facts.md`, and that only after the maintainer has read it. Nothing from private repositories, not even names of their files (ADR-0028).

## Stop and ask when

- a host fact contradicts an ADR,
- YamlDotNet cannot be restored with a locked hash, or the AOT publish warns.
