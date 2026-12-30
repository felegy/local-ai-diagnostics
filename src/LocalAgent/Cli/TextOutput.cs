using System.Globalization;
using System.Text;

namespace LocalAgent.Cli;

/// <summary>
/// The writer for stdout and stderr. It always writes UTF-8 without a byte order mark. The writers of Console take the encoding
/// from the locale, so LC_ALL could change the bytes or silently replace a letter.
/// </summary>
internal static class TextOutput
{
    public static TextWriter Over(Stream stream) =>
        new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)) { AutoFlush = true, NewLine = "\n" };

    /// <summary>
    /// The writer for a standard descriptor. Call it for all descriptors before the first stream is opened: an open stream holds
    /// a copy of its descriptor, and the copy takes the lowest free number. After "&gt;&amp;-" that is stdout, so without this
    /// look the output would go to stderr and count as written.
    /// </summary>
    public static Func<TextWriter> ForDescriptor(int descriptor, Func<Stream> open, string descriptors = "/proc/self/fd/")
    {
        // A descriptor that cannot be seen counts as closed, also when /proc is missing. There is no fallback.
        var visible = File.Exists(string.Create(CultureInfo.InvariantCulture, $"{descriptors}{descriptor}"));
        return () => visible ? Over(open()) : new ClosedWriter();
    }
}
