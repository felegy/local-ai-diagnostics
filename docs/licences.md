# Licences

The licenses of what the build uses. Each line is from the metadata of the package on nuget.org. The project itself has the [MIT](../LICENSE) license.

## In the binary

| Package | Version | License | Part |
|---|---|---|---|
| YamlDotNet | 18.1.2 | MIT | the only run-time package. The module `Documents` uses it |
| Microsoft.NETCore.App.Runtime.NativeAOT.linux-x64 | 10.0.16 | MIT | the runtime and native libraries that are linked into the binary |
| Microsoft.NETCore.App.Runtime.linux-x64 | 10.0.16 | MIT | the class library that is compiled into the binary |

The runtime package has a file `THIRD-PARTY-NOTICES.TXT`. It names code from other projects, for example zlib-ng and Brotli. Before a binary is distributed, include these notices with it. This is not done yet.

## Build tools

| Package | Version | License |
|---|---|---|
| Microsoft.DotNet.ILCompiler, runtime.linux-x64.Microsoft.DotNet.ILCompiler | 10.0.16 | MIT |
| Microsoft.NET.ILLink.Tasks | 10.0.16 | MIT |

## CI actions

The [workflow](../.github/workflows/ci.yml) uses these actions. The license is the one that GitHub reports for the repository of the action.

| Action | Version | License |
|---|---|---|
| actions/checkout | 7.0.1 | MIT |
| actions/upload-artifact | 7.0.2 | MIT |
| actions/download-artifact | 8.0.2 | MIT |

## CI tools

CI installs these Ubuntu packages for [the comparison with independent tools](development.md#independent-tools). They are not in the binary.

| Package | License |
|---|---|
| python3-yaml (PyYAML) | MIT |
| python3-jsonschema | MIT |

## Tests only

These packages are not in the binary.

| Packages | License |
|---|---|
| xunit.v3 4.0.4 with its parts, xunit.analyzers 2.4.0 | Apache-2.0 |
| Microsoft.Testing.Platform and its extensions (2.5.3), Microsoft.ApplicationInsights, Microsoft.Bcl.AsyncInterfaces, Microsoft.Win32.Registry, System.Security.AccessControl | MIT |

## Adapted code

`src/LocalAgent/PackageDownloads.targets` is adapted from [sysmon-mcp](https://github.com/felegy/sysmon-mcp) (MIT, Copyright (c) 2026 Gabor FELEGYHAZI). The build conventions also follow that repository, and `.github/workflows/ci.yml` follows its workflow. The `PASS` and `FAIL` helpers and the glibc check of `tests/integration.sh` are adapted from its `tests/integration.sh` and `tests/glibc.sh`.
