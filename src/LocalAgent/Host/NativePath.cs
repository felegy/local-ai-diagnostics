using System.Text;

namespace LocalAgent.Host;

/// <summary>Turns a path into the bytes that a native function needs (ADR-0045).</summary>
internal static class NativePath
{
    /// <summary>
    /// Gives the UTF-8 bytes of the path and one zero byte. Without the zero byte, glibc reads past the end of the buffer, and
    /// no compiler sees that. So every path goes through here.
    /// </summary>
    /// <returns>
    /// False if the bytes can name another file than the operator meant: an empty path, a NUL character (glibc stops there), a
    /// lone surrogate, or U+FFFD, which .NET puts in place of invalid bytes in a file name.
    /// </returns>
    public static bool TryEncode(string path, out byte[] bytes)
    {
        bytes = [];
        if (path.Length == 0)
        {
            return false;
        }

        // EnumerateRunes gives U+FFFD for a lone surrogate too.
        foreach (var rune in path.EnumerateRunes())
        {
            if (rune.Value is 0 or 0xFFFD)
            {
                return false;
            }
        }

        // A new array holds zeros, so the byte after the text is the ending zero byte.
        bytes = new byte[Encoding.UTF8.GetByteCount(path) + 1];
        Encoding.UTF8.GetBytes(path, bytes);
        return true;
    }
}
