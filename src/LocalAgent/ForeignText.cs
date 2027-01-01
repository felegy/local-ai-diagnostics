using System.Globalization;
using System.Text;

namespace LocalAgent;

/// <summary>Makes text that came from outside safe to show in a message.</summary>
internal static class ForeignText
{
    private const int Limit = 64;

    // How much of a long path is its start. The rest of the limit is its end, which has the name of the file.
    private const int PathHead = 24;

    /// <summary>
    /// Keeps printable ASCII and writes every other UTF-16 unit as \uXXXX. So no control sequence, line break or
    /// right-to-left override reaches the terminal. The quote is written as \u0027, because a message puts the text between
    /// quotes and the text must not end them. A backslash is doubled, so that the text cannot fake such a form. A long text
    /// is cut at its end.
    /// </summary>
    public static string ForTerminal(string text)
    {
        var shown = new StringBuilder();
        Append(shown, text.AsSpan(0, Math.Min(text.Length, Limit)));
        return text.Length > Limit ? shown.Append("...").ToString() : shown.ToString();
    }

    /// <summary>
    /// The same for a path, but a long one is cut in the middle: its start and its end, with the name of the file, stay. The
    /// cut is made before the escapes, so none of them is split. A surrogate pair across the cut is left out as a whole.
    /// </summary>
    public static string ForPath(string path)
    {
        if (path.Length <= Limit)
        {
            return ForTerminal(path);
        }

        var head = PathHead;
        if (char.IsSurrogatePair(path, head - 1))
        {
            head--;
        }

        var tail = path.Length - (Limit - PathHead);
        if (char.IsSurrogatePair(path, tail - 1))
        {
            tail++;
        }

        var shown = new StringBuilder();
        Append(shown, path.AsSpan(0, head));
        shown.Append("...");
        Append(shown, path.AsSpan(tail));
        return shown.ToString();
    }

    private static void Append(StringBuilder shown, ReadOnlySpan<char> text)
    {
        foreach (var c in text)
        {
            if (c == '\\')
            {
                shown.Append(@"\\");
            }
            else if (c is >= ' ' and <= '~' && c != '\'')
            {
                shown.Append(c);
            }
            else
            {
                shown.Append(@"\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
            }
        }
    }
}
