using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace LocalAgent.Host;

/// <summary>
/// The only native functions of the program: open and statx from glibc (ADR-0045). A test compares the imports of the compiled
/// program with this list. The numbers are those of Linux on x86-64, the only target.
/// </summary>
internal static class NativeFile
{
    // The names of errno values, as in the manual page errno(3).
    public const int EPERM = 1;
    public const int ENOENT = 2;
    public const int EINTR = 4;
    public const int ENXIO = 6;
    public const int EACCES = 13;
    public const int ENOTDIR = 20;

    /// <summary>How often a call is made again after EINTR. Without an end, a flood of signals could hold the program.</summary>
    public const int Repeats = 8;

    // O_RDONLY is 0. O_NONBLOCK: a FIFO does not wait for a writer. O_NOCTTY: a terminal does not become the terminal of this
    // process. O_CLOEXEC: a child process does not get the descriptor.
    private const int OpenFlags = 0x800 | 0x100 | 0x80000;

    private const int CurrentDirectory = -100; // AT_FDCWD
    private const int EmptyPath = 0x1000; // AT_EMPTY_PATH: ask about the descriptor itself
    private const uint TypeMask = 1; // STATX_TYPE
    private const int FormatBits = 0xF000; // S_IFMT
    private const int RegularFile = 0x8000; // S_IFREG

    // An empty path with its ending zero byte.
    private static readonly byte[] NoPath = [0];

    /// <summary>Asks for the type of the file behind the path, through links. It opens nothing.</summary>
    /// <param name="path">Bytes from <see cref="NativePath.TryEncode"/>.</param>
    /// <param name="regular">If the file is a regular file. False after an error.</param>
    /// <returns>0 or the errno value.</returns>
    public static int IsRegular(byte[] path, out bool regular) => IsRegular(CurrentDirectory, path, 0, out regular);

    /// <summary>Asks for the type of the open file. The answer stays true, because nobody can swap an open file.</summary>
    /// <returns>0 or the errno value.</returns>
    public static int IsRegular(SafeFileHandle handle, out bool regular)
    {
        var error = IsRegular((int)handle.DangerousGetHandle(), NoPath, EmptyPath, out regular);
        // The import takes a number and not the handle, so this keeps the descriptor open during the call.
        GC.KeepAlive(handle);
        return error;
    }

    /// <summary>Opens the path for reading and puts the descriptor into the handle.</summary>
    /// <param name="path">Bytes from <see cref="NativePath.TryEncode"/>.</param>
    /// <param name="handle">An empty handle. It exists before the call, so that no error can lose the descriptor.</param>
    /// <returns>0 or the errno value.</returns>
    public static int Open(byte[] path, SafeFileHandle handle)
    {
        for (var attempt = 0; ; attempt++)
        {
            var descriptor = OpenNative(ref path[0], OpenFlags);
            if (descriptor >= 0)
            {
                Marshal.InitHandle(handle, descriptor);
                return 0;
            }

            var error = Marshal.GetLastPInvokeError();
            if (error != EINTR || attempt == Repeats)
            {
                return error;
            }
        }
    }

    private static int IsRegular(int directory, byte[] path, int flags, out bool regular)
    {
        for (var attempt = 0; ; attempt++)
        {
            if (StatxNative(directory, ref path[0], flags, TypeMask, out var status) == 0)
            {
                // The kernel says which fields it filled. Without the type, the file does not count as regular.
                regular = (status.Mask & TypeMask) != 0 && (status.Mode & FormatBits) == RegularFile;
                return 0;
            }

            var error = Marshal.GetLastPInvokeError();
            if (error != EINTR || attempt == Repeats)
            {
                regular = false;
                return error;
            }
        }
    }

    [DllImport("libc", EntryPoint = "open", ExactSpelling = true, SetLastError = true)]
    private static extern int OpenNative(ref byte path, int flags);

    [DllImport("libc", EntryPoint = "statx", ExactSpelling = true, SetLastError = true)]
    private static extern int StatxNative(int directory, ref byte path, int flags, uint mask, out Status status);

    /// <summary>struct statx of the kernel. It has 256 bytes, and the program needs two fields.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct Status
    {
        [FieldOffset(0)]
        public uint Mask;

        [FieldOffset(28)]
        public ushort Mode;
    }
}
