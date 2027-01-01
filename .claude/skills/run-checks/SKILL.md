---
name: run-checks
description: Build and test LocalAI Diagnostics the way CI does, including the Native AOT binary, and investigate red CI, IL warnings or flaky tests. Use before a commit or pull request and after every change to code, contracts, schemas or scripts.
---

# Run the checks

The checks need the exact SDK of `global.json`, `clang`, `zlib1g-dev`, `jq`, `strace`, `bwrap`, `readelf`, `shellcheck` and Python with PyYAML and jsonschema. How to install the SDK and
which variables to set: `docs/development.md`. The `Brewfile` installs a part of the tools and says where the others come from.
From the repository root:

```bash
dotnet restore --force-evaluate -p:RestoreLockedMode=false
bash eng/check-locks.sh   # fails for a lock file that differs from git. After an intended change, commit it first
dotnet build -c Release
dotnet test -c Release --no-build
python3 -I tests/oracles.py tests/LocalAgent.Tests/bin/Release/net10.0/oracle-trees   # needs PyYAML and jsonschema, see docs/development.md
dotnet publish src/LocalAgent -c Release -r linux-x64 -o out
bash eng/check-locks.sh
bash tests/integration.sh out/local-agent
shellcheck -S style eng/*.sh eng/git-hooks/* tests/*.sh
```

| Changed | Run |
|---|---|
| Only Markdown | Links and anchors of the changed pages. No ADR number twice: `ls docs/ADR \| cut -c1-4 \| grep -E '^[0-9]+$' \| sort \| uniq -d` prints nothing |
| `src/`, `tests/`, `schemas/`, `examples/` | everything |
| `eng/`, shell scripts | `shellcheck`, and the script itself in a harmless way |
| Sandbox, limits, helper | everything, and the L3 or L4 script by the user |

- The published binary counts. A green JIT test says nothing about trimming. Contract and parser tests run against both.
- An `IL` warning is a failure. Find the call that needs reflection and replace it. Do not suppress it.
- A changed schema file is the result of a changed type. Read the difference, then use the `change-contract` skill.
- The trace in `tests/integration.sh` fails when the program opens a new path or makes a network call. Extend the list only with a reason, never with a wildcard.
- Budgets: the script prints size, time and peak memory. More than 10 % over the last value on `main` needs an explanation.

Never run `tests/host/*.sh` or `tests/vm/*.sh`: they need the real system or write to it. Give the user the command. Never run `local-agent diagnose` without `--host-root`.

Report the numbers: tests, checks, size, memory. Name what was skipped.

## Red CI

Find the first real error in the log. Do not run a job again in the hope that it turns green, except for a clear outage.

## A flaky test

Explain the order of events that leads to the failure. A longer time limit without that explanation is not a fix. Decide whether the test or the program has the race. Wait for a state, not for time. Then run the class 30 times while all cores are busy.
