#!/usr/bin/env bash
# Integration test of the published local-agent binary (level L2 in docs/roadmap.md).
#
#   tests/integration.sh BINARY [COMMIT]
#
# COMMIT is the commit that --version must name. CI passes it.
# It needs this checkout for the expected help text, the documented glibc, the example plan and the corpus of plans, but not
# a build of it.
# It needs bash, coreutils, grep, sed, readelf, strace 5.11 or newer, bwrap and python3 (to make a socket), on Linux x86-64 with
# cgroup v2 and /dev/full. Do not run it as root: root may read a file without the right to read it.
# Exit code 0: all checks passed. 1: a check failed. 2: the test cannot run.
# The PASS/FAIL helpers and the glibc check are adapted from sysmon-mcp, see docs/licences.md.
set -euo pipefail
export LC_ALL=C

cannot_run() { printf 'integration.sh: %s\n' "$1" >&2; exit 2; }

(($# == 1 || $# == 2)) || cannot_run "usage: integration.sh BINARY [COMMIT]"
[[ -f $1 && -x $1 ]] || cannot_run "binary not found or not executable: $1"
# An empty COMMIT is refused, so that an unset variable in CI cannot switch the comparison off.
if (($# == 2)) && [[ ! $2 =~ ^([0-9a-f]{40}|[0-9a-f]{64})$ ]]; then
  cannot_run "COMMIT is not 40 or 64 lowercase hex digits: '$2'"
fi
for tool in bwrap cat chmod cmp cp dirname env grep head ln mkdir mkfifo mktemp mv python3 readelf realpath rm sed sha256sum sleep sort \
  stat strace tail timeout tr truncate uname; do
  command -v "$tool" >/dev/null || cannot_run "$tool is required"
done
[[ $(uname -m) == x86_64 ]] || cannot_run "only x86-64 is supported"
((EUID != 0)) || cannot_run "do not run it as root"

BIN=$(realpath -- "$1")
COMMIT=${2:-}
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
HELP=$ROOT/tests/LocalAgent.Tests/fixtures/help.txt
[[ -f $HELP ]] || cannot_run "expected help text not found: $HELP"
# The documented glibc is the one of the target. It stays in one place, the host facts.
FACTS=$ROOT/docs/host-facts.md
[[ -f $FACTS ]] || cannot_run "host facts not found: $FACTS"
DOCUMENTED=$(sed -nE 's/^\| glibc \| ([0-9]+\.[0-9]+)([^0-9].*)?\|$/\1/p' "$FACTS")
[[ $DOCUMENTED =~ ^[0-9]+\.[0-9]+$ ]] || cannot_run "no single glibc version in $FACTS"
PLANS=$ROOT/tests/LocalAgent.Tests/fixtures/plans
EXAMPLE=$ROOT/examples/hdmi-resolution.yaml
[[ -f $PLANS/refused.tsv && -f $PLANS/unresolved.tsv && -d $PLANS/accepted && -f $EXAMPLE ]] || cannot_run "the corpus of plans or the example is missing"
# Full paths, because the runs below have no PATH.
STRACE=$(command -v strace)
BWRAP=$(command -v bwrap)

TMP=$(mktemp -d)
trap 'rm -rf -- "$TMP"' EXIT

PASS=0
FAIL=0
ok()  { PASS=$((PASS + 1)); printf 'PASS  %s\n' "$1"; }
bad() {
  FAIL=$((FAIL + 1))
  printf 'FAIL  %s\n' "$1"
  local detail
  for detail in "${@:2}"; do printf '        %s\n' "${detail:0:600}"; done
}

# Output of the program is foreign text. Show it without control characters.
shown() { head -c 300 -- "$1" | cat -v | tr '\n' ' '; }

# The program gets an empty environment, so that DOTNET_* or TERM of the caller cannot change a result.
CLEAN=(timeout 20 env -i LC_ALL=C)

# Every case starts with empty files, also a case that closes a stream.
reset_streams() { : >"$TMP/out"; : >"$TMP/err"; RC=0; }
run() { reset_streams; "${CLEAN[@]}" "$BIN" "$@" </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?; }

# expect NAME CODE STDOUT_FILE STDERR_FILE: compares the last run byte for byte.
expect() {
  local name=$1 code=$2 out=$3 err=$4
  local -a why=()
  [[ $RC == "$code" ]] || why+=("exit code $RC, want $code")
  cmp -s -- "$out" "$TMP/out" || why+=("stdout is: '$(shown "$TMP/out")', want: '$(shown "$out")'")
  cmp -s -- "$err" "$TMP/err" || why+=("stderr is: '$(shown "$TMP/err")', want: '$(shown "$err")'")
  if ((${#why[@]} == 0)); then ok "$name"; else bad "$name" "${why[@]}"; fi
}

: >"$TMP/empty"
printf 'local-agent: cannot write the output.\n' >"$TMP/cannot-write"

# --- 1. What is tested ------------------------------------------------------------------------------------------------
printf 'sha256 %s  %s\n' "$(sha256sum <"$BIN" | sed 's/ .*//')" "$BIN"

# --- 2. Version -------------------------------------------------------------------------------------------------------
run --version
cp -- "$TMP/out" "$TMP/version"
line=$(head -n 1 -- "$TMP/version" | tr -d '\0')
form='^local-agent [0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?\+([0-9a-f]{40}|[0-9a-f]{64})$'
if [[ $RC == 0 && ! -s $TMP/err && $line =~ $form ]] && printf '%s\n' "$line" | cmp -s - "$TMP/version"; then
  ok "--version has the version and the commit: $line"
else
  bad "--version has the version and the commit" "exit code $RC" "stdout: '$(shown "$TMP/version")'" "stderr: '$(shown "$TMP/err")'"
fi
if [[ -n $COMMIT ]]; then
  if [[ $line == *"+$COMMIT" ]]; then ok "--version names the expected commit"; else bad "--version names the expected commit" "want $COMMIT"; fi
fi

# --- 3. Help ----------------------------------------------------------------------------------------------------------
run --help
expect "--help is the expected text" 0 "$HELP" "$TMP/empty"

# --- 4. Wrong usage ---------------------------------------------------------------------------------------------------
refused() { # NAME EXPECTED_STDERR_FILE ARGS...
  local name=$1 want=$2
  shift 2
  run "$@"
  expect "$name ends with code 2 and a message" 2 "$TMP/empty" "$want"
}
{ printf 'local-agent: no arguments\n'; cat -- "$HELP"; } >"$TMP/no-arguments"
refused "no arguments" "$TMP/no-arguments"
printf "local-agent: unknown command 'frobnicate'. See 'local-agent --help'.\n" >"$TMP/unknown-command"
refused "an unknown command" "$TMP/unknown-command" frobnicate
printf "local-agent: unknown option '--frobnicate'. See 'local-agent --help'.\n" >"$TMP/unknown-option"
refused "an unknown option" "$TMP/unknown-option" --frobnicate
printf "local-agent: unexpected argument 'extra'. See 'local-agent --help'.\n" >"$TMP/extra-argument"
refused "an extra argument" "$TMP/extra-argument" --version extra

printf "local-agent: missing option '--plan'. See 'local-agent --help'.\n" >"$TMP/no-plan"
refused "validate without a plan" "$TMP/no-plan" validate
refused "validate --json without a plan, with a text message" "$TMP/no-plan" validate --json
printf "local-agent: missing value for option '--plan'. See 'local-agent --help'.\n" >"$TMP/no-value"
refused "--plan without a value" "$TMP/no-value" validate --plan
refused "--plan before another option" "$TMP/no-value" validate --plan --json
printf "local-agent: option given twice '--plan'. See 'local-agent --help'.\n" >"$TMP/twice"
refused "--plan twice" "$TMP/twice" validate --plan "$EXAMPLE" --plan "$EXAMPLE"
refused "an unknown option of validate, also with --json" "$TMP/unknown-option" validate --json --plan "$EXAMPLE" --frobnicate

# line_refused NAME MESSAGE ARGS...: a command line that the parser refuses with this message.
line_refused() {
  local name=$1
  printf "local-agent: %s. See 'local-agent --help'.\n" "$2" >"$TMP/line"
  shift 2
  refused "$name" "$TMP/line" "$@"
}
line_refused "collectors alone" "missing command after 'collectors'" collectors
line_refused "collectors with an unknown word" "unknown command 'collectors unknown'" collectors unknown
line_refused "collectors show without an ID" "missing argument 'ID'" collectors show
line_refused "collectors show --json without an ID" "missing argument 'ID'" collectors show --json
line_refused "collectors show with two IDs" "unexpected argument 'graphics.edid'" collectors show system.kernel graphics.edid
line_refused "collectors list with an argument" "unexpected argument 'system.kernel'" collectors list system.kernel
line_refused "collectors show with an ID that starts with a dash" "unknown option '-x'" collectors show -x
line_refused "two words in one argument" "unknown command 'collectors list'" 'collectors list'

# --- 5. validate -------------------------------------------------------------------------------------------------------
# The names in the messages are relative, so that a long TMPDIR does not cut them.
cd "$TMP"

# What the published binary says about each capability. It is written out, so that a changed descriptor is seen here too.
limits_text='timeout 30000 ms, stdout_limit 1048576 bytes, memory_limit 33554432 bytes, tasks_limit 0'
limits_json='{"timeout_ms":30000,"stdout_limit_bytes":1048576,"memory_limit_bytes":33554432,"tasks_limit":0}'
kernel_why='The kernel command line can hold the UUIDs of LUKS volumes and file systems.'
drm_why='It has only names, states and modes of connectors.'
edid_why='The EDID can hold the serial number of the monitor.'
kernel_reads=(/proc/sys/kernel/osrelease /proc/sys/kernel/tainted /etc/os-release /proc/cmdline)
drm_reads=('/sys/class/drm/card*-*/status' '/sys/class/drm/card*-*/enabled' '/sys/class/drm/card*-*/modes')
edid_reads=('/sys/class/drm/card*-*/edid')

# step_text NUMBER TOOL SENSITIVITY REASON PARAMETERS READ...
step_text() {
  printf '  %s. %s\n     version: 1\n     class: native\n     sensitivity: %s. %s\n     parameters: %s\n     reads:\n' \
    "$1" "$2" "$3" "$4" "$5"
  printf '       %s\n' "${@:6}"
  printf '     limits: %s\n' "$limits_text"
}
# step_json TOOL OPTIONAL SENSITIVITY PARAMS READ...: without a line break.
step_json() {
  local reads
  printf -v reads '"%s",' "${@:5}"
  printf '{"tool":"%s","optional":%s,"version":1,"class":"native","sensitivity":"%s","reads":[%s],"params":%s,"limits":%s}' \
    "$1" "$2" "$3" "${reads%,}" "$4" "$limits_json"
}

run validate --plan "$EXAMPLE"
{
  printf "Plan 'hdmi-resolution' is resolved. Nothing was collected.\nSteps:\n"
  step_text 1 system.kernel personal "$kernel_why" none "${kernel_reads[@]}"
  step_text 2 graphics.drm_connectors low "$drm_why" none "${drm_reads[@]}"
  step_text 3 graphics.edid personal "$edid_why" none "${edid_reads[@]}"
  printf 'Highest sensitivity: personal\n'
} >"$TMP/example-text"
expect "validate shows what the example plan would run" 0 "$TMP/example-text" "$TMP/empty"
run validate --plan "$EXAMPLE" --json
printf '{"plan":"hdmi-resolution","steps":[%s,%s,%s],"tools_checked":true,"sensitivity":"personal"}\n' \
  "$(step_json system.kernel false personal '{}' "${kernel_reads[@]}")" \
  "$(step_json graphics.drm_connectors false low '{}' "${drm_reads[@]}")" \
  "$(step_json graphics.edid false personal '{}' "${edid_reads[@]}")" >"$TMP/example-json"
expect "validate --json shows what the example plan would run" 0 "$TMP/example-json" "$TMP/empty"

# A parameter, an optional step and a plan that is only low.
printf 'version: 1\ndiagnostic: { id: one-connector, description: b }\ncollect:\n%s\n' \
  '  - { tool: graphics.edid, params: { connector: card1-HDMI-A-1 }, optional: true }' >"$TMP/one-connector.yaml"
{
  printf "Plan 'one-connector' is resolved. Nothing was collected.\nSteps:\n"
  step_text 1 'graphics.edid (optional)' personal "$edid_why" connector=card1-HDMI-A-1 "${edid_reads[@]}"
  printf 'Highest sensitivity: personal\n'
} >"$TMP/want"
run validate --plan "$TMP/one-connector.yaml"
expect "validate shows the parameters and that a step is optional" 0 "$TMP/want" "$TMP/empty"
printf '{"plan":"one-connector","steps":[%s],"tools_checked":true,"sensitivity":"personal"}\n' \
  "$(step_json graphics.edid true personal '{"connector":"card1-HDMI-A-1"}' "${edid_reads[@]}")" >"$TMP/want"
run validate --plan "$TMP/one-connector.yaml" --json
expect "validate --json shows the parameters and that a step is optional" 0 "$TMP/want" "$TMP/empty"
printf 'version: 1\ndiagnostic: { id: a, description: b }\ncollect:\n  - tool: graphics.drm_connectors\n' >"$TMP/low.yaml"
printf '{"plan":"a","steps":[%s],"tools_checked":true,"sensitivity":"low"}\n' \
  "$(step_json graphics.drm_connectors false low '{}' "${drm_reads[@]}")" >"$TMP/want"
run validate --plan "$TMP/low.yaml" --json
expect "the highest sensitivity of a plan without private data is low" 0 "$TMP/want" "$TMP/empty"

# The corpus. The unit tests run the same files against the JIT build, so this shows that both give the same verdicts.
# one_line FILE PATTERN: the file is one line that matches.
one_line() { [[ $(grep -c '' "$1") == 1 && $(<"$1") =~ $2 ]]; }
step='\{"tool":"[a-z][a-z0-9]*\.[a-z][a-z0-9_]*","optional":(true|false),"version":[0-9]+,"class":"native",'
step+='"sensitivity":"(low|personal|secret_prone)","reads":\[[^]]+\],"params":\{[^}]*\},"limits":\{[^}]+\}\}'
reply="^\{\"plan\":\"[a-z0-9][a-z0-9-]*\",\"steps\":\[$step(,$step)*\],\"tools_checked\":true,\"sensitivity\":\"(low|personal|secret_prone)\"\}\$"

# The accepted plans have a valid form. The registry still refuses many of them. What each one must give comes from the file,
# never from the output of the program:
#   - a tool that is not in the registry: plan.unknown_capability
#   - parameters for a capability that has none: plan.unknown_field. A script cannot read YAML, so these files are named. The
#     message must name the params of a step. The contract reader has the same code, but it never looks into the params, so this
#     shows that the registry step refused the plan.
#   - else the plan resolves.
registry=' system.kernel graphics.drm_connectors graphics.edid '
unknown_params=' depth-7.yaml depth-8.yaml flow-separators.yaml flow.yaml nodes-1999.yaml nodes-2000.yaml params-keys.yaml '
unknown_params+='scalar-4095.yaml scalar-4096-emoji.yaml scalar-4096.yaml types.yaml '
# A quote as JSON writes it, in a pattern.
quote='\\u0027'
why=()
resolved=0 unknown=0 fields=0
for file in "$PLANS"/accepted/*; do
  name=${file##*/}
  # The key "tool" can be quoted, and one file writes it with an escape.
  tools=$(grep -oE "(tool|\\\\x74ool)[\"']?: *[\"']?[a-z][a-z0-9]*\.[a-z][a-z0-9_]*" "$file" | grep -oE '[a-z0-9]+\.[a-z0-9_]+$' || true)
  [[ -n $tools ]] || why+=("$name: the script finds no tool in it")
  want=0
  for tool in $tools; do
    [[ $registry == *" $tool "* ]] || want=plan.unknown_capability
  done
  [[ $want != 0 || $unknown_params != *" $name "* ]] || want=plan.unknown_field
  run validate --plan "$file" --json
  case $want in
    0)
      resolved=$((resolved + 1))
      [[ $RC == 0 && ! -s $TMP/err ]] && one_line "$TMP/out" "$reply" ||
        why+=("$name: want exit code 0, got $RC, stdout: '$(shown "$TMP/out")', stderr: '$(shown "$TMP/err")'")
      ;;
    *)
      if [[ $want == plan.unknown_field ]]; then fields=$((fields + 1)); else unknown=$((unknown + 1)); fi
      message='[^"]+'
      [[ $want != plan.unknown_field ]] || message="[^\"]+ is unknown in $quote"'collect\[[0-9]+\]\.params'"$quote\\."
      pattern="^\{\"error\":\{\"code\":\"${want//./\\.}\",\"message\":\"$message\",\"line\":[0-9]+,\"column\":[0-9]+\}\}\$"
      [[ $RC == 3 && ! -s $TMP/out ]] && one_line "$TMP/err" "$pattern" ||
        why+=("$name: want $want, got exit code $RC, stdout: '$(shown "$TMP/out")', stderr: '$(shown "$TMP/err")'")
      ;;
  esac
done
name="accepted plans of the corpus: $resolved resolve, $unknown have an unknown capability, $fields unknown parameters"
if ((resolved > 0 && unknown > 0 && fields > 0 && ${#why[@]} == 0)); then ok "$name"; else bad "$name" "${why[@]}"; fi

# table TSV DIRECTORY NAME: each file of the table gives its code, line and column.
table() {
  local file code line column want count=0
  local -a why=()
  while IFS=$'\t' read -r file code line column; do
    [[ -n $file && $file != \#* ]] || continue
    count=$((count + 1))
    run validate --plan "$PLANS/$2/$file" --json
    want="^\{\"error\":\{\"code\":\"${code//./\\.}\",\"message\":\"[^\"]+\",\"line\":$line,\"column\":$column\}\}\$"
    [[ $RC == 3 && ! -s $TMP/out ]] && one_line "$TMP/err" "$want" ||
      why+=("$file: want $code at $line:$column, got exit code $RC, stdout: '$(shown "$TMP/out")', stderr: '$(shown "$TMP/err")'")
  done <"$1"
  local name="all $count $3 have their code, line and column"
  if ((count > 0 && ${#why[@]} == 0)); then ok "$name"; else bad "$name" "${why[@]}"; fi
}
table "$PLANS/refused.tsv" refused "refused plans of the corpus"
# Among them: a tool that is made from the name of a command, an option or a handler and has the form of an id. It is an unknown
# capability. A real name such as validate or --plan does not have that form, so it is plan.pattern. The unit tests try
# the real names. None of them is ever accepted (ADR-0035).
table "$PLANS/unresolved.tsv" unresolved "plans that the registry refuses"

# A refused plan in text form.
printf "local-agent: plan.duplicate_key at line 7, column 1: The key 'version' occurs twice.\n" >"$TMP/duplicate-text"
run validate --plan "$PLANS/refused/duplicate-key.yaml"
expect "a refused plan has its code, line and column in the text" 3 "$TMP/empty" "$TMP/duplicate-text"

# file_case NAME PATH EXIT CODE MESSAGE [JSON_MESSAGE]: a file that gives an error without a place, in both forms. JSON
# writes a quote and a plus as \u0027 and \u002B. JSON_MESSAGE is for a message with other characters that it escapes.
file_case() {
  local name=$1 path=$2 exit=$3 code=$4 message=$5 json=${6:-}
  if [[ -z $json ]]; then
    json=${message//\'/\\u0027}
    json=${json//+/\\u002B}
  fi
  printf 'local-agent: %s: %s\n' "$code" "$message" >"$TMP/want"
  run validate --plan "$path"
  expect "$name" "$exit" "$TMP/empty" "$TMP/want"
  printf '{"error":{"code":"%s","message":"%s"}}\n' "$code" "$json" >"$TMP/want"
  run validate --plan "$path" --json
  expect "$name, --json" "$exit" "$TMP/empty" "$TMP/want"
}

cp -- "$EXAMPLE" plan.yaml
mkdir a-directory
mkfifo a-fifo
python3 -I -c 'import socket; socket.socket(socket.AF_UNIX).bind("a-socket")'
cp -- "$EXAMPLE" no-right
chmod 000 no-right
ln -s plan.yaml link-to-plan
ln -s a-fifo link-to-fifo
ln -s nothing dangling

for path in nothing dangling; do
  file_case "a missing file: $path" "$path" 2 file.not_found "The file '$path' does not exist."
done
for path in a-directory a-fifo a-socket link-to-fifo /dev/zero /dev/null /dev/urandom; do
  file_case "not a regular file: $path" "$path" 2 file.not_regular "'$path' is not a regular file."
done
file_case "no right to read" no-right 2 file.unreadable "The file 'no-right' cannot be read. Permission is denied."
file_case "an error during the read" /proc/self/mem 2 file.unreadable "The file '/proc/self/mem' cannot be read."
unusable="cannot be used. It is empty, or it has a NUL character, the character U+FFFD or bytes that are not UTF-8. Rename the file."
file_case "an empty path" '' 2 file.unreadable "The path '' $unusable"
cp -- "$EXAMPLE" $'x\xff'
# A backslash of the message is doubled in JSON.
file_case "a name that is not UTF-8" $'x\xff' 2 file.unreadable "The path 'x\ufffd' $unusable" \
  "The path \\u0027x\\\\ufffd\\u0027 ${unusable/+/\\u002B}"

# A long path is cut in the middle, so that the name of the file stays.
long=/nothing/$(printf 'd%.0s' {1..100})/hdmi-resolution.yaml
file_case "a missing file with a long path" "$long" 2 file.not_found \
  "The file '/nothing/$(printf 'd%.0s' {1..15})...$(printf 'd%.0s' {1..19})/hdmi-resolution.yaml' does not exist."

# A line break, a terminal escape and a quote in a name. None of them reaches the output.
hostile=$'a\nb\e[2J\''
file_case "a missing file with a hostile name" "$hostile" 2 file.not_found "The file 'a\u000ab\u001b[2J\u0027' does not exist." \
  'The file \u0027a\\u000ab\\u001b[2J\\u0027\u0027 does not exist.'
cp -- "$EXAMPLE" "$hostile"
run validate --plan "$hostile"
expect "a file with a hostile name is read" 0 "$TMP/example-text" "$TMP/empty"
run validate --plan link-to-plan
expect "a link to a regular file is followed" 0 "$TMP/example-text" "$TMP/empty"

# The limit of 65536 bytes. A file of 10 GiB without data on the disk stands for a file without end.
for file in "$PLANS/accepted/size-64k.yaml" "$PLANS/refused/size-64k-plus-1.yaml"; do
  [[ $(stat -c %s -- "$file") -ge 65536 ]] || bad "the files at the limit" "$file is too small"
done
run validate --plan "$PLANS/accepted/size-64k.yaml"
if [[ $(stat -c %s -- "$PLANS/accepted/size-64k.yaml") == 65536 && $RC == 0 && ! -s $TMP/err ]]; then
  ok "a file of 65536 bytes is accepted"
else
  bad "a file of 65536 bytes is accepted" "exit code $RC" "stderr: '$(shown "$TMP/err")'"
fi
printf 'local-agent: plan.too_large at line 1, column 1: The file is larger than 65536 bytes.\n' >"$TMP/too-large"
[[ $(stat -c %s -- "$PLANS/refused/size-64k-plus-1.yaml") == 65537 ]] || bad "the file above the limit" "it has not 65537 bytes"
run validate --plan "$PLANS/refused/size-64k-plus-1.yaml"
expect "a file of 65537 bytes is refused" 3 "$TMP/empty" "$TMP/too-large"
truncate -s 10G endless
run validate --plan endless
expect "a file of 10 GiB is refused" 3 "$TMP/empty" "$TMP/too-large"
cd "$ROOT"

# --- 5b. collectors ----------------------------------------------------------------------------------------------------
kernel_summary='Shows which kernel and which distribution release run, the kernel command line, and if the kernel is tainted.'
drm_summary='Shows which display connectors exist, which of them are connected and enabled, and which modes the kernel offers there.'
edid_summary='Shows what each connected monitor says about itself: its name, its preferred mode and the modes that it supports.'
printf '%-23s  %s  %-8s  %s\n' system.kernel native personal "$kernel_summary" graphics.drm_connectors native low "$drm_summary" \
  graphics.edid native personal "$edid_summary" >"$TMP/list-text"
run collectors list
expect "collectors list" 0 "$TMP/list-text" "$TMP/empty"
entry='{"id":"%s","version":1,"class":"native","sensitivity":"%s","summary":"%s"}'
# shellcheck disable=SC2059 # the format is the fixed text above
{
  printf '{"collectors":['
  printf "$entry," system.kernel personal "$kernel_summary"
  printf "$entry," graphics.drm_connectors low "$drm_summary"
  printf "$entry]}\n" graphics.edid personal "$edid_summary"
} >"$TMP/list-json"
run collectors list --json
expect "collectors list --json" 0 "$TMP/list-json" "$TMP/empty"

connector_help='Read only this connector, for example card1-HDMI-A-1. Without it, all connectors are read.'
connector_pattern='^card[0-9]{1,3}-[A-Za-z][A-Za-z-]{0,30}-[0-9]{1,3}\z'
{
  printf 'graphics.edid\n  version: 1\n  class: native\n  summary: %s\n  sensitivity: personal. %s\n' "$edid_summary" "$edid_why"
  printf '  reads:\n    %s\n  parameters:\n    connector (optional): %s\n' "${edid_reads[0]}" "$connector_help"
  printf '      pattern: %s\n  limits: %s\n' "$connector_pattern" "$limits_text"
} >"$TMP/show-text"
run collectors show graphics.edid
expect "collectors show" 0 "$TMP/show-text" "$TMP/empty"
{
  printf '{"id":"graphics.edid","version":1,"class":"native","summary":"%s","sensitivity":"personal",' "$edid_summary"
  printf '"sensitivity_reason":"%s","reads":["%s"],' "$edid_why" "${edid_reads[0]}"
  # In JSON, the backslash of the pattern is doubled.
  printf '"params":[{"name":"connector","required":false,"description":"%s","pattern":"%s"}],"limits":%s}\n' \
    "$connector_help" "${connector_pattern/\\/\\\\}" "$limits_json"
} >"$TMP/show-json"
run collectors show graphics.edid --json
expect "collectors show --json" 0 "$TMP/show-json" "$TMP/empty"

known='Known capabilities: system.kernel, graphics.drm_connectors, graphics.edid.'
# unknown_id NAME ID SHOWN JSON_SHOWN: the text of the ID as the message has it, and as JSON writes it.
unknown_id() {
  printf "local-agent: capability.unknown: The capability '%s' is unknown. %s\n" "$3" "$known" >"$TMP/want"
  run collectors show "$2"
  expect "$1" 2 "$TMP/empty" "$TMP/want"
  printf '{"error":{"code":"capability.unknown","message":"The capability \\u0027%s\\u0027 is unknown. %s"}}\n' \
    "$4" "$known" >"$TMP/want"
  run collectors show "$2" --json
  expect "$1, --json" 2 "$TMP/empty" "$TMP/want"
}
unknown_id "an unknown ID" graphics.hdmi graphics.hdmi graphics.hdmi
unknown_id "an empty ID" '' '' ''
unknown_id "an ID with control characters" $'a\e[2J\n' 'a\u001b[2J\u000a' 'a\\u001b[2J\\u000a'
long=$(printf 'x%.0s' {1..100})
unknown_id "a long ID is cut" "$long" "${long:0:64}..." "${long:0:64}..."

# --- 6. Streams -------------------------------------------------------------------------------------------------------
# A shell closes or redirects the streams as the last step before the program. timeout and env must not get them: the Rust
# coreutils of Ubuntu 26.04 open /dev/null on a closed standard descriptor, and the program would then see it as open.
# stream REDIRECTIONS ARGS...: runs the program with them.
stream() {
  local redirections=$1
  shift
  reset_streams
  "${CLEAN[@]}" "$BASH" -c "exec \"\$0\" \"\$@\" $redirections" "$BIN" "$@" </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
}

# The control: what the shell closed is closed for the next program.
reset_streams
# shellcheck disable=SC2016 # the shells expand this
"${CLEAN[@]}" "$BASH" -c 'exec /bin/sh -c "[ ! -e /proc/self/fd/0 ] && [ ! -e /proc/self/fd/1 ] && [ ! -e /proc/self/fd/2 ]" <&- >&- 2>&-' \
  </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
expect "a closed stream arrives closed at a control command" 0 "$TMP/empty" "$TMP/empty"

# All eight combinations of open and closed streams, for a run that writes to stdout and for one that writes to stderr.
# A closed stdout is a failed write with code 1. Wrong usage keeps code 2. A closed stream gets nothing, and an open one gets
# only its own text.
for closed in '' '<&-' '>&-' '2>&-' '<&- >&-' '<&- 2>&-' '>&- 2>&-' '<&- >&- 2>&-'; do
  code=0 out=$TMP/version err=$TMP/empty usage=$TMP/unknown-command
  if [[ $closed == *' >&-'* || $closed == '>&-'* ]]; then code=1 out=$TMP/empty err=$TMP/cannot-write; fi
  if [[ $closed == *'2>&-'* ]]; then err=$TMP/empty usage=$TMP/empty; fi
  stream "$closed" --version
  expect "closed: ${closed:-nothing}, --version" "$code" "$out" "$err"
  stream "$closed" frobnicate
  expect "closed: ${closed:-nothing}, wrong usage" 2 "$TMP/empty" "$usage"
done

# An error of validate keeps its code, also when its message cannot be written.
stream '>&-' validate --plan "$EXAMPLE"
expect "validate with stdout closed" 1 "$TMP/empty" "$TMP/cannot-write"
for redirections in '2>&-' '>&- 2>&-' '2>/dev/full'; do
  stream "$redirections" validate --plan "$PLANS/refused/duplicate-key.yaml"
  expect "a refused plan with $redirections" 3 "$TMP/empty" "$TMP/empty"
  stream "$redirections" validate --plan "$TMP/nothing"
  expect "a missing plan with $redirections" 2 "$TMP/empty" "$TMP/empty"
done

if [[ -c /dev/full ]]; then
  stream '>/dev/full' --version
  expect "stdout on /dev/full" 1 "$TMP/empty" "$TMP/cannot-write"
else
  bad "stdout on /dev/full" "/dev/full is missing"
fi

stream '1</dev/null' --version
expect "stdout open only for reading" 1 "$TMP/empty" "$TMP/cannot-write"

# The runtime does not report every failed write as an IOException: EFBIG and ECANCELED give other exceptions. strace gives
# these errors to each write to one file. -P limits it to that file, so that the runtime keeps its own writes.
# write_error ERRNO FILE ARGS...
write_error() {
  local error=$1 file=$2
  shift 2
  reset_streams
  "${CLEAN[@]}" "$STRACE" -f -qq -o /dev/null -P "$file" -e trace=write -e "inject=write:error=$error" "$BIN" "$@" \
    </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
}
for error in EFBIG ECANCELED ENOSPC; do
  write_error "$error" "$TMP/out" --version
  expect "a write to stdout that fails with $error" 1 "$TMP/empty" "$TMP/cannot-write"
  write_error "$error" "$TMP/err" frobnicate
  expect "a write to stderr that fails with $error keeps the code" 2 "$TMP/empty" "$TMP/empty"
done

# A real case of EFBIG: a file size limit of 0 with SIGXFSZ ignored. stderr is a pipe, because the limit counts for files.
reset_streams
# shellcheck disable=SC2016 # the shell that runs the program expands this
"${CLEAN[@]}" "$BASH" -c 'trap "" XFSZ; ulimit -f 0; exec "$0" --version' "$BIN" </dev/null 2>&1 >"$TMP/out" |
  cat >"$TMP/err" || RC=$?
expect "stdout on a file above the size limit" 1 "$TMP/empty" "$TMP/cannot-write"

# Too few free descriptors. The runtime needs some for the first write, and without them the output or the message is lost. But
# the program must still end with its own code, and it must not show an exception. How many the runtime needs can change, so the
# check takes several limits and allows only these results: all of the right text with the right code, or no text with code 1,
# or 2 for wrong usage. One of the runs must fail to write, or the limits are too high to show anything.
# A caller can pass on open descriptors, as a CI runner may. They use up the limit, and then not even the loader can open a
# library. So the shell closes all descriptors above 2 before it sets the limit.
# shellcheck disable=SC2016 # the shell that runs the program expands this
close_others='for path in /proc/$$/fd/*; do fd=${path##*/}; ((fd <= 2)) || exec {fd}>&-; done'
why=()
starved=0
for limit in 6 7 8 9; do
  for argument in --version frobnicate; do
    for closed in '' '>&-'; do
      reset_streams
      "${CLEAN[@]}" "$BASH" -c "$close_others; ulimit -c 0; ulimit -n $limit; exec \"\$0\" \"\$1\" $closed" "$BIN" "$argument" \
        </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
      code=1 message=$TMP/cannot-write
      if [[ $argument == frobnicate ]]; then code=2 message=$TMP/unknown-command; fi
      if [[ $RC == 0 && $argument$closed == --version && ! -s $TMP/err ]] && cmp -s -- "$TMP/version" "$TMP/out"; then
        continue
      elif [[ $RC == "$code" && ! -s $TMP/out ]] && { [[ ! -s $TMP/err ]] || cmp -s -- "$message" "$TMP/err"; }; then
        if [[ $argument$closed == --version || ! -s $TMP/err ]]; then starved=$((starved + 1)); fi
      else
        why+=("limit $limit, $argument $closed: exit code $RC, stdout: '$(shown "$TMP/out")', stderr: '$(shown "$TMP/err")'")
      fi
    done
  done
done
((starved > 0)) || why+=("every run could write, so this check shows nothing")
name="too few free descriptors: the right exit code and no exception text"
if ((${#why[@]} == 0)); then ok "$name"; else bad "$name" "${why[@]}"; fi

# Sandboxes that lack something. The shell that closes a stream runs inside, so bwrap cannot change what the program gets.
# sandboxed NAME TEST CODE STDOUT_FILE STDERR_FILE REDIRECTIONS BWRAP_ARGS...: runs --version. TEST is a shell command that
# proves the sandbox without the program. A runner can forbid user namespaces, for example through AppArmor.
sandboxed() {
  local name=$1 test=$2 code=$3 out=$4 err=$5 redirections=$6
  local -a sandbox=("$BWRAP" --die-with-parent "${@:7}")
  if "${CLEAN[@]}" "${sandbox[@]}" /bin/sh -c "[ -x \"\$0\" ] && $test" "$BIN" </dev/null >/dev/null 2>"$TMP/bwrap"; then
    reset_streams
    "${CLEAN[@]}" "${sandbox[@]}" /bin/sh -c "exec \"\$0\" --version $redirections" "$BIN" \
      </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
    expect "$name" "$code" "$out" "$err"
  else
    bad "$name" "NO SANDBOX: bwrap cannot create it here. This says nothing about local-agent, and the check did not run." \
      "Unprivileged user namespaces may be blocked, for example by AppArmor." "bwrap: $(shown "$TMP/bwrap")"
  fi
}
# shellcheck disable=SC2016 # the shell in the sandbox expands it
nothing_in() { printf 'set -- %s/* %s/.[!.]* && [ ! -e "$1" ] && [ ! -e "$2" ]' "$1" "$1"; }
no_proc=(--ro-bind / / --dev /dev --tmpfs /proc)
sandboxed "empty /proc, open streams" "$(nothing_in /proc)" 0 "$TMP/version" "$TMP/empty" '' "${no_proc[@]}"
sandboxed "empty /proc, stdout closed" "$(nothing_in /proc)" 1 "$TMP/empty" "$TMP/cannot-write" '>&-' "${no_proc[@]}"
sandboxed "empty /proc, stdin and stdout closed" "$(nothing_in /proc)" 1 "$TMP/empty" "$TMP/cannot-write" '<&- >&-' "${no_proc[@]}"
# A chroot can lack /dev/null, so the program must not need it.
no_dev=(--ro-bind / / --tmpfs /dev)
sandboxed "empty /dev, open streams" "$(nothing_in /dev)" 0 "$TMP/version" "$TMP/empty" '' "${no_dev[@]}"
sandboxed "empty /dev, stdin and stdout closed" "$(nothing_in /dev)" 1 "$TMP/empty" "$TMP/cannot-write" '<&- >&-' "${no_dev[@]}"
# The known limit in docs/architecture/cli.md: the program cannot hold the closed streams, so the message is lost. The exit
# code is still correct, and no text goes to a wrong stream. The root is the one that bwrap makes, because only that one can
# get another mode.
no_root=(--ro-bind /usr /usr --symlink usr/bin /bin --symlink usr/lib /lib --symlink usr/lib64 /lib64 --ro-bind /proc /proc
  --dev /dev --ro-bind "$BIN" "$BIN" --chmod 0111 /)
sandboxed "unreadable root directory, stdin closed" '[ ! -r / ]' 0 "$TMP/version" "$TMP/empty" '<&-' "${no_root[@]}"
sandboxed "unreadable root directory, stdin and stdout closed: only the code" '[ ! -r / ]' \
  1 "$TMP/empty" "$TMP/empty" '<&- >&-' "${no_root[@]}"

# --- 7. Network and files ---------------------------------------------------------------------------------------------
# io_uring can open sockets without a network system call, so its setup counts as one.
NETWORK=execve,%network,io_uring_setup
# The system calls that change the file system without an open. A "?" lets an older strace skip a name that it does not know.
CHANGES=execve,mkdir,mkdirat,mknod,mknodat,rmdir,unlink,unlinkat,rename,renameat,renameat2,link,linkat,symlink,symlinkat
CHANGES+=',chmod,fchmod,fchmodat,?fchmodat2,chown,fchown,lchown,fchownat,truncate,ftruncate,fallocate'
CHANGES+=',setxattr,lsetxattr,fsetxattr,removexattr,lremovexattr,fremovexattr,?setxattrat,?removexattrat,?file_setattr'
CHANGES+=,utime,utimes,futimesat,utimensat
# Mounts change what the file system shows.
CHANGES+=',mount,umount2,pivot_root,?move_mount,?mount_setattr,?open_tree,?fsmount'
# -qq and signal=none leave only system calls in the trace.
trace() { # SYSCALLS COMMAND...: the trace goes to $TMP/trace
  local calls=$1
  shift
  reset_streams
  : >"$TMP/trace"
  "${CLEAN[@]}" "$STRACE" -f -qq -e signal=none -e "trace=$calls" -o "$TMP/trace" "$@" </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
}

# The control: the same filter sees a connection. Bash opens it itself. Nothing has to listen on the port.
trace "$NETWORK" "$BASH" -c 'exec 3<>/dev/tcp/127.0.0.1/9'
if grep -qE '^[0-9]+ +socket\(' "$TMP/trace" && grep -qE '^[0-9]+ +connect\(' "$TMP/trace"; then
  ok "the network trace sees a socket and a connect of a control command"
else
  bad "the network trace sees a socket and a connect of a control command" "trace: $(shown "$TMP/trace")" "stderr: $(shown "$TMP/err")"
fi

# The same for the changes. mkdir and rm make the calls, and they work on files of this script only.
: >"$TMP/to-remove"
# shellcheck disable=SC2016 # the shell that is traced expands this
trace "$CHANGES" "$BASH" -c '"$0" "$2/made" && "$1" "$2/to-remove"' "$(command -v mkdir)" "$(command -v rm)" "$TMP"
if [[ $RC == 0 ]] && grep -qE '^[0-9]+ +mkdir(at)?\(' "$TMP/trace" && grep -qE '^[0-9]+ +unlink(at)?\(' "$TMP/trace"; then
  ok "the change trace sees a new directory and a removed file of a control command"
else
  bad "the change trace sees a new directory and a removed file of a control command" \
    "exit code $RC" "trace: $(shown "$TMP/trace")" "stderr: $(shown "$TMP/err")"
fi

# True if the trace holds the successful execve of the binary. Without it, an empty trace would look clean.
traced_binary() {
  local line
  line=$(grep -F -- "execve(\"$BIN\", " "$TMP/trace" || true)
  [[ $line == *") = 0" ]]
}

# Every path that the program may open. All of it is the dynamic loader, glibc and the .NET runtime, and the plan file of
# validate. Each entry is one whole path. A new one needs a reason here.
allowed=(
  "$TMP/plan.yaml"                    # validate: the file that the operator names with --plan
  /etc/ld.so.cache                    # loader: where the libraries are
  # Loader: the two libraries that the binary names. The cache of Ubuntu 24.04 names /lib, that of 26.04 /usr/lib.
  /lib/x86_64-linux-gnu/libc.so.6
  /lib/x86_64-linux-gnu/libm.so.6
  /usr/lib/x86_64-linux-gnu/libc.so.6
  /usr/lib/x86_64-linux-gnu/libm.so.6
  /sys/devices/system/cpu/online      # glibc: number of processors
  /sys/devices/system/cpu/possible    # runtime: number of processors, for the GC
  /sys/devices/system/node            # runtime: NUMA nodes, for the GC
  /proc/meminfo                       # runtime: physical and available memory, for the GC
  /proc/self/mountinfo                # runtime: where cgroup is mounted
  /proc/self/cgroup                   # runtime: which cgroup limits apply
  /proc/self/maps                     # glibc: the bounds of the stack of the main thread
  /dev/urandom                        # runtime: random seed
)
# Runtime: the sizes of the CPU caches, for the GC budget. It asks for index0 to index4. How many exist depends on the CPU.
for index in 0 1 2 3 4; do
  allowed+=("/sys/devices/system/cpu/cpu0/cache/index$index/size" "/sys/devices/system/cpu/cpu0/cache/index$index/level")
done
# Runtime: CPU and memory limits, in the cgroup of this process and in each one above it. The program inherits the cgroup.
# memory.current and memory.stat are read only if a memory limit is set.
cgroup=$(sed -n 's/^0:://p' /proc/self/cgroup)
[[ $cgroup == /* ]] || cannot_run "cgroup v2 is required"
cgroup=${cgroup%/}
while :; do
  for file in cpu.max memory.max memory.current memory.stat; do allowed+=("/sys/fs/cgroup$cgroup/$file"); done
  [[ -n $cgroup ]] || break
  cgroup=${cgroup%/*}
done
printf '%s\n' "${allowed[@]}" >"$TMP/allowed"

: >"$TMP/opened-all"

# A trace with -f of a correct binary can hold a line without the name of the call: "PID ???( <detached ...>". The order of
# events: the runtime has threads beside the main one. The main thread calls exit_group while another thread enters a system
# call. The kernel kills that thread, and it is gone before strace can read which call it was. It is rare and needs a busy
# machine. The line must not count as a pass, because the call behind it is unknown, and it is no proof of a forbidden call.
# So the trace is made again. A forbidden call in any trace fails at once, and so does a run of traces without a clean one.
ATTEMPTS=5
LOST='^[0-9]+ +\?\?\?\( <detached \.\.\.>$'

# judged SYSCALLS JUDGE CODE ARGS...: traces the binary. JUDGE reads $TMP/calls, the trace without such lines, and adds what
# is wrong to WHY. An empty WHY after this function is a pass.
judged() {
  local calls=$1 judge=$2 code=$3 attempt
  shift 3
  for ((attempt = 1; attempt <= ATTEMPTS; attempt++)); do
    trace "$calls" "$BIN" "$@"
    WHY=()
    if ! traced_binary || [[ $RC != "$code" ]]; then
      WHY=("the trace did not work: exit code $RC, want $code" "stderr: $(shown "$TMP/err")")
      return 0
    fi
    grep -vE "$LOST" "$TMP/trace" >"$TMP/calls" || true
    "$judge"
    ((${#WHY[@]} == 0)) || return 0
    grep -qE "$LOST" "$TMP/trace" || return 0
  done
  WHY=("each of $ATTEMPTS traces holds a call without a name: $(grep -E "$LOST" "$TMP/trace" | head -n 3 | tr '\n' ' ')")
}

nothing_but_execve() {
  if grep -vF -- "execve(\"$BIN\", " "$TMP/calls" >"$TMP/found"; then WHY=("$(shown "$TMP/found")"); fi
}

listed_opens() {
  local unlisted written
  # An interrupted call has its path on the first line, so the "resumed" line is not needed.
  sed -nE 's/^[0-9]+ +(open|openat|openat2|creat)\([^"]*"([^"]*)".*/\2/p' "$TMP/calls" |
    sed -E 's|//+|/|g' | sort -u >"$TMP/opened"
  cat -- "$TMP/opened" >>"$TMP/opened-all"
  unlisted=$(grep -vxF -f "$TMP/allowed" "$TMP/opened" || true)
  written=$(grep -E '^[0-9]+ +(creat\(|open.*O_(WRONLY|RDWR|CREAT))' "$TMP/calls" || true)
  if ! grep -qxE '(/usr)?/lib/x86_64-linux-gnu/libc\.so\.6' "$TMP/opened"; then
    WHY=("the trace did not work: it does not show that the loader opened libc")
  elif [[ -n $unlisted || -n $written ]]; then
    WHY=("not listed: $(tr '\n' ' ' <<<"$unlisted")" ${written:+"opened to write: $written"})
  fi
}

verdict() { # NAME: after judged
  if ((${#WHY[@]} == 0)); then ok "$1"; else bad "$1" "${WHY[@]}"; fi
}

traced() { # NAME CODE ARGS...
  local name=$1 code=$2
  shift 2
  judged "$NETWORK" nothing_but_execve "$code" "$@"
  verdict "$name: no network system call"
  judged "$CHANGES" nothing_but_execve "$code" "$@"
  verdict "$name: no system call that changes the file system"
  judged execve,open,openat,openat2,creat listed_opens "$code" "$@"
  verdict "$name: opens only listed files, read-only"
}
traced "--version" 0 --version
traced "--help" 0 --help
traced "an unknown command" 2 frobnicate
# $TMP/plan.yaml holds the example plan.
traced "validate" 0 validate --plan "$TMP/plan.yaml"
traced "validate --json" 0 validate --plan "$TMP/plan.yaml" --json
# The example plan resolves, so the two runs above also show that the resolved plan opens no file of the host.
traced "collectors list" 0 collectors list
traced "collectors show --json" 0 collectors show graphics.edid --json
traced "an unknown ID" 2 collectors show graphics.hdmi
cp -- "$PLANS/unresolved/capability-unknown.yaml" "$TMP/plan.yaml"
traced "a plan with an unknown capability" 3 validate --plan "$TMP/plan.yaml"
cp -- "$PLANS/refused/duplicate-key.yaml" "$TMP/plan.yaml"
traced "a refused plan" 3 validate --plan "$TMP/plan.yaml" --json
cp -- "$EXAMPLE" "$TMP/plan.yaml"
if grep -qxF "$TMP/plan.yaml" "$TMP/opened-all"; then
  ok "the trace of opened files sees the plan file"
else
  bad "the trace of opened files sees the plan file"
fi

# What is not a regular file is never opened: the program asks for its type first (ADR-0045). The statx line shows that the
# trace works.
for path in "$TMP/a-directory" "$TMP/a-fifo" "$TMP/a-socket" /dev/zero /dev/null; do
  trace execve,statx,open,openat,openat2 "$BIN" validate --plan "$path"
  looked=$(grep -E '^[0-9]+ +statx\(' "$TMP/trace" | grep -cF "\"$path\"" || true)
  opened=$(grep -E '^[0-9]+ +(open|openat|openat2)\(' "$TMP/trace" | grep -cF "\"$path\"" || true)
  name="not opened: ${path#"$TMP/"}"
  if [[ $RC == 2 && $looked == 1 && $opened == 0 ]]; then
    ok "$name"
  else
    bad "$name" "exit code $RC, want 2" "statx calls: $looked, want 1" "opens: $opened, want 0"
  fi
done

# A file that somebody swaps between the first look and the open. strace holds the open back, and the script puts a FIFO in
# the place of the file in that time. The second look, at the open descriptor, must end the read. The script waits for the
# line of the held call, not for a time. If the swap came after the open, the second look would show a regular file, and the
# check would fail. So a slow machine cannot make it pass by mistake.
# -P shows only calls on this path, also on its descriptor.
swap_trace() { # DELAY_IN_MICROSECONDS
  : >"$TMP/trace"
  reset_streams
  "${CLEAN[@]}" "$STRACE" -f -qq -e signal=none -o "$TMP/trace" -P "$TMP/swapped" -e trace=statx,openat,pread64 \
    -e "inject=openat:delay_enter=$1" "$BIN" validate --plan "$TMP/swapped" </dev/null >"$TMP/out" 2>"$TMP/err" &
}
# The control: without a swap, the trace shows a read.
cp -- "$EXAMPLE" "$TMP/swapped"
swap_trace 0
wait $! || RC=$?
if [[ $RC == 0 ]] && grep -qE '^[0-9]+ +pread64\(' "$TMP/trace"; then
  ok "the trace of the swap test sees a read"
else
  bad "the trace of the swap test sees a read" "exit code $RC" "trace: $(shown "$TMP/trace")" "stderr: $(shown "$TMP/err")"
fi
mkfifo "$TMP/fifo-for-the-swap"
swap_trace 3000000
pid=$!
for ((i = 0; i < 1000; i++)); do
  ! grep -qE '^[0-9]+ +openat\(' "$TMP/trace" || break
  sleep 0.01
done
mv -T -- "$TMP/fifo-for-the-swap" "$TMP/swapped"
wait "$pid" || RC=$?
looks=$(grep -E '^[0-9]+ +statx\(' "$TMP/trace" | grep -oE 'S_IF[A-Z]+' | tr '\n' ' ' || true)
printf "local-agent: file.not_regular: '%s' is not a regular file.\n" "$TMP/swapped" >"$TMP/want"
# A long TMPDIR cuts the name in the message, so then only the code is compared.
((${#TMP} + 8 <= 64)) || cp -- "$TMP/err" "$TMP/want"
name="a file that is swapped before the open ends at the second look, without a read"
if [[ $RC == 2 && $looks == 'S_IFREG S_IFIFO ' && ! -s $TMP/out ]] && cmp -s -- "$TMP/want" "$TMP/err" &&
  grep -q '^local-agent: file.not_regular: ' "$TMP/err" && ! grep -qE '^[0-9]+ +pread64\(' "$TMP/trace"; then
  ok "$name"
else
  bad "$name" "exit code $RC, want 2" "types: $looks" "stderr: $(shown "$TMP/err")" "trace: $(shown "$TMP/trace")"
fi

# EINTR, the answer to a call that a signal stopped. The program makes the call 9 times and then gives up. strace injects the
# error. when=1..8 is the first 8 calls, and when=2..10 is every call of the second look.
eintr() { # INJECTION EXIT OPENAT_CALLS STATX_CALLS
  local opens looks name="EINTR: $1"
  : >"$TMP/trace"
  reset_streams
  "${CLEAN[@]}" "$STRACE" -f -qq -e signal=none -o "$TMP/trace" -P "$TMP/plan.yaml" -e trace=openat,statx -e "inject=$1" \
    "$BIN" validate --plan "$TMP/plan.yaml" </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
  opens=$(grep -cE '^[0-9]+ +openat\(' "$TMP/trace" || true)
  looks=$(grep -cE '^[0-9]+ +statx\(' "$TMP/trace" || true)
  if [[ $RC == "$2" && $opens == "$3" && $looks == "$4" ]] &&
    { [[ $2 == 0 ]] && cmp -s -- "$TMP/example-text" "$TMP/out" || grep -q '^local-agent: file\.unreadable: ' "$TMP/err"; }; then
    ok "$name: exit code $2 after $3 openat and $4 statx calls"
  else
    bad "$name" "exit code $RC, want $2" "openat calls: $opens, want $3" "statx calls: $looks, want $4" "stderr: $(shown "$TMP/err")"
  fi
}
eintr openat:error=EINTR 2 9 1
eintr openat:error=EINTR:when=1..8 0 9 2
eintr statx:error=EINTR 2 0 9
eintr statx:error=EINTR:when=1..8 0 1 10
eintr statx:error=EINTR:when=2..10 2 1 10

# with_error NAME INJECTION EXIT CODE [TEXT]: the program gets a wrong answer from the kernel for the plan file and must end
# with CODE. TEXT must be in the message. Without TEXT, the message must not speak of a permission. The trace must show that
# strace changed a call, so a run without the error cannot pass.
with_error() {
  local name=$1 text=${5:-}
  : >"$TMP/trace"
  reset_streams
  "${CLEAN[@]}" "$STRACE" -f -qq -e signal=none -o "$TMP/trace" -P "$TMP/plan.yaml" -e trace=openat,statx,pread64 -e "inject=$2" \
    "$BIN" validate --plan "$TMP/plan.yaml" </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
  if [[ $RC == "$3" && ! -s $TMP/out && $(<"$TMP/err") == "local-agent: $4: "*"$text"* ]] &&
    { [[ -n $text ]] || ! grep -qi 'permission' "$TMP/err"; } && grep -q 'INJECTED' "$TMP/trace"; then
    ok "$name"
  else
    bad "$name" "exit code $RC, want $3" "stderr: $(shown "$TMP/err")" "trace: $(shown "$TMP/trace")"
  fi
}
# The runtime turns the errors of a read into exceptions of several types. ECANCELED and EFBIG give types that have nothing
# to do with files.
for error in EIO ECANCELED EFBIG ENOENT; do
  with_error "$error at the read is an unreadable file" "pread64:error=$error" 2 file.unreadable
done
for error in EACCES EPERM; do
  with_error "$error at the read is a missing right" "pread64:error=$error" 2 file.unreadable 'Permission is denied.'
done
# The open gives this for a socket that somebody put in the place of the file after the first look.
with_error "ENXIO at the open is not a regular file" openat:error=ENXIO 2 file.not_regular
# struct statx begins with the mask that says which fields the kernel filled. strace sets it to 0 after the call and leaves
# the type, which still says "regular file". The program must not trust a type that the kernel did not report.
for look in 1 2; do
  with_error "a type that the kernel did not report does not count, look $look" "statx:poke_exit=@arg5=00000000:when=$look" \
    2 file.not_regular
done

# The flags of the open are exactly those of ADR-0045: O_RDONLY (0), O_NOCTTY (0x100), O_NONBLOCK (0x800) and O_CLOEXEC
# (0x80000). strace prints the number, so that no name can be missing in its text.
: >"$TMP/trace"
reset_streams
"${CLEAN[@]}" "$STRACE" -f -qq -X raw -e signal=none -o "$TMP/trace" -P "$TMP/plan.yaml" -e trace=open,openat,openat2 \
  "$BIN" validate --plan "$TMP/plan.yaml" </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
flags=$(sed -nE 's/^[0-9]+ +open[a-z0-9]*\(.*", ([^)]*)\) = [0-9]+$/\1/p' "$TMP/trace")
name="the plan file is opened once, with exactly the four flags of ADR-0045"
if [[ $RC == 0 && $flags == 0x80900 && $(grep -c '' "$TMP/trace") == 1 ]]; then
  ok "$name"
else
  bad "$name" "exit code $RC" "flags: $flags, want 0x80900" "trace: $(shown "$TMP/trace")"
fi

# The order at closed streams. An open takes the lowest free number, so a file that is opened before the look can stand where a
# standard stream belongs, and the program would take it for that stream. So the program must first see every closed descriptor
# as closed, and its next opens must be the root directory, once for each of them, with their numbers. The reason for that
# path: it holds the numbers, see StandardDescriptors.HoldClosed. It is not in the list above, because a run with open streams
# must not open it.
# Without -f there is one thread, the main one, and no call is split over two lines. The last execve is the program.
# No other thread is traced, so none can leave a call without a name here. The peak memory below reads no trace.
held_order() { # REDIRECTIONS CLOSED_DESCRIPTORS
  local redirections=$1 closed=$2 name="closed: $1: looks at the descriptors before it opens a file"
  local line number seen='' opened='' want=''
  reset_streams
  : >"$TMP/trace"
  "${CLEAN[@]}" "$STRACE" -qq -e signal=none -o "$TMP/trace" \
    -e trace=execve,fstat,newfstatat,open,openat,openat2,creat,dup,dup2,dup3,fcntl \
    "$BASH" -c "exec \"\$0\" --version $redirections" "$BIN" </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
  # seen: the descriptors that a look found closed before the first new descriptor. opened: path and number of the new ones.
  # What the runtime opens before the first look does not count here. If it stayed open, the look would not find a closed one.
  while IFS= read -r line; do
    if [[ $line == "execve(\"$BIN\", "* ]]; then
      seen='' opened=''
    elif [[ -z $opened && $line =~ ^(fstat|newfstatat)\(([0-2]),.*\ =\ -1\ EBADF ]]; then
      [[ $seen == *"${BASH_REMATCH[2]}"* ]] || seen+=${BASH_REMATCH[2]}
    elif [[ -n $seen && $line =~ ^(open|openat|openat2|creat|dup|dup2|dup3|fcntl)\(([^\"]*\"([^\"]*)\")?.*\ =\ ([0-9]+) ]]; then
      opened+="${BASH_REMATCH[3]:-${BASH_REMATCH[1]}}=${BASH_REMATCH[4]} "
    fi
  done <"$TMP/trace"
  for number in $closed; do
    [[ $seen == *"$number"* ]] || seen+=" but not $number"
    want+="/=$number "
  done
  if [[ $RC == 1 && $seen != *not* && $opened == "$want"* ]] && ! grep -qE '^(creat\(|open.*"/".*O_(WRONLY|RDWR|CREAT))' "$TMP/trace"; then
    ok "$name"
  else
    bad "$name" "exit code $RC, want 1" "found closed before the first open: $seen, want: $closed" "opened: $opened" "want first: $want"
  fi
}
held_order '<&- >&- 2>&-' '0 1 2'
held_order '<&- >&-' '0 1'
held_order '>&-' '1'

printf 'INFO  files that the program opened:\n'
sort -u "$TMP/opened-all" | cat -v | sed 's/^/        /'

# --- 8. glibc ---------------------------------------------------------------------------------------------------------
glibc="the binary needs no newer glibc than $DOCUMENTED (docs/host-facts.md)"
if ! info=$(readelf -W --version-info "$BIN" 2>"$TMP/err"); then
  bad "$glibc" "readelf failed: $(shown "$TMP/err")"
else
  # A name without a number, such as GLIBC_ABI_DT_RELR, is a need that no version here can stand for.
  odd=$(grep -oE 'Name: GLIBC_[A-Za-z_][A-Za-z0-9_]*' <<<"$info" | sort -u | tr '\n' ' ' || true)
  needed=$(grep -oE 'Name: GLIBC_[0-9.]+' <<<"$info" | sed 's/.*GLIBC_//' | sort -uV | tail -n 1 || true)
  if [[ -n $odd ]]; then
    bad "$glibc" "a need without a version number: $odd"
  elif [[ -z $needed ]]; then
    bad "$glibc" "no glibc version found in the binary"
  elif [[ $(printf '%s\n' "$needed" "$DOCUMENTED" | sort -V | tail -n 1) != "$DOCUMENTED" ]]; then
    bad "$glibc" "it needs $needed"
  else
    ok "$glibc: it needs $needed"
  fi
fi

# The two native functions of ADR-0045 are symbols of glibc, bound when the program starts. Without DirectPInvoke, the
# binary would search for a file with the name "libc" instead, and it would not list them here.
symbols=$(readelf -W --dyn-syms "$BIN" 2>"$TMP/err" || true)
for symbol in 'open@GLIBC_2\.2\.5' 'statx@GLIBC_2\.28'; do
  name="the binary takes ${symbol//\\/} from glibc"
  if grep -qE " UND $symbol( |\$)" <<<"$symbols"; then ok "$name"; else bad "$name" "$(shown "$TMP/err")"; fi
done

# --- 9. Numbers. Size and time are printed, not limited: there is no value of main to compare with yet. -----------------
printf 'INFO  size: %s bytes\n' "$(stat -c %s -- "$BIN")"

# Wall time of --version: from before the start until bash has the exit code, so it includes fork and exec. Median of 21.
times=()
for _ in {1..21}; do
  start=${EPOCHREALTIME/./}
  env -i "$BIN" --version </dev/null >/dev/null 2>&1 || break
  times+=($((${EPOCHREALTIME/./} - start)))
done
if ((${#times[@]} == 21)); then
  mapfile -t times < <(printf '%s\n' "${times[@]}" | sort -n)
  printf 'INFO  wall time of --version: median %d us, range %d to %d us, 21 runs\n' "${times[10]}" "${times[0]}" "${times[20]}"
else
  bad "wall time of --version" "a run failed"
fi

# Peak memory is VmHWM of the program when it calls exit_group: the highest resident set of its own address space, with the
# resident pages of shared libraries. strace holds the program at that call, and then /proc shows the value.
# Do not use ru_maxrss (wait4, getrusage, time). The kernel keeps in it also the peak of the address space before execve,
# which is a copy of the parent or the parent itself. So a large parent, such as python, gives its own size.
peak_kib() { # EXIT_CODE ARGS...
  local pid nr status value='' code=$1 ended=0
  shift
  env -i "$STRACE" -D -f -qq -o /dev/null -e trace=exit_group -e inject=exit_group:delay_enter=500000 \
    "$BIN" "$@" </dev/null >/dev/null 2>&1 &
  pid=$! # with -D, this process becomes the program and strace runs beside it
  while kill -0 "$pid" 2>/dev/null; do
    nr=
    { read -r nr _ <"/proc/$pid/syscall"; } 2>/dev/null || true
    if [[ $nr == 231 ]]; then # exit_group on x86-64
      status=$(cat "/proc/$pid/status" 2>/dev/null || true)
      value=$(sed -n 's/^VmHWM:[^0-9]*\([0-9]*\) kB$/\1/p' <<<"$status")
      break
    fi
    sleep 0.01
  done
  wait "$pid" || ended=$?
  [[ $ended == "$code" && -n $value ]] && printf '%s\n' "$value"
}
# The budget of docs/architecture/overview.md#budgets: 32 MiB.
BUDGET_KIB=32768
peak() { # NAME EXIT_CODE ARGS...: 5 runs, printed, and the highest one must be below the budget
  local name=$1 value
  shift
  local -a peaks=()
  for _ in {1..5}; do
    value=$(peak_kib "$@") || break
    peaks+=("$value")
  done
  if ((${#peaks[@]} != 5)); then
    bad "peak memory of $name" "VmHWM could not be read at exit_group"
    return 0
  fi
  mapfile -t peaks < <(printf '%s\n' "${peaks[@]}" | sort -n)
  printf 'INFO  peak memory of %s: median %d KiB, range %d to %d KiB, 5 runs\n' "$name" "${peaks[2]}" "${peaks[0]}" "${peaks[4]}"
  if ((peaks[4] < BUDGET_KIB)); then
    ok "peak memory of $name is below $BUDGET_KIB KiB"
  else
    bad "peak memory of $name is below $BUDGET_KIB KiB" "${peaks[4]} KiB"
  fi
}
peak "--version" 0 --version
# The accepted plans of the corpus that need the most memory: the most nodes, and the most bytes.
# The registry refuses the plan with 2000 nodes, because system.kernel has no parameter. The whole file is read first.
peak "validate, 2000 nodes" 3 validate --plan "$PLANS/accepted/nodes-2000.yaml" --json
# The largest output: a plan of 10 steps that resolves.
{
  printf 'version: 1\ndiagnostic: { id: a, description: b }\ncollect:\n'
  for _ in {1..10}; do printf '  - { tool: graphics.edid, params: { connector: card1-HDMI-A-1 } }\n'; done
} >"$TMP/ten-steps.yaml"
peak "validate, 10 resolved steps" 0 validate --plan "$TMP/ten-steps.yaml" --json
peak "validate, 64 KiB" 0 validate --plan "$PLANS/accepted/size-64k.yaml" --json
peak "validate, a file of 10 GiB" 3 validate --plan "$TMP/endless"

# ----------------------------------------------------------------------------------------------------------------------
printf '%d passed, %d failed\n' "$PASS" "$FAIL"
((FAIL == 0))
