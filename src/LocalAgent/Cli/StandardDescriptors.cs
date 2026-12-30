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
}
