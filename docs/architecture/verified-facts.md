# Verified facts

What was checked before the design was fixed, on 2026-12-30. Use these instead of guessing, and check a line again when its version changes.

- Laptop is the target. Its results are in [host facts](../host-facts.md), the output of `eng/host-facts.sh`.
- Test VM is a throwaway Ubuntu 26.04 in QEMU with the same versions of kernel, systemd, glibc and Bubblewrap as the laptop. It is not in this repository.
- Prototype is a throwaway program that is not in this repository. It ran in a cloud VM (Ubuntu 24.04, 2 vCPUs).

## Target system

Sources: the laptop, the Ubuntu 26.04 archive and the image repository [laptop-custom-ubuntu-26](https://github.com/felegy/laptop-custom-ubuntu-26) at `f670880`.

| Fact | Affects |
|---|---|
| The disk is LUKS2 with the Btrfs subvolumes `@`, `@home`, `@log` (`/var/log`), `@flatpak` (`/var/lib/flatpak`), `@snapshots` (`/.snapshots`). `/boot` is ext4 and the ESP is vfat: no snapshot contains them | snapshots, change records |
| `workstation-snapshot <label>` exits 0 without a snapshot when `/` is not Btrfs or `/.snapshots` is not mounted. It keeps the newest five per label | ADR-0044 |
| A snapshot label is free text and nobody checks it. The laptop has one that starts with `manual,`, with the comma | M6 |
| `workstation-rollback` replaces `@` and offers `/boot` and ESP backups only for a pre-reinstall snapshot | ADR-0044 |
| Since 2026-12-07 the installer writes `/var/lib/workstation/etc-baseline.sha256`, a world-readable hash list of `/etc`. The laptop was installed on 2026-12-05/06 and does not have the file | drift report, build export |
| The installer puts the user into the group `sudo` only. The system journal is readable for `systemd-journal` and `adm`, and `kernel.dmesg_restrict` is 1. On the laptop the user is in neither group and cannot read kernel messages | decision 3, M3 |
| Membership in `systemd-journal` is enough to read them, also through scope and sandbox (test VM) | decision 3, M3 |
| `journalctl` with JSON output hides a refusal: exit code 0, no line, nothing on stderr. JSON implies `--quiet`, and the user's own journal file can be opened. With `--system` it ends with 1 and a message (test VM) | M3 |
| Swap is zram (half of the RAM). A swapped page still costs memory, so a memory limit needs `MemorySwapMax=0` | M3, M4 |
| earlyoom kills at 5 % free RAM and 10 % free swap. It has no rule for this tool | M4 |
| `user@.service` delegates `pids memory cpu` (systemd 259), so user scopes can carry these limits. The laptop shows `io` and `cpuset` too, the test VM does not: do not rely on them | M3 |
| `sudo` on the laptop is the classic one (`sudo.ws`), not `sudo-rs` | M7 |
| The laptop's card is `card1`, not `card0`. Its panel has 3840x2160. A connector without a display has no modes and an empty EDID. A display can be `connected` and `disabled` at the same time: the panel was, while two external displays were in use | `graphics.*` |
| With displays on both connectors, `card1-HDMI-A-1` has 20 modes and no 3840x2160, and `card1-DP-2` has 20 modes with 3840x2160. Each has an EDID of 256 bytes. The display on HDMI offers 4K in its EDID, so the kernel removed the mode | M1, end-to-end scenario |
| The HDMI port of the laptop has a converter chip that i915 identifies over I2C. If the kernel reads a garbled identifier, it assumes a type 1 adaptor, limits the TMDS clock to 165 MHz and removes 3840x2160 and 2560x1440. The kernel log then has `Unexpected DP dual mode adaptor ID`. The error is intermittent: after a new detection of the connector, the 4K mode was there again | M1, M3, end-to-end scenario |

## Sandbox

| Fact | How | Affects |
|---|---|---|
| Ubuntu 26.04 enables an AppArmor profile for `/usr/bin/bwrap` that allows the user namespace and denies capabilities to the children. A sandboxed program has the label `bwrap//&unpriv_bwrap (enforce)` | file `bwrap-userns-restrict` in apparmor 5.0.2, laptop, test VM | ADR-0043 |
| Bubblewrap 0.11.1-1ubuntu0.3 lacks the fix for CVE-2026-87766. Upstream fixed it in 0.12.0. Ubuntu [reverted](https://ubuntu.com/security/notices/USN-8779-2) its backport | package changelog | ADR-0043 |
| The `collector` profile gives: no capabilities, no new privileges, only `lo`, no nested user namespace, no `/home`, `/root`, `/run`, `/etc`, `/sys`, a read-only root | run with that build: unprivileged without AppArmor, then on the laptop and in the test VM with it | [threat model](../security/threat-model.md#sandbox-profiles) |
| Inside the sandbox `/proc/self/mountinfo` lists the mounts of the sandbox, while `/proc/cmdline` is still that of the host | same run | ADR-0039 |
| Without `--remount-ro /` the root is a writable tmpfs without a size limit | same run | profile |
| An inherited file descriptor stays open in the sandbox. .NET opens files close-on-exec, so none leaked from the prototype | same run | negative test |
| Access through a supplementary group survives the user namespace | same run | `logs.*` |
| Killing the outer `bwrap` ends all processes in the PID namespace, also double-forked ones | same run, and from .NET after a timeout | timeouts |
| `--seccomp 0` reads the filter from stdin. .NET cannot pass extra descriptors, so this is the way in | same run | M4 |
| Binding `/sys/class/<x>` alone gives dangling links, because the entries point into `/sys/devices` | same run | profiles |
| `systemd-run --scope` rewrites the arguments of the program: `${NAME}` is replaced anywhere in them, an argument `$NAME` becomes as many as its value has words, or none, and `$$` becomes `$`. A bind path with `${HOME}` in its name bound another directory. `--expand-environment=no` switches this off | source of systemd 259, test VM | [profile](../security/threat-model.md#collector) |
| `systemd-run --user` needs `XDG_RUNTIME_DIR` and no other variable | test VM | process runner |
| After a memory kill the default `OOMPolicy` ends with 143 or 137, by chance. With `continue` the rest of the sandbox goes on: a pipeline that lost a part ended with 0. With `kill` everything ends with 137 (30 of 30 runs). The laptop also gives 137 | test VM, laptop | profile |
| Over `TasksMax` nothing is killed, the program sees a failed `fork` | test VM | limits |
| Exit code 1 does not say who failed: `systemd-run` (no user manager, unknown limit, missing program), `bwrap` and the program all use it | test VM | process runner |
| Scope, limits and sandbox work together with `journalctl`. A seccomp filter on stdin reaches `bwrap` through the scope | test VM | M3, M4 |

## .NET 10

Prototype with SDK 10.0.116 (runtime 10.0.16), if the row does not name another SDK.

| Fact | Affects |
|---|---|
| YamlDotNet.Core.Parser 18.1.2 (from source) with source-generated `System.Text.Json` publishes under Native AOT without IL warnings | ADR-0042 |
| 4.3 MB binary. `validate` on a small plan: 9.5 MiB peak RSS, 5 ms median from start to exit | budgets |
| It rejected unknown and duplicate fields, a wrong type or case, aliases, tags, null, deep nesting, two documents and large input | ADR-0042 |
| Invalid UTF-8 throws `DecoderFallbackException`, which is easy to miss in the list of expected errors | M1 test |
| `UseSystemResourceKeys` saves 16 KB and replaces messages by names such as `UnmappedJsonProperty` | keep it off |
| `JsonSchemaExporter` works under Native AOT and can read limits from attributes. It marks optional members as nullable, which the parser refuses: remove `null` in the transform | ADR-0042 |
| `strace` shows no network system call for `validate`, and the list of opened files is short enough for an allow-list. The runtime links `socket` and `connect` although nothing uses them, so looking at symbols proves nothing | tests |
| JsonSchema.Net brings three more packages, and its NuGet binaries carry a [maintenance-fee EULA](https://github.com/json-everything/json-everything/blob/master/OSMFEULA.txt) | ADR-0042 |
| YamlDotNet 18.1.2 from the NuGet package publishes under Native AOT with SDK 10.0.405 (runtime 10.0.16) without IL warnings. A throwaway program that uses `YamlDotNet.Core.Parser` showed it on 2026-12-30. `local-agent` now uses the package, and its publish gives no IL warning either | ADR-0042, M1 |
| With SDK 10.0.405, a restore into an empty package cache gave the pinned hashes (2026-12-30) | ADR-0019, ADR-0036 |

### Native file calls

Measured on 2026-12-31 with SDK 10.0.405 (runtime 10.0.16), glibc 2.39 and kernel 7.0. Throwaway copies of `local-agent` imported `open` and `statx`, with `DllImport` if the row does not say `LibraryImport`. Traces come from `strace`.

| Fact | Affects |
|---|---|
| `File.OpenHandle` waits in the open of a FIFO, and no `FileOptions` value adds `O_NONBLOCK`. `File.GetUnixFileMode` with a handle drops the type, and `File.GetAttributes` says `Normal` for `/dev/zero` | ADR-0045 |
| `DllImport` with integers, `ref byte` and `out` for a struct of plain numbers needs no `AllowUnsafeBlocks`. `LibraryImport` needs it (error `SYSLIB1062`). Both need the assembly `System.Runtime.InteropServices`, and neither gave an IL warning | ADR-0045 |
| With `AllowUnsafeBlocks`, the compiled assembly refers to `UnverifiableCodeAttribute`, and without it, it does not. So a test can see the setting | ADR-0045, import test |
| The analyzer rule `SYSLIB1054` (use `LibraryImport`) is silent with the settings of this project. If somebody raises it to a warning, the build fails | ADR-0045 |
| `DisableRuntimeMarshalling` does not work with these imports: `SetLastError` and `ref` parameters need the runtime marshalling (error `CA1420`) | ADR-0045 |
| By default, Native AOT searches for `libc` at the first call, also in the directory of the program. A planted file with the name `libc` ran its code there. With `DirectPInvoke` for `libc` it did not run | ADR-0045, every later import |
| The complete reader with `DirectPInvoke` makes the binary 4160 bytes larger. The new symbols are `open@GLIBC_2.2.5` and `statx@GLIBC_2.28`. The binary already needs 2.34 | ADR-0045 |
| The binary from Ubuntu 24.04 also ran in an Ubuntu 26.04 container with glibc 2.43 | ADR-0045 |
| .NET puts U+FFFD in place of invalid UTF-8 in arguments and in names from a directory listing. A real U+FFFD in a name looks the same. The default encoder also turns a lone surrogate into U+FFFD | ADR-0045, every path |
| An index into an empty array throws before the call. `MemoryMarshal.GetReference` of an empty span passes a null pointer, and `open` gives `EFAULT` | ADR-0045 |
| `open` with `O_NONBLOCK` returns at once for a FIFO. It gives `ENXIO` for a socket, and `EAGAIN` for a file with a write lease of another process | ADR-0045 |
| `RandomAccess.Read` on the handle uses only `pread64` and takes no `flock`. It also reads files in `/proc` and `/sys`. `File.OpenHandle` takes a `flock` | reader in M1 |
| `RandomAccess.Read` repeats `pread64` after `EINTR` without an end. When `strace` injected the error into every call, there were more than 35 000 calls in 3 seconds, and the program did not stop | ADR-0045, reader in M1 |
| Under Native AOT, `strace` gave `RandomAccess.Read` each errno value from 1 to 133 except `EINTR`. Not every error is an `IOException`: `ECANCELED` gives `OperationCanceledException`, `EFBIG` gives `ArgumentOutOfRangeException`, and `EPERM`, `EACCES` and `EBADF` give `UnauthorizedAccessException`. After `ENXIO` and `ESPIPE` the runtime reads with `read` instead | every read in `Host` |
| `array[..length]` in the reader made the binary 276 KB larger. `array.AsSpan(0, length).ToArray()` did not | code size |
| `openat2` with `RESOLVE_IN_ROOT` keeps absolute links and `..` inside the root, and it also opens a FIFO and tells nothing about the type. `RESOLVE_BENEATH` refuses such links instead (kernel 7.0, called from Python) | `--host-root` in M1 |
| glibc has a function for `openat2` only [from 2.43 on](https://sourceware.org/git/?p=glibc.git;a=blob;f=NEWS;hb=refs/tags/glibc-2.43). The target has 2.43, but CI builds on 2.39, where the link with `DirectPInvoke` fails | `--host-root` in M1 |

## Kernel interfaces

Read from the kernel sources of 2026-12-28.

| Fact | Affects |
|---|---|
| `/sys/class/drm/*/modes` prints mode names without refresh rates. `edid` is world-readable | `graphics.drm_connectors`, `graphics.edid` |
| Refresh rates need the DRM ioctls or the compositor. The get calls need no master, but opening the card while no compositor runs makes the caller master | `graphics.display_modes` |
| i915 limits HDMI on this GPU generation to a TMDS clock of 300 MHz: 3840x2160 at 30 Hz fits, at 60 Hz it does not | end-to-end scenario |
| Listing Btrfs subvolumes through the tree search needs `CAP_SYS_ADMIN`. The info call for one subvolume and `/sys/fs/btrfs` do not | `btrfs.*` |

## Hardware

Lenovo's [specification](https://psref.lenovo.com/syspool/Sys/PDF/ThinkPad/ThinkPad_X1_Carbon_7th_Gen/ThinkPad_X1_Carbon_7th_Gen_Spec.PDF) for the X1 Carbon 7th Gen lists HDMI 1.4b with up to 4K at 24 Hz. In use, the laptop reached 3840x2160 at 30 Hz over HDMI. The specification also lists Thunderbolt with up to 5K at 60 Hz. The example problem of the brief (4K over HDMI) can therefore end with "no repair possible". The end-to-end test needs a second scenario that has one.

## Inference

llama.cpp at `b13809`, built with the options in [M4](../../prompts/M4-local-inference.prompt.md). Tested with a tiny model with random weights, so nothing here says anything about quality.

| Fact | Affects |
|---|---|
| The one-shot tool is `llama-completion`. `llama-cli` is now part of the server build | ADR-0006 |
| `--log-disable` also suppresses the generated text, with exit code 0. `--verbosity 1` keeps stderr quiet and the text on stdout | M4 |
| The binary keeps an HTTP client (cpp-httplib) also without server and TLS. With `--offline` it made no network call | M4, T7 |
| The text ends with `[end of text]` after the JSON | M4 |
| When `--predict` is reached, the JSON is cut off and the exit code is still 0 | M4 |
| The schema constraint works inside the sandbox with a seccomp filter that denies `socket` | M4 |
| The official [Qwen3-1.7B GGUF](https://huggingface.co/Qwen/Qwen3-1.7B-GGUF) has Q8_0 only (1.83 GB). Q4_K_M means a third party or our own quantization | ADR-0006, ADR-0019 |
| Qwen3 thinks by default. With 512 output tokens the thinking has to be off | M4 |
| [Qwen3.5](https://huggingface.co/Qwen/Qwen3.5-2B) has newer models of the same size (0.8B, 2B, Apache 2.0) | benchmark candidates |
| By default, `llama-completion` replaces escapes such as `\n`, `\"` and `\\` in the prompt, also in a prompt from `--file`. So `\"` in a JSON string becomes `"` and ends the string. `--no-escape` turns this off. Source: `common/common.h` line 603 and `common/arg.cpp` lines 990 to 993 at `b13809`. The run is from the [first validation of PR #9](https://github.com/felegy/local-ai-diagnostics/pull/9#issuecomment-8294551256) and was not repeated | M4, T4 |
| `llama-completion` reads special tokens anywhere in the prompt, also in foreign text. Source: `tools/completion/completion.cpp` line 279 at `b13809`. In the test with `llama-tokenize`, `<\|im_start\|>` became a control token; written as `\u003c\|im_start\|>`, it stayed ordinary text. The test used `ggml-vocab-qwen35.gguf` (151936 tokens, the first 151643 identical to those of Qwen2), not the real Qwen 3.5 vocabulary. It demonstrates the mechanism, not the behavior of the real Qwen 3.5 tokenizer. The test is from the [first validation of PR #9](https://github.com/felegy/local-ai-diagnostics/pull/9#issuecomment-8294551256), was not repeated, and is qualified by [E1](https://github.com/felegy/local-ai-diagnostics/pull/9#issuecomment-8307647577) | M4, T4 |

## Not verified

- why the identifier of the HDMI converter chip is sometimes garbled, and how often this happens
