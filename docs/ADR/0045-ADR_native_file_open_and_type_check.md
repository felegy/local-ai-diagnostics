# ADR-0045: Native File Open and Type Check

- **Status:** Proposed
- **Date:** 2026-12-31
- **Decision owners:** Project maintainers
- **Related:** refines ADR-0001, ADR-0023, ADR-0039

## Context

`validate` and the reader of slice 1.3 in M1 accept only a regular file and read a limited number of bytes. A FIFO must not block them, and they must not read a device. The managed API of .NET 10 cannot do this: `File.OpenHandle` waits on a FIFO, and no public call tells the type of an open file.

## Decision

- Only the module `Host` imports native functions: `open` and `statx` from glibc, with `DllImport`. The parameters are integers, `ref byte` for the path and `out` for a struct of plain numbers, never a string or a handle. `AllowUnsafeBlocks` stays off, so the compiler refuses unsafe code.
- `DirectPInvoke` for `libc` binds both functions at the start. Otherwise the runtime searches for the library later, also in the directory of the program.
- One helper turns every path into UTF-8 bytes with an ending zero byte. It refuses an empty path, a NUL character, a lone surrogate and U+FFFD. .NET puts U+FFFD in place of invalid bytes in a file name, so such a path can name another file.
- The reader has four steps:
  1. Ask `statx` for the type behind the path, through links. If it is not a regular file, stop.
  2. Open with exactly `O_RDONLY|O_NONBLOCK|O_NOCTTY|O_CLOEXEC`. The `SafeFileHandle` exists before the call and takes the descriptor at once.
  3. Ask `statx` for the type of the descriptor, with a constant empty path. This check counts, because the bytes come from there.
  4. Read with managed code, at most one byte more than the limit. Ignore the reported size.
- Each failure becomes our own error: missing, denied, not a regular file, too large, or failed. `EINTR` leads to a fixed number of repeats, then to "failed". There is no fallback to the managed open.
- A test compares the imports of the compiled assembly, by library and name, with the list. It also refuses types that load a library, and the mark that the compiler sets with `AllowUnsafeBlocks`. A new import needs an ADR that amends this one. For `syscall` or `ioctl` that ADR also lists the allowed numbers, because one name covers many functions.

## Consequences and risks

- The strongest reason against: the ending zero byte is our duty. Without it, glibc reads past the buffer, and no compiler sees that. `System.Runtime.InteropServices` also joins the allowed assemblies, so the new test has to refuse its other ways into native code.
- A race remains between steps 1 and 2. Somebody who can change a directory in the path can put a device there. The program opens it once with the rights of the operator, and step 3 refuses it unread. The open itself can have an effect in a driver.
- A file whose name has invalid UTF-8 or a real U+FFFD cannot be read. The operator has to rename it.
- There is no time limit, and a regular file on a network file system can be slow.
- The decision fits slice 1.3 for the live root. `--host-root` needs an amendment, probably for `openat2`, so that a link cannot lead out of the root. The ioctls of M3 and M6 need one too.
- No data or contract changes. The module table in `overview.md` changes together with the code.

## Alternatives considered

- `LibraryImport`: generated code ends the path with the zero byte, but it needs `AllowUnsafeBlocks` for the whole project.
- Only step 3: one call less, but the program opens every device that the path names.
- `O_PATH`, then an open through `/proc/self/fd`: closes the race, but needs `/proc`.
- Private runtime API: needs reflection.
- A managed open in a thread with a time limit: the thread stays blocked, and the type stays unknown.
- The plan from stdin: slice 1.3 still needs a reader, and stdin can also be a FIFO or a device.

## Acceptance criteria

- The import test fails after a third import, `NativeLibrary` or `AllowUnsafeBlocks` is added. A test of the helper covers the zero byte and each refused path.
- `readelf --dyn-syms` shows both functions as symbols of glibc, and the binary needs no newer glibc than before.
- The published binary refuses a directory, a FIFO, a socket and a device within a time limit, and `strace` shows no open of them. It accepts a file with exactly the limit and refuses one byte more.
- With `strace`, a delayed open and a swapped file end in step 3, and an injected `EINTR` shows the repeats and their end.
- Thousands of refusals after the open do not use up 64 descriptors.

## Evidence and limitations

On 2026-12-31 a throwaway copy of the program did all of this in the decided form under Native AOT, without IL warnings and 4160 bytes larger than before. See [verified facts](../architecture/verified-facts.md#native-file-calls).

Nobody tried the laptop, a network file system or a block device. The effect in a driver is an assumption. A trial listed the imports and saw the mark of the compiler, but the test that refuses them does not exist yet.
