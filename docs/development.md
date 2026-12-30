# Development

How to build and test `local-agent`. All commands run in the root of the repository.

## Prerequisites

The build runs on Linux x64.

- `git`, `curl`, `tar` and `sha512sum`
- `clang`, `zlib1g-dev` and `libicu-dev` from the distribution. An administrator installs them with `sudo apt install clang zlib1g-dev libicu-dev`.
- `strace`, `bwrap` (Bubblewrap), `readelf` and `shellcheck` for the [integration test](#integration-test)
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

The script does not build anything, so it can test a downloaded binary. The file must be executable. The script reads two files of the repository: the expected help text in `tests/LocalAgent.Tests/fixtures/help.txt` and the glibc version of the target in [host facts](host-facts.md). The binary must not need a newer glibc.

The script prints one `PASS` or `FAIL` line for each check. It also prints the hash, the size, the run time and the peak memory of the binary. The numbers have no limit yet. The exit code is 0 if all checks passed, 1 if a check failed, and 2 if the test cannot run, for example because a tool is missing.

Some checks need an empty `/proc`, an empty `/dev` or an unreadable root directory, so they run the binary in a `bwrap` sandbox. If `bwrap` cannot create the sandbox, they fail with `NO SANDBOX`. That line says nothing about the program. A system can block unprivileged user namespaces, for example through AppArmor.

The script holds a list of the files that the program may open. If the program opens another path, a check fails. Add a path only with its reason, and never with a wildcard. The root directory `/` is not in the list, because the program opens it only if a standard stream is closed. A separate check covers that case. It also fails if the program opens a file before it looks at the descriptors of the closed streams.

## Packages

`nuget.config` allows nuget.org only. The versions are in [`Directory.Packages.props`](../Directory.Packages.props). The licenses are in [licences](licences.md). A new run-time package needs an ADR.

Two files pin the content of what a build downloads:

| File | Pins | Checked by |
|---|---|---|
| `packages.lock.json` of each project | the packages of the project and their dependencies | NuGet |
| [`src/LocalAgent/PackageDownloads.targets`](../src/LocalAgent/PackageDownloads.targets) | what the SDK downloads for itself, for example the runtime that is linked into the binary and the native compiler | a target in that file, before compilation |

If the environment has `CI=true`, a restore fails when a lock file does not match. Without it, a restore updates the lock file. A publish for `linux-x64` does not change a lock file, because the project names that target in `RuntimeIdentifiers`. Do not use `dotnet restore -r`.

To update a package, change the version in `Directory.Packages.props`. Run `dotnet restore`, read the difference in the lock files, and update [licences](licences.md).

## How to update the SDK

1. Change the version in `global.json`.
2. Change the version and the hash in [SDK version](#sdk-version), and install the new SDK.
3. Restore into an empty package folder: `NUGET_PACKAGES=$(mktemp -d) dotnet restore`. The hash of each downloaded package is `contentHash` in `<folder>/<name>/<version>/.nupkg.metadata`. The folder names are in lowercase.
4. Write the new versions and hashes into `PackageDownloads.targets`.
5. The SDK archive brings the app host (`Microsoft.NETCore.App.Host.linux-x64`), so step 3 does not download it. To get its hash, restore a temporary project outside the repository that has only a `PackageDownload` item for it.
6. Run `dotnet restore` to update the lock files. Then build, test and publish.

If a hash differs without a change of the version, stop and find out why.

## Layout

| Path | Holds |
|---|---|
| `src/LocalAgent/` | the program, one folder and namespace for each [module](architecture/overview.md#modules). Now only `Cli` |
| `tests/LocalAgent.Tests/` | xUnit v3 tests on Microsoft.Testing.Platform, with `fixtures/` |
| `tests/integration.sh` | the [integration test](#integration-test) of the published binary |
| `LocalAgent.slnx` | both projects |
| `global.json`, `Directory.*.props`, `nuget.config` | the SDK version, build rules and packages |
| `docs/`, `prompts/`, `schemas/`, `examples/`, `eng/` | see [the repository](architecture/overview.md#repository) |
