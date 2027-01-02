# Command line

`local-agent` runs without privileges and exits when it is done. A command exists only from the milestone that implements it. There are no placeholders.

| Command | Does | From |
|---|---|---|
| `validate --plan FILE` | parse, check and resolve the plan. Print what will run, what it reads and how sensitive it is. Collects nothing | M1 |
| `diagnose --plan FILE [--yes] [--host-root DIR]` | the same, then ask, collect, and write the session and its report. Prints the session id | M1 |
| `report show SESSION` | print the local report. `--last` works instead of an id | M1 |
| `report verify SESSION` | compare all files with the manifest and rebuild facts, findings and report | M1 |
| `collectors list` / `collectors show ID` | the registry | M1 |
| `sessions list` | id, plan, state, outcome, size | M1 |
| `completion zsh` / `completion bash` | print the completion script | M1 |
| `report export SESSION --to FILE` | redacted draft, review, confirmation, then the shareable file | M2 |
| `collectors catalog` | the registry and the plan contract as Markdown for Claude | M2 |
| `diagnose … --analyze` | add the local model's hypotheses | M4 |
| `models list` / `models verify ID` | installed models, hashes, licenses | M4 |
| `snapshots list` | snapshots with label, age and whether they are valid baselines | M6 |
| `diff --from SNAPSHOT --to SNAPSHOT` | compare two read-only trees | M6 |
| `change prepare FILE` | inspect, copy and hash the file. Print the command for the operator | M7 |
| `change show ID` / `change diff ID` | manifest and records, or the difference between both snapshots | M7 |
| `change export ID` | proposal for the image repository as a patch file | M8 |

`sudo local-agent-apply ID --sha256 HASH` is a separate program (M7). `local-agent` prints this line, but it never runs it.

`validate` reads the plan file and parses it. It checks the plan against [the contract](contracts.md#plan), then compares each tool with the registry and checks its parameters. For an accepted plan it prints the resolved plan. Each step has its version, class, sensitivity with the reason, parameters, reads and limits, and the last line has the highest sensitivity of the plan. The [JSON output](contracts.md#output-of-validate) has the same steps without the reason. `validate` opens no file but the plan, collects nothing and asks for no consent.

`collectors list` prints the id, class, sensitivity and summary of each capability. `collectors show ID` prints all that the program says about one capability. Neither command collects anything. The [JSON output](contracts.md#output-of-collectors) is a contract too.

One static table describes every command: name, options, help text and handler ([ADR-0035](../ADR/0035-ADR_generated_cli_and_explicit_dispatch.md)). Dispatch, `--help` and completion all come from it, and snapshot tests show each change. The table says which commands exist. The registry and policy decide what a plan may do, and nothing in a plan can select a command or a handler.

Differences from the brief, with the reason:

- `diagnose` has no `--output`. The report is unreviewed at that point, `report export` is the way out (ADR-0041).
- `change apply fix.sh` is gone. A path can change after the review, an id with a hash cannot (ADR-0044).
- `change diff` and `change export` take an id. "The last one" is a guess that costs too much when it is wrong.

## Consent

| The plan | Terminal, without `--yes` | Terminal, with `--yes` | No terminal, without `--yes` | No terminal, with `--yes` |
|---|---|---|---|---|
| highest sensitivity `low`, no `host` collector | runs | runs | runs | runs |
| highest sensitivity `personal`, no `host` collector | shows the resolved plan, asks y/N | runs | exit 10 | runs |
| highest sensitivity `secret_prone`, or any `host` collector | shows the resolved plan, asks to type the capability id | shows the resolved plan, asks to type the capability id | exit 10 | exit 10 |

`--yes` is the answer to y/N, and to nothing else. A `secret_prone` plan or a plan with a `host` collector needs a person who types the capability id. Without a terminal, it ends with code 10, also with `--yes`.

This rule is a function in the module `Policy`, and unit tests compare it with this table. No command calls it yet. `diagnose` does that with slice 1.6 of M1.

`report export` and `local-agent-apply` always need a terminal and a typed confirmation.

## Options for every command

- `--json`: one JSON object on stdout instead of text. Errors go to stderr as `{"error":{"code":"plan.duplicate_key","message":"…","line":15,"column":1}}`. An error that has no place in a document has no `line` and no `column`. Codes are stable, messages are not. Three kinds of message stay text, also with `--json`: a refused command line, `local-agent: cannot write the output.` and `local-agent: internal error. This is a bug.`
- `--host-root DIR`: read `/proc`, `/sys` and `/etc` below `DIR`, for tests and for a mounted snapshot. Every record gets `origin: host_root`, and the report carries a banner.
- `--version`, `--help`.

A command name has one word or two, and each word is one argument of the command line, as in `collectors show`. `collectors show` also needs the ID of a capability as its argument.

An unknown option is an error. The program checks the whole command line before a command runs, and each of these ends with code 2:

- an option without its value
- an option that is there twice
- a required option that is missing
- a required argument that is missing, for example `collectors show` without an ID
- an argument that the command does not have
- an unknown command, also an unknown second word, as in `collectors frobnicate`
- the first word of a command of two words alone, as in `collectors`

A value cannot start with `-`, so that a forgotten value does not take the next option. For a file with such a name, write `./-name`. There is no `--option=value` form.

A command line that the program refuses gets a text message, also with `--json`, because the program did not understand the line. An argument that starts with `-` is read as an option, so `collectors show -x` is an unknown option.

`collectors show` with an ID that is not in the registry is also wrong usage, with code 2. The program understood the line, so this error has the code `capability.unknown`, and with `--json` it is an object. The message lists the known ids. It shows the ID as it shows a path, with printable ASCII only, and it cuts an ID with more than 64 characters after the first 64.

The program itself reads one environment variable, `XDG_STATE_HOME`, for the store. The .NET runtime inside the binary also reads `DOTNET_*` variables, and they can change how the runtime works. For example, `DOTNET_GCHeapHardLimit=1` stops the program before it starts, with exit code 255. If stdin or stdout is a terminal, the runtime also reads the terminfo entry that `TERM` names, and it writes the set-up sequences of that terminal. The locale does not change the output: it is always UTF-8.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | done, outcome `complete` |
| 1 | internal error, or the output cannot be written |
| 2 | wrong usage |
| 3 | document refused: syntax, contract, version, limit, unknown capability in a plan |
| 4 | refused by policy, or the operator said no |
| 5 | done, outcome `partial` |
| 6 | required isolation is not available |
| 7 | integrity check failed |
| 8 | the session is missing or in a state that does not allow this |
| 10 | a person has to decide: no terminal, or the printed command has to be run |
| 130 | interrupted |

If the reader of a pipe closes it early, the runtime ignores this write error, so the code can be 0 and not 1.

A plan file that does not exist, cannot be read or is not a regular file is wrong usage, so the code is 2. A directory, a FIFO, a socket and a device are not regular files. The program does not wait for a FIFO, and it reads nothing from a device ([ADR-0045](../ADR/0045-ADR_native_file_open_and_type_check.md)). A symbolic link to a regular file is allowed, because the operator names the path.

| Code of the error | The plan file |
|---|---|
| `file.not_found` | does not exist, or a link leads to nothing |
| `file.not_regular` | is a directory, a FIFO, a socket or a device |
| `file.unreadable` | cannot be read, for example without the right to read it. The path can also be one that the program cannot use: it is empty, or it has the character U+FFFD or bytes that are not UTF-8. Rename such a file |

A plan file with more than 65536 bytes is a refused document: `plan.too_large`, code 3.

In a message, a path shows printable ASCII only, and every other character as `\uXXXX`. A path with more than 64 characters is cut in the middle: its first 24 and its last 40 characters stay, with `...` between them. So the name of the file stays visible, unless the name alone is longer than the end.

If a caller closes stdin, stdout or stderr, the program first looks at all three. Then it opens the root directory `/` once for each closed one, so that no other file or stream can take its place. The program does not need `/proc` or `/dev/null` for this. Two limits remain. If the program cannot open `/`, and stdin and stdout are closed, the error message on stderr is lost. If the process has too few free file descriptors, for example after `ulimit -n 7`, the output cannot be written, and the error message can be lost too. In both cases the exit code stays correct, and no text goes to a wrong stream. With `ulimit -n 3` or less, the system cannot load the program, and the exit code is not from the program.
