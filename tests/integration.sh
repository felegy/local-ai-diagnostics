#!/usr/bin/env bash
# Integration test of the published local-agent binary (level L2 in docs/roadmap.md).
#
#   tests/integration.sh BINARY [COMMIT]
#
# COMMIT is the commit that --version must name. CI passes it.
# It needs this checkout for the expected help text and the documented glibc, but not a build of it.
# It needs bash, coreutils, grep, sed, readelf, strace 5 or newer and bwrap, on Linux x86-64 with cgroup v2 and /dev/full.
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
for tool in bwrap cat cmp cp dirname env grep head mktemp readelf realpath rm sed sha256sum sleep sort stat strace tail timeout tr uname; do
  command -v "$tool" >/dev/null || cannot_run "$tool is required"
done
[[ $(uname -m) == x86_64 ]] || cannot_run "only x86-64 is supported"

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

# --- 5. Streams -------------------------------------------------------------------------------------------------------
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

stream '>&-' --version
expect "stdout closed" 1 "$TMP/empty" "$TMP/cannot-write"

if [[ -c /dev/full ]]; then
  stream '>/dev/full' --version
  expect "stdout on /dev/full" 1 "$TMP/empty" "$TMP/cannot-write"
else
  bad "stdout on /dev/full" "/dev/full is missing"
fi

stream '2>&-' --version
expect "stderr closed" 0 "$TMP/version" "$TMP/empty"
stream '2>&-' frobnicate
expect "stderr closed, wrong usage keeps code 2" 2 "$TMP/empty" "$TMP/empty"

stream '<&- >&-' --version
expect "stdin and stdout closed" 1 "$TMP/empty" "$TMP/cannot-write"

stream '<&- >&- 2>&-' --version
expect "all streams closed" 1 "$TMP/empty" "$TMP/empty"
stream '<&- >&- 2>&-' frobnicate
expect "all streams closed, wrong usage keeps code 2" 2 "$TMP/empty" "$TMP/empty"

# The sandbox has an empty /proc. The shell that closes stdout runs inside it, so bwrap cannot change what the program gets.
SANDBOX=("$BWRAP" --die-with-parent --ro-bind / / --dev /dev --tmpfs /proc)
# First see that the sandbox works without the program. A runner can forbid user namespaces, for example through AppArmor.
# shellcheck disable=SC2016 # the shell in the sandbox expands this
if "${CLEAN[@]}" "${SANDBOX[@]}" /bin/sh -c 'set -- /proc/* /proc/.[!.]*; [ ! -e "$1" ] && [ ! -e "$2" ] && [ -x "$0" ]' "$BIN" \
  </dev/null >/dev/null 2>"$TMP/bwrap"; then
  reset_streams; "${CLEAN[@]}" "${SANDBOX[@]}" "$BIN" --version </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
  expect "empty /proc, open streams" 0 "$TMP/version" "$TMP/empty"
  # shellcheck disable=SC2016
  reset_streams; "${CLEAN[@]}" "${SANDBOX[@]}" /bin/sh -c 'exec "$0" --version >&-' "$BIN" </dev/null >"$TMP/out" 2>"$TMP/err" || RC=$?
  expect "empty /proc, stdout closed" 1 "$TMP/empty" "$TMP/cannot-write"
else
  for name in "empty /proc, open streams" "empty /proc, stdout closed"; do
    bad "$name" "NO SANDBOX: bwrap cannot create it here. This says nothing about local-agent, and the check did not run." \
      "Unprivileged user namespaces may be blocked, for example by AppArmor." "bwrap: $(shown "$TMP/bwrap")"
  done
fi

# --- 6. Network and files ---------------------------------------------------------------------------------------------
# io_uring can open sockets without a network system call, so its setup counts as one.
NETWORK=execve,%network,io_uring_setup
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

# True if the trace holds the successful execve of the binary. Without it, an empty trace would look clean.
traced_binary() {
  local line
  line=$(grep -F -- "execve(\"$BIN\", " "$TMP/trace" || true)
  [[ $line == *") = 0" ]]
}

# Every path that the program may open. All of it is the dynamic loader, glibc and the .NET runtime, because the program
# reads no file yet. Each entry is one whole path. A new one needs a reason here.
allowed=(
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
traced() { # NAME CODE ARGS...
  local name=$1 code=$2
  shift 2

  trace "$NETWORK" "$BIN" "$@"
  if ! traced_binary || [[ $RC != "$code" ]]; then
    bad "$name: no network system call" "the trace did not work: exit code $RC, want $code" "stderr: $(shown "$TMP/err")"
  elif grep -vF -- "execve(\"$BIN\", " "$TMP/trace" >"$TMP/network"; then
    bad "$name: no network system call" "$(shown "$TMP/network")"
  else
    ok "$name: no network system call"
  fi

  trace execve,open,openat,openat2,creat "$BIN" "$@"
  # An interrupted call has its path on the first line, so the "resumed" line is not needed.
  sed -nE 's/^[0-9]+ +(open|openat|openat2|creat)\([^"]*"([^"]*)".*/\2/p' "$TMP/trace" |
    sed -E 's|//+|/|g' | sort -u >"$TMP/opened"
  cat -- "$TMP/opened" >>"$TMP/opened-all"
  local unlisted written
  unlisted=$(grep -vxF -f "$TMP/allowed" "$TMP/opened" || true)
  written=$(grep -E '^[0-9]+ +(creat\(|open.*O_(WRONLY|RDWR|CREAT))' "$TMP/trace" || true)
  if ! traced_binary || [[ $RC != "$code" ]] || ! grep -qxE '(/usr)?/lib/x86_64-linux-gnu/libc\.so\.6' "$TMP/opened"; then
    bad "$name: opens only listed files, read-only" "the trace did not work: exit code $RC, want $code" "stderr: $(shown "$TMP/err")"
  elif [[ -n $unlisted || -n $written ]]; then
    bad "$name: opens only listed files, read-only" "not listed: $(tr '\n' ' ' <<<"$unlisted")" ${written:+"opened to write: $written"}
  else
    ok "$name: opens only listed files, read-only"
  fi
}
traced "--version" 0 --version
traced "--help" 0 --help
traced "an unknown command" 2 frobnicate
printf 'INFO  files that the program opened:\n'
sort -u "$TMP/opened-all" | cat -v | sed 's/^/        /'

# --- 7. glibc ---------------------------------------------------------------------------------------------------------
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

# --- 8. Numbers. Printed, not limited: there is no value of main to compare with yet. ----------------------------------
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
peak_kib() {
  local pid nr status value=
  env -i "$STRACE" -D -f -qq -o /dev/null -e trace=exit_group -e inject=exit_group:delay_enter=500000 \
    "$BIN" --version </dev/null >/dev/null 2>&1 &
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
  wait "$pid" || return 1
  [[ -n $value ]] && printf '%s\n' "$value"
}
peaks=()
for _ in {1..5}; do
  value=$(peak_kib) || break
  peaks+=("$value")
done
if ((${#peaks[@]} == 5)); then
  mapfile -t peaks < <(printf '%s\n' "${peaks[@]}" | sort -n)
  printf 'INFO  peak memory of --version: median %d KiB, range %d to %d KiB, 5 runs\n' "${peaks[2]}" "${peaks[0]}" "${peaks[4]}"
else
  bad "peak memory of --version" "VmHWM could not be read at exit_group"
fi

# ----------------------------------------------------------------------------------------------------------------------
printf '%d passed, %d failed\n' "$PASS" "$FAIL"
((FAIL == 0))
