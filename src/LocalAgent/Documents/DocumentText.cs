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
    /// YAML allows only printable characters in a file. Some more are refused, because the reviewer could see other lines than the
    /// program, so that a step hides, for example in what looks like a comment (ADR-0021):
    /// U+0085, U+2028 and U+2029 end a line for YAML 1.1 and for YamlDotNet, but not for YAML 1.2 and most editors.
    /// A CR without LF ends a line for YAML, but some editors and terminals do not show a new line.
    /// The bidirectional controls U+202A to U+202E and U+2066 to U+2069 change the order in which the text is shown.
    /// </summary>
    private static int? FindForbidden(ReadOnlySpan<char> text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var allowed = c switch
            {
                '\r' => i + 1 < text.Length && text[i + 1] == '\n',
                '\t' or '\n' or (>= ' ' and <= '~') => true,
                (>= '\u2028' and <= '\u202E') or (>= '\u2066' and <= '\u2069') => false,
                _ => c is >= '\u00A0' and < '\uFFFE',
            };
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
            // A CR is here only before an LF. No other one passes FindForbidden.
            if (before[i] == '\n')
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

    public DocumentError ErrorOf(DocumentException refused)
    {
        var (line, column) = PositionOf(refused.Offset);
        return new(refused.Code, refused.Message, line, column);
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
