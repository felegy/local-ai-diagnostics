using System.Globalization;
using System.Text;

namespace LocalAgent.Cli;

/// <summary>Makes text that came from outside safe to show in a message.</summary>
internal static class ForeignText
{
    private const int Limit = 64;

    /// <summary>
    /// Keeps printable ASCII and writes every other UTF-16 unit as \uXXXX. So no control sequence, line break or
    /// right-to-left override reaches the terminal. A long text is cut.
    /// </summary>
    public static string ForTerminal(string text)
    {
        var shown = new StringBuilder();
        foreach (var c in text.AsSpan(0, Math.Min(text.Length, Limit)))
        {
            if (c == '\\')
            {
                shown.Append(@"\\");
            }
            else if (c is >= ' ' and <= '~')
            {
                shown.Append(c);
            }
            else
            {
                shown.Append(@"\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
            }
        }

        return text.Length > Limit ? shown.Append("...").ToString() : shown.ToString();
    }
}
