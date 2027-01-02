# Development

How to build and test `local-agent`. All commands run in the root of the repository.

## Prerequisites

The build runs on Linux x64.

- `git`, `curl`, `tar` and `sha512sum`
- `jq` for [`eng/dependencies.sh`](../eng/dependencies.sh)
- `clang`, `zlib1g-dev` and `libicu-dev` from the distribution. An administrator installs them with `sudo apt install clang zlib1g-dev libicu-dev`.
- `python3` with PyYAML and jsonschema for the [independent tools](#independent-tools). On Ubuntu these are the packages `python3-yaml` and `python3-jsonschema`.
- `strace`, `bwrap` (Bubblewrap), `readelf`, `python3` and `shellcheck` for the [integration test](#integration-test)
- the .NET SDK, see [SDK version](#sdk-version)

Native AOT needs a compiler and a linker. The project uses `/usr/bin/clang` and `/usr/bin/objcopy` by full path. So the binary links against the glibc of the system, also when `PATH` has another toolchain first, for example from Homebrew.

## SDK version

[`global.json`](../global.json) names one exact SDK version, with `rollForward: disable`. Another version does not build the repository.

Install that version into `~/.dotnet` from the official archive. The hash is the SHA-512 value that Microsoft publishes in [the release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json). `tar` runs only if the hash is correct.

```bash
version=10.0.405
hash=04194d97c08e371b9a91fa0617ad23dc6b228d3f7c776201c01af1433d569f95f3f30c88c6617c3bbc70f54eb8b4c4333a8b02bdb3ec80fb684dce54e2a37da5
dir=$(mktemp -d)
curl -fSLo "$dir/sdk.tar.gz" "https://builds.dotnet.microsoft.com/dotnet/Sdk/$version/dotnet-sdk-$version-linux-x64.tar.gz"
echo "$hash  $dir/sdk.tar.gz" | sha512sum -c && mkdir -p ~/.dotnet && tar -xzf "$dir/sdk.tar.gz" -C ~/.dotnet
rm -r "$dir"
```

Do not edit a shell startup file for this. Set the variables in the shell that builds:

```bash
export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 TESTINGPLATFORM_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
```

The two `OPTOUT` variables switch off the telemetry of the SDK and of the test platform ([ADR-0019](ADR/0019-ADR_offline_first_supply_chain.md)). `DOTNET_NOLOGO` hides the welcome text.

## Build, test and publish

```bash
dotnet build -c Release
dotnet test -c Release --no-build
dotnet publish src/LocalAgent -c Release -r linux-x64 -o out
out/local-agent --version
```

The publish makes the Native AOT binary `out/local-agent`, and its debug symbols in `out/local-agent.dbg`. A warning is an error. An `IL` warning means that code needs reflection, so fix the cause.

`--version` shows the version and the commit of the build. A build without git data shows `+unknown`.

## Integration test

`tests/integration.sh` tests the published binary. It is level L2 of the [test levels](roadmap.md#test-levels).

```bash
bash tests/integration.sh out/local-agent
shellcheck -S style tests/*.sh
```

A second argument is optional. It is the commit that `--version` must name, as 40 or 64 hex digits.

The script does not build anything, so it can test a downloaded binary. The file must be executable. The script reads these files of the repository: the expected help text in `tests/LocalAgent.Tests/fixtures/help.txt`, the glibc version of the target in [host facts](host-facts.md), the example plan and the [corpus of plans](#corpus-of-plans). The binary must not need a newer glibc. Do not run the script as root, because root may read a file without the right to read it.

The script prints one `PASS` or `FAIL` line for each check. It also prints the hash, the size, the run time and the peak memory of the binary. The peak memory must stay below the budget of 32 MiB. The other numbers have no limit yet.

For `validate` the script runs the whole corpus, so the published binary must give the same verdicts as the unit tests. The files of `refused/` and `unresolved/` must give what their tables say. For each file of `accepted/`, the script decides from the file what it must give, and never from the output of the program:

- A tool that is not in the list of capabilities in the script gives `plan.unknown_capability`.
- A file in the list of the script for unknown parameters gives `plan.unknown_field`. The script cannot read YAML, so it names these files.
- Each other file resolves.

If you add a capability, or a plan in `accepted/` with an unknown parameter, change the list in the script. The script also compares the output of `validate`, `collectors list` and `collectors show` with text that it holds.

The script also gives the binary files that it must refuse, for example a FIFO and a device, and it looks with `strace` that the program never opens them. It swaps a file for a FIFO while `strace` holds back the open, and it injects errors into the open, the look at the type and the read. It also compares the flags of the open with the decision ([ADR-0045](ADR/0045-ADR_native_file_open_and_type_check.md)). The socket for these checks comes from `python3`. The exit code is 0 if all checks passed, 1 if a check failed, and 2 if the test cannot run, for example because a tool is missing.

Some checks need an empty `/proc`, an empty `/dev` or an unreadable root directory, so they run the binary in a `bwrap` sandbox. If `bwrap` cannot create the sandbox, they fail with `NO SANDBOX`. That line says nothing about the program. A system can block unprivileged user namespaces, for example through AppArmor.

The script holds a list of the files that the program may open. If the program opens another path, a check fails. Add a path only with its reason, and never with a wildcard. The root directory `/` is not in the list, because the program opens it only if a standard stream is closed. A separate check covers that case. It also fails if the program opens a file before it looks at the descriptors of the closed streams.

For `--version`, `--help`, an unknown command, `validate` and the `collectors` commands, the script also fails on a system call that changes the file system without an open, for example `mkdir`, `unlink`, `rename` or `chmod`. It does not cover a write through a file that was already open, such as stdout, a change through a memory mapping, a change through `ioctl` (for example file attributes), or what the other commands and runs do.

## Corpus of plans

`tests/LocalAgent.Tests/fixtures/plans/` holds one file for each case:

| Directory | The plan | Table |
|---|---|---|
| `accepted/` | must be accepted by the [contract](architecture/contracts.md#plan). The registry still refuses many of these plans, because they name a tool that does not exist or give a parameter that the capability does not have | none |
| `refused/` | must be refused by the reader of documents | `refused.tsv` |
| `unresolved/` | has a valid form, and the registry must refuse it | `unresolved.tsv` |

A table names the code, line and column of each file, with a tab between them. A shell script can read these tables too, so that the same files can test the published binary.

The files are exact bytes. `.gitattributes` and `.editorconfig` keep git and editors from changing them. If you add a case for wrong bytes, write it with `printf` and not with an editor. The files in `unresolved/` are plain text with LF. The unit tests fail if a file in `refused/` or `unresolved/` has no line in its table.

## Schemas

A test writes the schema of the plan from the contract types in `src/LocalAgent/Documents` and compares it with [`schemas/diagnostic-plan.v1.schema.json`](../schemas/diagnostic-plan.v1.schema.json), byte for byte. If they differ, the test fails and shows the lines.

After a change of a contract type, run this command and read the difference:

```bash
UPDATE_SCHEMAS=1 dotnet test -c Release
git diff schemas/
```

The command builds the code first. With `--no-build`, the test uses the types of the last build. If the environment has `CI=true`, `UPDATE_SCHEMAS` has no effect, so CI cannot rewrite a file and pass.

The writer is `tests/LocalAgent.Tests/SchemaWriter.cs`. It is part of the tests, because the program does not use a schema at run time. It stops with an error at a type or an attribute that it does not know. If you add a rule attribute, teach it to the writer and add it to a sample type in `SchemaRuleTests.cs`.

A schema does not say everything that the program checks. The [YAML profile](architecture/contracts.md#yaml-profile) is about the bytes and the YAML of a file, and a schema does not see them. So another tool that reads a YAML file with its own rules can give another verdict than the program. For example, it can read `True` as a boolean, but the program reads a string.

## Independent tools

A parser is not tested against its own output ([ADR-0037](ADR/0037-ADR_oracle_based_behavioral_compatibility.md)). So [`tests/oracles.py`](../tests/oracles.py) compares the unit test build of the program with PyYAML and with the jsonschema validator:

```bash
dotnet test -c Release
python3 -I tests/oracles.py tests/LocalAgent.Tests/bin/Release/net10.0/oracle-trees
```

The unit test `OracleTreeTests` writes the trees that the program made from the corpus and the examples. So the program needs no command for this.

| Check | Compares |
|---|---|
| `yaml` | each accepted plan and example plan, read by PyYAML without its type rules. The script applies the types of the [YAML profile](architecture/contracts.md#yaml-profile) |
| `tree` | the trees of the program with the schema of the plan |
| `file` | the files with the schema, read by another tool: JSON by Python, YAML with the YAML 1.1 types of PyYAML. Also the other example documents |

A difference that we want has a line with its reason in [`tests/oracles-known.tsv`](../tests/oracles-known.tsv). The script fails for a line that no longer applies. A file that the YAML profile refuses gets no check, because a schema does not see bytes or YAML.

If your system has no such packages, run the script in an `ubuntu:24.04` container that has them. Give the container only the repository, read-only.

## CI

[`.github/workflows/ci.yml`](../.github/workflows/ci.yml) runs for each pull request to `main` and for each push to `main`. It has a read-only token and no secrets. Each action is pinned by a full commit SHA.

The job `build` runs on Ubuntu 24.04. The binary needs the glibc of the system that builds it, or a newer one, and Ubuntu 24.04 has an older glibc than the target. The job does these steps:

1. Run `shellcheck` on the scripts.
2. Install the SDK version of `global.json` from the official archive, and check its hash.
3. Restore in locked mode into an empty package folder. Then write the lock files again from the project files, and run [`eng/check-locks.sh`](../eng/check-locks.sh).
4. Build and test.
5. Install `python3-yaml` and `python3-jsonschema` from Ubuntu, and run the [independent tools](#independent-tools).
6. Publish for `linux-x64`, and run `eng/check-locks.sh` again.
7. Store the artifact.

`eng/check-locks.sh` fails if a project has no committed `packages.lock.json`, or if NuGet does not use that file. NuGet uses another file if `NuGetLockFilePath` is set or if a `packages.<project name>.lock.json` exists. The script also fails if a lock file is changed, deleted or new compared with git. It reads what the last restore used, so restore first.

If a unit test fails, the job still publishes and stores the binary, so that the integration test can run. The run fails in any case.

For a pull request, CI builds the head commit of the branch, not the merge commit that GitHub makes. So `--version` names a commit that you can fetch. The merge result is built when it arrives on `main`.

The job `integration` builds nothing. It downloads the artifact, compares the hash of the binary with the hash that `build` reported, and runs the [integration test](#integration-test). Ubuntu 24.04 does not let `bwrap` create a user namespace. So the job loads the AppArmor profile `bwrap-userns-restrict` from the package `apparmor-profiles`, which allows this for `/usr/bin/bwrap` only. A green run says nothing about [level L3](roadmap.md#test-levels), because the runner is not the target.

CI does not run `actionlint`. After a change of the workflow, run it yourself.

### The artifact

The artifact `local-agent-linux-x64` is on the page of the workflow run, for 30 days. Use it only from a green run. The job also stores it after a failed unit test.

| File | Holds |
|---|---|
| `local-agent` | the binary |
| `local-agent.sha256` | its SHA-256, in the format of `sha256sum` |
| `local-agent.dbg` | the debug symbols of this binary. They are not for distribution |
| `commit.txt` | the commit that was built |
| `dependencies.txt` | name, version and content hash of each package in the lock file of the program and in `PackageDownloads.targets` |

[`eng/dependencies.sh`](../eng/dependencies.sh) writes `dependencies.txt`. It needs `jq` and a restore of the program, because MSBuild reads the pins and runs the target that checks them. The list also has build tools. It does not name what the system toolchain links into the binary, for example the start code of glibc.

To check a downloaded artifact:

```bash
gh run download <run id> -n local-agent-linux-x64 -D <folder>
cd <folder>
sha256sum -c local-agent.sha256
```

The same hash is in the log of the job `build` and in the first line of the integration test.

## Packages

`nuget.config` allows nuget.org only. The versions are in [`Directory.Packages.props`](../Directory.Packages.props). The licenses are in [licences](licences.md). A new run-time package needs an ADR.

Two files pin the content of what a build downloads:

| File | Pins | Checked by |
|---|---|---|
| `packages.lock.json` of each project | the packages of the project and their dependencies | NuGet |
| [`src/LocalAgent/PackageDownloads.targets`](../src/LocalAgent/PackageDownloads.targets) | what the SDK downloads for itself, for example the runtime that is linked into the binary and the native compiler | a target in that file, before compilation |

If the environment has `CI=true`, a restore fails when a lock file does not match. Without it, a restore updates the lock file. A locked restore does not see each change: it accepts a changed `resolved` version and takes it. So CI also writes the lock files again and runs `eng/check-locks.sh`. A publish for `linux-x64` does not change a lock file, because the project names that target in `RuntimeIdentifiers`. Do not use `dotnet restore -r`.

To update a package, change the version in `Directory.Packages.props`. Run `dotnet restore`, read the difference in the lock files, and update [licences](licences.md).

## How to update the SDK

1. Change the version in `global.json`.
2. Change the version and the hash in [SDK version](#sdk-version), and install the new SDK. Change the hash in [the workflow](../.github/workflows/ci.yml) too.
3. Restore into an empty package folder: `NUGET_PACKAGES=$(mktemp -d) dotnet restore`. The hash of each downloaded package is `contentHash` in `<folder>/<name>/<version>/.nupkg.metadata`. The folder names are in lowercase.
4. Write the new versions and hashes into `PackageDownloads.targets`.
5. The SDK archive brings the app host (`Microsoft.NETCore.App.Host.linux-x64`), so step 3 does not download it. To get its hash, restore a temporary project outside the repository that has only a `PackageDownload` item for it.
6. Run `dotnet restore` to update the lock files. Then build, test and publish.

If a hash differs without a change of the version, stop and find out why.

## Layout

| Path | Holds |
|---|---|
| `src/LocalAgent/` | the program, one folder and namespace for each [module](architecture/overview.md#modules). Now `Cli`, `Documents`, `Policy`, `Capabilities` and `Host` |
| `tests/LocalAgent.Tests/` | xUnit v3 tests on Microsoft.Testing.Platform, with `fixtures/` |
| `tests/integration.sh` | the [integration test](#integration-test) of the published binary |
| `tests/oracles.py`, `tests/oracles-known.tsv` | the comparison with [independent tools](#independent-tools), and the differences that we want |
| `LocalAgent.slnx` | both projects |
| `.github/workflows/ci.yml` | [CI](#ci) |
| `eng/check-locks.sh` | the check of the lock files |
| `eng/dependencies.sh` | the dependency list of the binary |
| `global.json`, `Directory.*.props`, `nuget.config` | the SDK version, build rules and packages |
| `docs/`, `prompts/`, `schemas/`, `examples/`, `eng/` | see [the repository](architecture/overview.md#repository) |
