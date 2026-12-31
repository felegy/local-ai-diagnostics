using System.Text;

namespace LocalAgent.Cli;

/// <summary>
/// The writer for stdout and stderr. It always writes UTF-8 without a byte order mark. The writers of Console take the encoding
/// from the locale, so LC_ALL could change the bytes or silently replace a letter.
/// </summary>
internal static class TextOutput
{
    public static TextWriter Over(Stream stream) =>
        new StreamWriter(new OutputStream(stream), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)) { AutoFlush = true, NewLine = "\n" };

    /// <summary>
    /// The writer for a standard descriptor. Call it for all descriptors before the first stream is opened: an open stream holds
    /// a copy of its descriptor, and the copy takes the lowest free number. After "&gt;&amp;-" that is stdout, so a later look
    /// could take the copy of stderr for stdout, and the output would go to stderr and count as written.
    /// </summary>
    public static Func<TextWriter> ForDescriptor(int descriptor, Func<Stream> open)
    {
        var isOpen = StandardDescriptors.IsOpen(descriptor);
        return () => isOpen ? Over(open()) : new ClosedWriter();
    }
}
