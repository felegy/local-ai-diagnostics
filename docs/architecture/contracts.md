# Contracts

Documents that cross a trust boundary. The schemas are in [`schemas/`](../../schemas), valid samples in [`examples/`](../../examples). Reasons are in ADR-0040, ADR-0041 and ADR-0042.

## Rules for all documents

- Field names are `snake_case`. Every document starts with `version`, an integer.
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

Line and column start at 1. A character is a Unicode code point. The position is the start of the value that is wrong. For an unknown, duplicate or invalid key it is the start of the key. For a missing field it is the start of the mapping that needs it. For `plan.syntax` it is the place where the parser stops. This can be inside a value or after the mistake. If the file is too large or empty, it is line 1, column 1.

If a document has several errors, the program reports only one. It looks at the size first, then at the characters, then at the YAML profile, and then at the contract. In each of these steps it reports the first error in the file. The contract has two exceptions: a wrong version comes before all other errors, and a missing field comes after the errors in the fields of the same mapping.

## Plan

```yaml
version: 1
diagnostic:
  id: hdmi-resolution
  description: Find out whether the monitor, the link or the desktop limits the resolution.
collect:
  - tool: system.kernel
  - tool: graphics.drm_connectors
  - tool: graphics.edid
    params: { connector: card1-HDMI-A-1 }
  - tool: graphics.driver
    optional: true
analysis:
  questions:
    - Which modes does the monitor advertise?
```

| Field | Rule |
|---|---|
| `diagnostic.id` | `[a-z0-9][a-z0-9-]{0,62}`. It becomes part of a directory name, so the check has to cover the whole string. In .NET `$` also matches before a final line break, so use `\z` |
| `collect[]` | 1 to 10 steps, run in this order. A step may repeat with other parameters |
| `collect[].tool` | an id from the registry. One unknown id rejects the whole plan |
| `collect[].params` | checked against the parameter record of that capability |
| `collect[].optional` | a failure of this step does not make the session `partial` |
| `analysis.questions` | 1 to 10, if `analysis` is there. They go into the report as text, and to the model as untrusted text |

There is no field for the model, limits, sensitivity, redaction, output format or output path. The example in the brief has some of them and is refused.

## Output of validate

With `--json`, `validate` prints one object on one line. For an accepted plan it goes to stdout:

```json
{"plan":"hdmi-resolution","steps":[{"tool":"system.kernel","optional":false}],"tools_checked":false}
```

| Field | Holds |
|---|---|
| `plan` | `diagnostic.id` of the plan |
| `steps[]` | `tool` and `optional` of each step, in the order of the plan |
| `tools_checked` | if the tools were compared with the registry. It is `false` until slice 1.2 of M1 |

For an error it goes to stderr, with the [codes of a refused document](#error-codes) or the [codes of a plan file](cli.md#exit-codes):

```json
{"error":{"code":"plan.duplicate_key","message":"…","line":7,"column":1}}
{"error":{"code":"file.not_found","message":"…"}}
```

The text of the program is for a person, and it can change at any time. The object is for a program.

## Capability descriptor

Compiled in, printed by `collectors show`. It is the only source for the registry, the documentation for Claude and the tests.

| Field | Meaning |
|---|---|
| `id`, `version` | the version changes when facts change their meaning |
| `class` | `native`, `sandboxed` or `host` |
| `summary` | one sentence: what it answers |
| `sensitivity` | `low`, `personal` or `secret_prone`, with the reason |
| `reads` | native: path patterns that the reader allows |
| `argv`, `binds` | sandboxed and host: fixed template. A parameter may fill one whole argument, never a part of one |
| `params` | record with limits |
| `timeout`, `stdout_limit`, `memory_limit`, `tasks_limit` | at most the global limits |

### Request and result

All three classes take the same request and give the same result, as C# types that do not know how the work was done ([ADR-0034](../ADR/0034-ADR_protocol_semantics_transport_separation.md)). For `native` this is a call, for the others an argument list and stdout. No collector uses a socket. If an adapter ever needs one, a connection is still no permission.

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

From M4 on. The input is a fixed template with findings and facts, at most 3000 tokens. Foreign text enters the template only as JSON strings, and every `<` in them is written as `\u003c`, so that it cannot form a control token of the model ([T4](../security/threat-model.md)). The output has to match [`model-analysis.v1`](../../schemas/model-analysis.v1.schema.json):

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
