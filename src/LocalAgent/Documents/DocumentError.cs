namespace LocalAgent.Documents;

/// <summary>
/// Why a document was refused. Line and column start at 1. A line ends with LF, CR or CR LF, and a column counts Unicode code
/// points. The message holds no text of a library, and foreign text in it went through <see cref="ForeignText"/>.
/// </summary>
internal sealed record DocumentError(string Code, string Message, int Line, int Column);

/// <summary>Ends the work on a document. It does not leave the module: a reader turns it into a <see cref="DocumentError"/>.</summary>
/// <param name="code">One of <see cref="ErrorCodes"/>.</param>
/// <param name="message">A text of this program, safe to show.</param>
/// <param name="offset">The place in the decoded text, in UTF-16 units.</param>
internal sealed class DocumentException(string code, string message, int offset) : Exception(message)
{
    public string Code { get; } = code;

    public int Offset { get; } = offset;
}
