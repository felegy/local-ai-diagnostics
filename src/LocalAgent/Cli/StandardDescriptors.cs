using Microsoft.Win32.SafeHandles;

namespace LocalAgent.Cli;

/// <summary>
/// The descriptors of stdin, stdout and stderr, which are 0, 1 and 2. A caller can close them before it starts the program.
/// Everything that the program opens takes the lowest free number, so it can then stand where a standard stream belongs.
/// </summary>
internal static class StandardDescriptors
{
    /// <summary>
    /// Asks the descriptor itself (fstat). This opens nothing and does not need /proc. A descriptor that gives an error counts
    /// as closed. An open one can still refuse a write, and then the write fails.
    /// </summary>
    public static bool IsOpen(int descriptor)
    {
        using var handle = new SafeFileHandle(descriptor, ownsHandle: false);
        try
        {
            _ = File.GetUnixFileMode(handle);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Opens the root directory once for each closed descriptor, so that nothing else can take its number. The runtime needs
    /// this too: at the first write it copies descriptor 1. If that is closed, the write fails, also a write to stderr.
    /// Call it before the first stream is opened, because the copy that a stream holds takes such a number.
    /// The program must keep the result until it ends, because a handle that is collected closes its descriptor.
    /// </summary>
    /// <remarks>
    /// The usual choice is /dev/null, but a chroot can lack it. The root directory always exists, and a read or a write of it
    /// fails. So a write by mistake cannot count as written. It also costs less: 29 KB in the binary, and File.OpenHandle for
    /// /dev/null costs 91 KB. The enumerator opens the directory when it is created, and nothing reads the entries.
    /// </remarks>
    public static IReadOnlyList<IDisposable> HoldClosed(IReadOnlyList<int> descriptors, string directory = "/")
    {
        // Look at all of them before the first open, because an open takes one of the numbers.
        var closed = descriptors.Count(d => !IsOpen(d));
        var held = new List<IDisposable>(closed);
        try
        {
            while (held.Count < closed)
            {
                held.Add(Directory.EnumerateFileSystemEntries(directory).GetEnumerator());
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The directory cannot be opened, for example because the user may not read it or no descriptor is free. The
            // writers looked at their descriptors before a stream was opened, so no text goes to a wrong stream and the exit
            // code stays correct. Only the message on stderr can be lost.
        }

        return held;
    }
}
