using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Unicode;

namespace LocalAgent.Documents;

/// <summary>The decoded text of a document. It turns an offset into a line and a column.</summary>
internal sealed class DocumentText
{
    private readonly char[] _chars;

    private DocumentText(char[] chars, int length)
    {
        _chars = chars;
        Length = length;
    }

    public int Length { get; }

    public ReadOnlySpan<char> Span => _chars.AsSpan(0, Length);

    public TextReader OpenReader() => new StringReader(new string(Span));

    /// <summary>
    /// Decodes without a replacement for wrong bytes. The error has an offset into the text before the wrong byte, and that text
    /// is always set, so that the caller can find the position.
    /// </summary>
    public static DocumentException? Decode(ReadOnlySpan<byte> utf8, out DocumentText text)
    {
        // UTF-8 never needs more UTF-16 units than bytes.
        var chars = new char[utf8.Length];
        var status = Utf8.ToUtf16(utf8, chars, out _, out var written, replaceInvalidSequences: false);
        text = new DocumentText(chars, written);

        if (text.Span.StartsWith("\uFEFF"))
        {
            return new(ErrorCodes.Encoding, "The file starts with a byte order mark. Save it as UTF-8 without one.", 0);
        }

        if (FindForbidden(text.Span) is { } forbidden)
        {
            var code = ((int)text.Span[forbidden]).ToString("X4", CultureInfo.InvariantCulture);
            return new(ErrorCodes.Character, $"The character U+{code} is not allowed here.", forbidden);
        }

        return status == OperationStatus.Done ? null : new(ErrorCodes.Encoding, "The file is not valid UTF-8.", written);
    }

    /// <summary>
    /// YAML allows only printable characters in a file. The three line separators are printable, but YAML 1.1 ends a line
    /// there and YAML 1.2 does not. YamlDotNet ends the line, and most editors do not. So a step could hide in what looks like a
    /// comment, and the reviewer would not see it. A document that can be read in two ways is refused (ADR-0021).
    /// </summary>
    private static int? FindForbidden(ReadOnlySpan<char> text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var allowed = c is '\t' or '\n' or '\r' or (>= ' ' and <= '~') or (>= '\u00A0' and < '\uFFFE' and not ('\u2028' or '\u2029'));
            if (!allowed)
            {
                return i;
            }
        }

        return null;
    }

    public (int Line, int Column) PositionOf(int offset)
    {
        var line = 1;
        var column = 1;
        var before = Span[..Math.Clamp(offset, 0, Length)];
        for (var i = 0; i < before.Length; i++)
        {
            // The LF of CR LF ends the line, and its CR does not. The look goes into the whole text, not only into the part
            // before the offset.
            if (before[i] == '\n' || (before[i] == '\r' && !(i + 1 < Length && _chars[i + 1] == '\n')))
            {
                line++;
                column = 1;
            }
            else if (!char.IsLowSurrogate(before[i]))
            {
                column++;
            }
        }

        return (line, column);
    }

    /// <summary>The number of Unicode code points, which is how JSON Schema counts characters.</summary>
    public static int CountCharacters(string text)
    {
        var count = 0;
        foreach (var _ in text.EnumerateRunes())
        {
            count++;
        }

        return count;
    }
}
