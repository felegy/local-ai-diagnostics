# Contracts

Documents that cross a trust boundary. The schemas are in [`schemas/`](../../schemas), valid samples in [`examples/`](../../examples). Reasons are in ADR-0040, ADR-0041 and ADR-0042.

## Rules for all documents

- Field names are `snake_case`. Every document starts with `version`, an integer.
- The JSON replies of the commands, also the errors, are not documents in this sense, and they have no document version. If a reply has a field `version`, it is the version of the capability. This applies to the [output of validate](#output-of-validate) and to the [output of collectors](#output-of-collectors).
- A reader accepts exactly the versions it knows. Unknown fields, duplicate fields, a wrong type or a wrong case are errors, never warnings.
- Absent is not null. Leave out an optional field that has no value. Facts use `null` for "looked, but unknown", with a reason in `warnings`.
- An optional field may be added within a version. Every other change of what is accepted needs a new version and a migration note.
- Validation says that a document is well formed. It never says that something is allowed. That is the task of policy.

### YAML profile

Plans and change sets are written by hand or by Claude, so they may be YAML. The profile is a small subset, and JSON passes through the same parser:

| Accepted | Refused |
|---|---|
| one UTF-8 document, block and flow style, comments | a second document, invalid UTF-8, a byte order mark, NUL, more than 64 KiB |
| lines that end with LF or CR LF | a CR without LF, U+0085, U+2028, U+2029, and the bidirectional controls U+202A to U+202E and U+2066 to U+2069, also in comments |
| mappings with plain or quoted string keys | duplicate keys, complex keys, merge keys |
| `true`, `false`, integers as in JSON | null in any spelling |
| every other plain scalar as a string: `no`, `on`, `0o7`, `1.5`, `2026-12-30` | anchors, aliases, tags |
| depth 8, 2000 nodes, 4096 characters per scalar | anything beyond |

The characters in the second row are refused because a reviewer could see other lines than the program, so that a step could hide. In a quoted text, an escape such as `"\u202E"` is accepted, because the reviewer sees the escape. Only the escape for NUL is refused. All text of the file that is not a comment is a part of the plan, or the plan is refused.

An error names the line and column.

### Error codes

A refused document gives one error with one of these codes. The code stays the same between versions of the program, but the message can change. The commands print it as [the command line](cli.md#options-for-every-command) says.

| Code | The document is refused because |
|---|---|
| `plan.too_large` | the file has more than 64 KiB |
| `plan.encoding` | the file is not valid UTF-8, or it starts with a byte order mark |
| `plan.character` | the file has a character that YAML does not allow, for example NUL or an escape character, a CR without LF, or one of the characters U+0085, U+2028, U+2029, U+202A to U+202E and U+2066 to U+2069. An escape for NUL is refused too |
| `plan.empty` | the file has no document, for example only comments |
| `plan.syntax` | the YAML is not well formed, for example because of a tab in the indentation of a block. In flow style, a plain text that is `?` or ends with `:` is refused too, because other parsers read `[a:]` as a mapping |
| `plan.multiple_documents` | a second document starts |
| `plan.directive` | there is a line such as `%YAML` or `%TAG` before or after the document |
| `plan.alias` | there is an anchor or an alias |
| `plan.tag` | there is a tag |
| `plan.merge_key` | there is a plain `<<` as a key |
| `plan.invalid_key` | a key is a list, a mapping, null, a boolean or an integer |
| `plan.duplicate_key` | a key occurs twice in one mapping. The style of the quotes and escapes make no difference |
| `plan.null` | a value is null or empty |
| `plan.integer_range` | an integer does not fit into 64 bits with a sign |
| `plan.too_deep` | more than 8 lists and mappings are open. The outermost mapping is the first one |
| `plan.too_many_nodes` | there are more than 2000 nodes. Each mapping, list, key and value is a node |
| `plan.scalar_too_long` | a key or a value has more than 4096 characters |
| `plan.unsupported_version` | `version` is an integer, but this program cannot read that version |
| `plan.unknown_field` | the contract does not have this field. Upper and lower case are different |
| `plan.missing_field` | a required field is not there |
| `plan.wrong_type` | a value has another type than the contract says |
| `plan.length` | a text has too few or too many characters, or a list has too few or too many items |
| `plan.pattern` | a text does not match the pattern of its field |
| `plan.unknown_capability` | a `tool` is not in the registry. The message lists the known ids |

Line and column start at 1. A character is a Unicode code point. The position is the start of the value that is wrong. For an unknown, duplicate or invalid key it is the start of the key. For a missing field it is the start of the mapping that needs it. For `plan.syntax` it is the place where the parser stops. This can be inside a value or after the mistake. If the file is too large or empty, it is line 1, column 1.

If a document has several errors, the program reports only one. It looks at the size first, then at the characters, then at the YAML profile, and then at the contract. In each of these steps it reports the first error in the file. The contract has two exceptions: a wrong version comes before all other errors, and a missing field comes after the errors in the fields of the same mapping.

The registry checks come after all these steps. So a plan with an unknown tool and another mistake in its form gives the error of the form first. The program looks at the steps in the order of the plan, and it reports only the first wrong one. In a step, the tool comes before its `params`, because the tool says which parameters there are.

A wrong parameter gives a code of the contract: `plan.unknown_field`, `plan.wrong_type`, `plan.pattern`, `plan.missing_field` or `plan.length`. No capability has a required parameter or a length limit today, so no plan can get the last two. If a required parameter is missing and the step has no `params`, the position is the start of the step. A `params` that is not a mapping is already wrong in the form of the plan, and it gives `plan.wrong_type`.

## Plan

```yaml
version: 1
diagnostic:
  id: hdmi-resolution
  description: Find out whether the monitor, the link or the desktop limits the resolution.
collect:
  - tool: system.kernel
    optional: true
  - tool: graphics.drm_connectors
  - tool: graphics.edid
    params: { connector: card1-HDMI-A-1 }
analysis:
  questions:
    - Which modes does the monitor advertise?
```

| Field | Rule |
|---|---|
| `diagnostic.id` | `[a-z0-9][a-z0-9-]{0,62}`. It becomes part of a directory name, so the check has to cover the whole string. In .NET `$` also matches before a final line break, so use `\z` |
| `collect[]` | 1 to 10 steps, run in this order. A tool can be in more than one step, also with the same parameters. Two identical steps are accepted, and each one stays a step of its own |
| `collect[].tool` | an id from the registry. One unknown id rejects the whole plan. The contract gives an id no maximum length, so only the limit of 4096 characters for a scalar applies. A test limits the ids in the registry to 64 characters |
| `collect[].params` | checked against the parameter record of that capability. A capability without parameters accepts an empty mapping, `params: {}`, and refuses every field |
| `collect[].optional` | a failure of this step does not make the session `partial` |
| `analysis.questions` | 1 to 10, if `analysis` is there. They go into the report as text, and to the model as untrusted text |

There is no field for the model, limits, sensitivity, redaction, output format or output path. The example in the brief has some of them and is refused.

## Output of validate

With `--json`, `validate` prints one object on one line. For an accepted plan it goes to stdout. This plan has one step:

```yaml
version: 1
diagnostic: { id: one-connector, description: b }
collect:
  - { tool: graphics.edid, params: { connector: card1-HDMI-A-1 }, optional: true }
```

The program prints this line for it:

```json
{"plan":"one-connector","steps":[{"tool":"graphics.edid","optional":true,"version":1,"class":"native","sensitivity":"personal","reads":["/sys/class/drm/card*-*/edid"],"params":{"connector":"card1-HDMI-A-1"},"limits":{"timeout_ms":30000,"stdout_limit_bytes":1048576,"memory_limit_bytes":33554432,"tasks_limit":0}}],"tools_checked":true,"sensitivity":"personal"}
```

| Field | Holds |
|---|---|
| `plan` | `diagnostic.id` of the plan |
| `steps[]` | one entry for each step, in the order of the plan |
| `steps[].tool` | the id of the capability |
| `steps[].optional` | `optional` of the step, `false` if the plan does not have it |
| `steps[].version` | the version of the capability. The reply itself has no version |
| `steps[].class` | `native`, `sandboxed` or `host` |
| `steps[].sensitivity` | `low`, `personal` or `secret_prone` |
| `steps[].reads` | the path patterns of a native capability |
| `steps[].params` | the checked parameters. A parameter that the plan does not give is not there, so the object can be `{}` |
| `steps[].limits` | the limits that count for this step: those of the capability, and never above the global limits |
| `limits.timeout_ms` | time, in milliseconds |
| `limits.stdout_limit_bytes` | output, in bytes. For a native capability it is what the step can read |
| `limits.memory_limit_bytes` | memory, in bytes |
| `limits.tasks_limit` | number of processes that the step can start. A native step starts none, so it is 0 |
| `tools_checked` | the tools were compared with the registry. An accepted plan always has `true` |
| `sensitivity` | the highest `sensitivity` of the steps |

The limits are [starting values](overview.md#budgets).

For an error the object goes to stderr, with the [codes of a refused document](#error-codes) or the [codes of a plan file](cli.md#exit-codes):

```json
{"error":{"code":"plan.unknown_capability","message":"The capability \u0027graphics.hdmi\u0027 is unknown. Known capabilities: system.kernel, graphics.drm_connectors, graphics.edid.","line":4,"column":11}}
```

An error about a file has no place in a document, so it has no `line` and no `column`. The text of the program is for a person, and it can change at any time. The object is for a program.

## Output of collectors

With `--json`, `collectors list` prints one object on one line, with the capabilities in the order of the registry:

```json
{"collectors":[{"id":"system.kernel","version":1,"class":"native","sensitivity":"personal","summary":"Shows which kernel and which distribution release run, the kernel command line, and if the kernel is tainted."},{"id":"graphics.drm_connectors","version":1,"class":"native","sensitivity":"low","summary":"Shows which display connectors exist, which of them are connected and enabled, and which modes the kernel offers there."},{"id":"graphics.edid","version":1,"class":"native","sensitivity":"personal","summary":"Shows what each connected monitor says about itself: its name, its preferred mode and the modes that it supports."}]}
```

`collectors show graphics.edid --json` prints the whole [descriptor](#capability-descriptor):

```json
{"id":"graphics.edid","version":1,"class":"native","summary":"Shows what each connected monitor says about itself: its name, its preferred mode and the modes that it supports.","sensitivity":"personal","sensitivity_reason":"The EDID can hold the serial number of the monitor.","reads":["/sys/class/drm/card*-*/edid"],"params":[{"name":"connector","required":false,"description":"Read only this connector, for example card1-HDMI-A-1. Without it, all connectors are read.","pattern":"^card[0-9]{1,3}-[A-Za-z][A-Za-z-]{0,30}-[0-9]{1,3}\\z"}],"limits":{"timeout_ms":30000,"stdout_limit_bytes":1048576,"memory_limit_bytes":33554432,"tasks_limit":0}}
```

| Field | Holds |
|---|---|
| `id`, `version`, `class`, `summary`, `sensitivity` | as in the [descriptor](#capability-descriptor). `collectors list` has only these. `version` is the version of the capability, and the reply itself has no version |
| `sensitivity_reason` | why the capability has this sensitivity |
| `reads` | native: the path patterns. It is not there for a capability that runs a program |
| `argv` | sandboxed and host: the program and its fixed arguments. It is not there for a native capability |
| `params[]` | one entry for each parameter: `name`, `required`, `description` and `pattern`. A `description` or `pattern` that a parameter does not have is not there. Without parameters the list is empty |
| `limits` | as in the [output of validate](#output-of-validate) |

An unknown ID is [wrong usage](cli.md#exit-codes), with the code `capability.unknown`:

```json
{"error":{"code":"capability.unknown","message":"The capability \u0027graphics.hdmi\u0027 is unknown. Known capabilities: system.kernel, graphics.drm_connectors, graphics.edid."}}
```

## Capability descriptor

Compiled in, printed by `collectors show`. It is the only source for the registry, the documentation for Claude and the tests.

| Field | Meaning |
|---|---|
| `id`, `version` | the version changes when facts change their meaning |
| `class` | `native`, `sandboxed` or `host` |
| `summary` | one sentence: what it answers |
| `sensitivity` | `low`, `personal` or `secret_prone`, with the reason |
| `reads` | native: path patterns that the reader allows |
| `argv` | sandboxed and host: the absolute program and its fixed arguments. A parameter may fill one whole argument, never a part of one |
| `binds` | sandboxed and host: fixed template of the binds. It comes with M3, and the descriptor does not have it yet |
| `params` | record with limits |
| `timeout`, `stdout_limit`, `memory_limit`, `tasks_limit` | at most the global limits |

### Request and result

All three classes take the same request and give the same result, as C# types that do not know how the work was done ([ADR-0034](../ADR/0034-ADR_protocol_semantics_transport_separation.md)). For `native` this is a call, for the others an argument list and stdout. No collector uses a socket. If an adapter ever needs one, a connection is still no permission. The types exist, and the first collectors use them with slice 1.3 of M1.

| Request | Result |
|---|---|
| capability id and version, checked parameters | `status`, warnings |
| limits: time, bytes, memory, processes | artifacts, `truncated`, duration, exit code |
| cancellation, root of the host | origin, version of the program that ran |

The evidence record is the stored form of the result.

## Evidence record

One per executed step, see [the sample](../../examples/evidence-record.json).

- `status` is `ok`, `unavailable` (the source does not exist here), `denied` (no permission), `timeout` or `failed`. Each has a warning that a person can act on.
- `origin` is `live`, `host_root` (read below `--host-root`) or `operator` (a file the operator supplied). Only `live` describes the running system, and the report says so when it is something else.
- `truncated: true` means that a limit cut the artifact. Parsers mark facts from such an artifact as incomplete.

## Facts and findings

Facts are defined per capability. For M1:

```json
{ "release": "7.0.0-56-generic", "os_id": "ubuntu", "os_version_id": "26.04", "tainted": 0, "cmdline": ["quiet", "splash"] }
```
```json
{ "connectors": [ { "name": "card1-HDMI-A-1", "type": "HDMI-A", "status": "connected", "enabled": true, "modes": ["1920x1080", "1280x720"] } ] }
```
```json
{ "displays": [ { "connector": "card1-HDMI-A-1", "checksum_ok": true, "undecoded_blocks": 0, "manufacturer": "ABC", "name": "EXAMPLE 27", "serial": "123456",
  "preferred": { "width": 3840, "height": 2160, "refresh_hz": 60, "pixel_clock_khz": 594000 },
  "modes": [ { "width": 3840, "height": 2160, "refresh_hz": 30, "source": "hdmi_vic" } ], "max_tmds_mhz": 300 } ] }
```

A finding is `{ "id": "F001", "rule": "display.mode_filtered", "statement": "…", "evidence": ["E002", "E003"] }`. The first rules:

| Rule | When | Says |
|---|---|---|
| `display.none_connected` | no external connector reports `connected` | the kernel sees no display: cable, input, dock |
| `display.edid_unreadable` | connected, but the EDID is empty or its checksum is wrong | the modes are guesses of the driver |
| `display.mode_offered` | the largest mode of the EDID is in the connector's list | the kernel offers it, so the desktop setting decides |
| `display.mode_filtered` | the largest mode of the EDID is missing from the list | port, link or driver drop it |
| `display.mode_not_advertised` | the EDID ends at a smaller mode, and every block was decoded | monitor input setting, adapter, switch or dock |
| `cannot_tell` | a value that a rule needs is null, or a block was not decoded | which value is missing |

## Report

Markdown, built only from stored data, so that it can be rebuilt byte for byte. Times come from the session, never from the clock. Order: banner, session, findings, evidence by step, not collected, model hypotheses if any, integrity.

- The first line says that the report is unreviewed and contains raw local data.
- Text from outside (names, log lines) is cleaned of control and bidi characters, cut, and put into a fence that is longer than any run of backticks in it. A monitor name or a log line must not be able to end its quote or to look like a heading: the reader may be another model.
- Every finding and every hypothesis links to its evidence. Hypotheses stand in a section of their own.

## Model input and output

From M4 on. The input is a fixed template with findings and facts, at most 3000 tokens. The output has to match [`model-analysis.v1`](../../schemas/model-analysis.v1.schema.json):

- up to three `hypotheses`, each with a confidence and at least one evidence id,
- up to two `requests` for registered capabilities: shown as suggestions in M4, checked by policy and run in M5,
- up to three `missing` items.

For each run the core narrows `tool` and `evidence` to the ids that are allowed and exist, and gives the narrowed schema to llama.cpp. It still checks the answer itself, because the text can be cut off and the constraint is no proof. An answer that fails the check becomes "analysis unavailable" in the report, nothing else.

## Change set (draft for M7)

This contract is not frozen. Each operation has one place in the image repository, so the build export (M8) is a translation and not a guess.

```yaml
version: 1
change:
  id: drm-option
  description: Set one option of the graphics driver.
  session: 20261230T101502Z-hdmi-resolution-7f3a
operations:
  - write_file: { path: /etc/modprobe.d/90-example.conf, mode: "0644", content: "options example value=1\n" }
validate:
  - tool: graphics.driver
```

| Operation | Place in the image repository | Touches `/boot` |
|---|---|---|
| `write_file` below `/etc` | `overlay/etc/…` | no |
| `remove_file` below `/etc` | a command in `yip/90-finalize.yaml` | no |
| `enable_unit`, `disable_unit` | the `systemctl` line in `yip/90-finalize.yaml` | no |
| `install_package` | `packages/NN-*.list` | only kernel and boot packages |
| `dconf_default` | `overlay/etc/dconf/db/local.d/` | no |
| `kernel_parameter` | `overlay/etc/default/grub.d/NN-*.cfg` | yes, through `update-grub` |
