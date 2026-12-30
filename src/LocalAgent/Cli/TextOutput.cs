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
}
