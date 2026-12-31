# ADR-0045: Native File Open and Type Check

- **Status:** Proposed
- **Date:** 2026-12-31
- **Decision owners:** Project maintainers
- **Related:** refines ADR-0001, ADR-0023, ADR-0039

## Context

`validate` and the reader of slice 1.3 in M1 accept only a regular file and read a limited number of bytes. A FIFO must not block them, and they must not read a device. The managed API of .NET 10 cannot do this: `File.OpenHandle` waits on a FIFO, and no public call tells the type of an open file.

## Decision

- Only the module `Host` imports native functions, with `LibraryImport`. The list has two from glibc: `open` and `statx`.
- The reader has five steps:
  1. Refuse a path that is empty or contains a NUL character.
  2. Ask `statx` for the type behind the path, through links. If it is not a regular file, stop.
  3. Open with exactly `O_RDONLY|O_NONBLOCK|O_NOCTTY|O_CLOEXEC`.
  4. Ask `statx` for the type of the descriptor. This check counts, because the bytes come from there.
  5. Read with managed code, at most one byte more than the limit. Ignore the reported size.
- `DirectPInvoke` for `libc` binds both functions at the start. Otherwise the runtime searches for the library later, also in the directory of the program.
- The calls never create, write or change a file. Each failure becomes our own error: missing, denied, not a regular file, too large, or failed. `EINTR` leads to a fixed number of repeats, then to "failed". There is no fallback to the managed open.
- A test compares the imports of the compiled assembly, by library and name, with this list. It also refuses types that load a library, and `unsafe` in our own sources. A new import needs an ADR that amends this one. For `syscall` or `ioctl` that ADR also lists the allowed numbers, because one name covers many functions.

## Consequences and risks

- The strongest reason against: `LibraryImport` needs `AllowUnsafeBlocks` for the whole project and `System.Runtime.InteropServices` in the list of allowed assemblies. Both stop less than today, and the new test has to replace them.
- A race remains between steps 2 and 3. Somebody who can change a directory in the path can put a device there. The program opens it once with the rights of the operator, and step 4 refuses it unread. The open itself can have an effect in a driver.
- A regular file can still be slow, for example on a network file system. There is no time limit here.
- The decision fits slice 1.3 for the live root. `--host-root` needs an amendment, probably for `openat2`, so that a link cannot lead out of the root. The ioctls of M3 and M6 need one too.
- No data or contract changes. The module table in `overview.md` changes together with the code.

## Alternatives considered

- Only step 4: one call less, but the program opens every device that the path names.
- `O_PATH`, then an open through `/proc/self/fd`: closes the race, but needs `/proc`.
- `DllImport` with a reference to the first byte of the path: needs no `AllowUnsafeBlocks`. But our code must end the path with a zero byte, and a mistake there reads past the buffer.
- Private runtime API: needs reflection, and an update can change it.
- A managed open in a thread with a time limit: the thread stays blocked, and the type stays unknown.
- The plan from stdin: slice 1.3 still needs a reader, and stdin can also be a FIFO or a device.

## Acceptance criteria

- The import test passes. It fails after a third import, `NativeLibrary` or an `unsafe` block is added.
- `readelf --dyn-syms` shows both functions as symbols of glibc, and the binary needs no newer glibc than before.
- The published binary refuses a directory, a FIFO, a socket and a device within a time limit, and `strace` shows no open of them.
- It accepts a file with exactly the limit and refuses one byte more.
- With `strace`, a delayed open and a swapped file end in step 4, and an injected `EINTR` shows the repeats and their end.

## Evidence and limitations

On 2026-12-31 a throwaway copy of the program did steps 2 to 5 under Native AOT, without IL warnings and 32 bytes larger than before. The files above and the race gave the expected result, see [verified facts](../architecture/verified-facts.md#native-file-calls).

Nobody tried the laptop, a network file system or a block device. The effect in a driver is an assumption. A trial listed the imports, but the test that refuses a new one does not exist yet.
