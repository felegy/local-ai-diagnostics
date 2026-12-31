using Microsoft.Win32.SafeHandles;

namespace LocalAgent.Host;

/// <summary>Why a file was not read.</summary>
internal enum FileReadError
{
    /// <summary>The file or a directory in its path does not exist. A link that leads to nothing counts too.</summary>
    Missing,

    /// <summary>The user may not read the file or may not enter a directory in its path.</summary>
    Denied,

    /// <summary>A directory, a FIFO, a socket or a device.</summary>
    NotRegularFile,

    /// <summary>The file has more bytes than the limit.</summary>
    TooLarge,

    /// <summary>
    /// Everything else, for example an error of the disk, or a path that <see cref="NativePath.TryEncode"/> refuses.
    /// </summary>
    Failed,
}

/// <summary>Either the bytes or the error. The other one is null.</summary>
internal readonly record struct FileReadResult
{
    private FileReadResult(byte[]? bytes, FileReadError? error) => (Bytes, Error) = (bytes, error);

    public byte[]? Bytes { get; }

    public FileReadError? Error { get; }

    public static FileReadResult Of(byte[] bytes) => new(bytes, null);

    public static FileReadResult Of(FileReadError error) => new(null, error);
}

/// <summary>Reads a regular file up to a limit. It does not wait for a FIFO and reads nothing from a device (ADR-0045).</summary>
internal static class FileReader
{
    /// <summary>
    /// Follows links. Every path and every file ends in a result, not in an exception. The result does not hold the path. If
    /// a message names it, it must go through <see cref="ForeignText.ForTerminal"/> first.
    /// </summary>
    /// <param name="path">The path from outside.</param>
    /// <param name="limit">The largest number of bytes that is accepted.</param>
    /// <exception cref="ArgumentOutOfRangeException">The limit is negative or no array can hold it. The caller is wrong.</exception>
    public static FileReadResult Read(string path, int limit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limit);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(limit, Array.MaxLength);

        if (!NativePath.TryEncode(path, out var name))
        {
            return FileReadResult.Of(FileReadError.Failed);
        }

        // This look comes first, because the open of a device can have an effect in its driver.
        if (Refusal(NativeFile.IsRegular(name, out var regular), regular) is { } before)
        {
            return FileReadResult.Of(before);
        }

        using var handle = new SafeFileHandle();
        // This look counts, because somebody can swap the file between the first look and the open.
        if (Refusal(NativeFile.Open(name, handle), regular: true) is { } atOpen)
        {
            return FileReadResult.Of(atOpen);
        }

        if (Refusal(NativeFile.IsRegular(handle, out regular), regular) is { } after)
        {
            return FileReadResult.Of(after);
        }

        return ReadOpened(handle, limit);
    }

    private static FileReadError? Refusal(int error, bool regular) => error switch
    {
        0 => regular ? null : FileReadError.NotRegularFile,
        NativeFile.ENOENT or NativeFile.ENOTDIR => FileReadError.Missing,
        NativeFile.EACCES or NativeFile.EPERM => FileReadError.Denied,
        // The open gives this for a socket or for a device without a driver. Only a swapped file gets that far.
        NativeFile.ENXIO => FileReadError.NotRegularFile,
        _ => FileReadError.Failed,
    };

    // The size that the file system reports does not matter: a file in /proc reports 0, and a file can grow.
    private static FileReadResult ReadOpened(SafeFileHandle handle, int limit)
    {
        // One byte more than the limit shows that the file is too large.
        var buffer = new byte[limit + 1];
        var length = 0;
        while (length < buffer.Length)
        {
            int read;
            // Only the read is in here, so that this cannot hide an error of our own code.
            try
            {
                // It can give less than asked. Only 0 is the end.
                read = RandomAccess.Read(handle, buffer.AsSpan(length), length);
            }
            catch (UnauthorizedAccessException)
            {
                // Some files in /proc and /sys can be opened, but the read needs more rights.
                return FileReadResult.Of(FileReadError.Denied);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                // Not only IOException: the runtime makes OperationCanceledException from ECANCELED and
                // ArgumentOutOfRangeException from EFBIG. A file system can give any errno value.
                return FileReadResult.Of(FileReadError.Failed);
            }

            if (read == 0)
            {
                // Not buffer[..length]: that form made the Native AOT binary 276 KB larger.
                return FileReadResult.Of(buffer.AsSpan(0, length).ToArray());
            }

            length += read;
        }

        return FileReadResult.Of(FileReadError.TooLarge);
    }
}
