using System.Buffers;
using System.Globalization;
using System.Text.Json.Nodes;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace LocalAgent.Documents;

/// <summary>
/// Reads the YAML profile of docs/architecture/contracts.md#yaml-profile into JSON nodes. JSON input takes the same way. The limits
/// are checked at each event, before the next one is read, and the open collections are on a list and not on the call stack. So
/// a document cannot make the program use more memory or stack than the limits allow.
/// </summary>
internal sealed class YamlTreeReader
{
    public const int MaxDepth = 8;
    public const int MaxNodes = 2000;
    public const int MaxScalarCharacters = 4096;

    private static readonly SearchValues<char> HexDigits = SearchValues.Create("0123456789abcdefABCDEF");

    private readonly DocumentText _text;
    private readonly DocumentTree _tree;
    private readonly Parser _parser;
    private readonly Stack<Collection> _open = new();
    private int _nodes;
    private int _lastOffset;

    // Everything before this place is in the tree, or it was looked at by CheckSkippedText.
    private int _known;

    private YamlTreeReader(DocumentText text)
    {
        _text = text;
        _tree = new DocumentTree(text);
        _parser = new Parser(text.OpenReader());
    }

    /// <summary>A collection that did not end yet. For a mapping, Key is set between a key and its value.</summary>
    private sealed class Collection(JsonNode node, int offset, bool block, bool hasBrackets)
    {
        public JsonNode Node { get; } = node;

        public bool Block { get; } = block;

        public bool HasBrackets { get; } = hasBrackets;

        public string? Key { get; set; }

        public int KeyOffset { get; set; }

        /// <summary>Where the last key, item or value ended. Before the first one it is the place after the bracket.</summary>
        public int LastEnd { get; set; } = hasBrackets ? offset + 1 : offset;

        public bool HasEntry { get; set; }
    }

    /// <exception cref="DocumentException">The text is not one document of the profile.</exception>
    public static DocumentTree Read(DocumentText text) => new YamlTreeReader(text).Read();

    private DocumentTree Read()
    {
        var documents = 0;
        while (Next() is { } current)
        {
            var offset = OffsetOf(current);
            if (current is DocumentStart or NodeEvent or StreamEnd)
            {
                CheckSkippedText(offset);
            }

            switch (current)
            {
                case DocumentStart when documents > 0:
                    throw new DocumentException(ErrorCodes.MultipleDocuments, "The file has more than one document.", offset);
                case DocumentStart:
                    documents++;
                    break;
                case AnchorAlias:
                    throw new DocumentException(ErrorCodes.Alias, "Anchors and aliases are not allowed.", offset);
                case NodeEvent node:
                    Accept(node, offset);
                    break;
                case MappingEnd or SequenceEnd:
                    Close(offset);
                    break;
                case StreamStart or StreamEnd or DocumentEnd:
                    break;
                default:
                    throw new DocumentException(ErrorCodes.Syntax, "This part of YAML is not supported.", offset);
            }
        }

        return documents > 0 ? _tree : throw new DocumentException(ErrorCodes.Empty, "The file has no document.", 0);
    }

    // The message of the library is dropped, because it can hold text of the document.
    private ParsingEvent? Next()
    {
        try
        {
            return _parser.MoveNext() ? _parser.Current : null;
        }
        catch (YamlException e)
        {
            // For a tab the library names the start of the block, which can be far away. If its wording changes, only this place
            // gets worse, and the corpus shows it.
            if (e.Message.Contains(" tab ", StringComparison.Ordinal) && FindTabInIndentation(_lastOffset, _text.Length) is { } tab)
            {
                throw TabInIndentation(tab);
            }

            // %YAML or %TAG after the document. In a flow collection the sign is only a wrong start of a text.
            var next = SkipSigns(_known, _text.Length);
            if (IsDirective(next) && !(_open.TryPeek(out var open) && !open.Block))
            {
                throw Directive(next);
            }

            throw new DocumentException(ErrorCodes.Syntax, "This is not well-formed YAML.", ToOffset(e.Start));
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // The parser also throws InvalidOperationException, for example for a flow list that goes on at the start of a line, and
            // ArgumentException for the wrong second half of a surrogate pair. Whatever it throws, the document is the reason, and
            // it is refused. These errors have no place. For the pair the text is searched. For the others it is the text after the
            // last node that was read.
            var place = (e is ArgumentException ? FindWrongSurrogatePair(_known) : null) ?? SkipSigns(_known, _text.Length);
            throw new DocumentException(ErrorCodes.Syntax, "The YAML parser cannot read this.", place);
        }
    }

    /// <summary>The start of the quoted text that has the first escape of a high surrogate with an escape of something else after it.</summary>
    private int? FindWrongSurrogatePair(int start)
    {
        var text = _text.Span;
        int? quote = null;
        for (var i = start; i < text.Length; i++)
        {
            if (text[i] == '"')
            {
                quote = i;
            }
            else if (text[i] == '\\')
            {
                if (ReadEscape(i) is >= 0xD800 and <= 0xDBFF && ReadEscape(i + 6) is < 0xDC00 or > 0xDFFF)
                {
                    return quote;
                }

                // The next character belongs to the escape, also if it is a quote or a backslash.
                i++;
            }
        }

        return null;
    }

    /// <summary>The value of an escape such as \uD800, or null if there is none at this place.</summary>
    private int? ReadEscape(int offset) =>
        offset + 6 <= _text.Length && _text.Span[offset..].StartsWith("\\u")
        && int.TryParse(_text.Span.Slice(offset + 2, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;

    /// <summary>
    /// The place of an event. The mapping in [a: 1] has no brackets, and the parser then gives the start of the file. Such a place is
    /// before the last event, so the next text after that is taken instead.
    /// </summary>
    private int OffsetOf(ParsingEvent current)
    {
        var offset = ToOffset(current.Start);
        if (offset < _lastOffset)
        {
            offset = _lastOffset;
            if (current is NodeEvent && _open.TryPeek(out var parent))
            {
                offset = SkipSeparators(parent.LastEnd);
            }
        }

        return _lastOffset = offset;
    }

    private int SkipSeparators(int offset)
    {
        var inComment = false;
        for (; offset < _text.Length; offset++)
        {
            var c = _text.Span[offset];
            inComment = (inComment || c == '#') && c != '\n';
            if (!inComment && c is not (' ' or '\t' or '\n' or '\r' or ','))
            {
                break;
            }
        }

        return offset;
    }

    // At the end of the file the parser can name a place behind the last character.
    private int ToOffset(Mark mark) => (int)Math.Clamp(mark.Index, 0, _text.Length);

    /// <summary>
    /// Looks at the text between two nodes, and before the first and after the last one. The parser drops some text there without an
    /// event, for example a directive that it does not know. A reader of the file would see that text, but the program would not.
    /// So only space, comments, the signs of YAML and the document markers can be there.
    /// </summary>
    private void CheckSkippedText(int end)
    {
        var text = SkipSigns(_known, end);
        if (text < end)
        {
            throw IsDirective(text)
                ? Directive(text)
                : new DocumentException(ErrorCodes.Syntax, "This text does not belong to the document.", text);
        }

        _known = Math.Max(_known, end);
    }

    /// <summary>The first place that is not space, a comment, a sign of YAML or the end marker of a document.</summary>
    private int SkipSigns(int start, int end)
    {
        var text = _text.Span;
        var inComment = false;
        for (var i = start; i < end; i++)
        {
            var c = text[i];
            inComment = c != '\n' && (inComment || (c == '#' && (IsLineStart(i) || text[i - 1] is ' ' or '\t')));
            if (!inComment && IsLineStart(i) && text[i..end].StartsWith("..."))
            {
                i += 2;
            }
            else if (!inComment && c is not (' ' or '\t' or '\r' or '\n' or '-' or '?' or ':' or ',' or '[' or ']' or '{' or '}'))
            {
                return i;
            }
        }

        return end;
    }

    private bool IsLineStart(int offset) => offset == 0 || _text.Span[offset - 1] == '\n';

    private bool IsDirective(int offset) => offset < _text.Length && _text.Span[offset] == '%' && IsLineStart(offset);

    private static DocumentException Directive(int offset) => new(ErrorCodes.Directive, "Directives are not allowed.", offset);

    private void Accept(NodeEvent node, int offset)
    {
        if (!node.Anchor.IsEmpty)
        {
            throw new DocumentException(ErrorCodes.Alias, "Anchors and aliases are not allowed.", offset);
        }

        if (!node.Tag.IsEmpty)
        {
            throw new DocumentException(ErrorCodes.Tag, "Tags are not allowed.", offset);
        }

        if (++_nodes > MaxNodes)
        {
            throw new DocumentException(ErrorCodes.TooManyNodes, $"The document has more than {MaxNodes} nodes.", offset);
        }

        var isBlock = node is MappingStart { Style: MappingStyle.Block } or SequenceStart { Style: SequenceStyle.Block };
        _open.TryPeek(out var parent);
        if (isBlock || parent is { Block: true })
        {
            RefuseTabInIndentation(offset, isBlock);
        }

        if (parent is not null)
        {
            CheckSeparator(parent, node, offset);
        }

        if (parent is { Node: JsonObject mapping, Key: null })
        {
            parent.Key = ReadKey(node, mapping, offset);
            parent.KeyOffset = offset;
            parent.HasEntry = true;
            parent.LastEnd = _known = ToOffset(node.End);
            return;
        }

        switch (node)
        {
            case Scalar scalar:
                Attach(ReadScalar(scalar, offset), offset);
                _known = ToOffset(node.End);
                if (parent is not null)
                {
                    parent.LastEnd = _known;
                }

                break;
            case MappingStart:
                Open(new JsonObject(), isBlock, offset);
                break;
            case SequenceStart:
                Open(new JsonArray(), isBlock, offset);
                break;
            default:
                throw new DocumentException(ErrorCodes.Syntax, "This part of YAML is not supported.", offset);
        }
    }

    /// <summary>
    /// YAML does not allow a tab in the indentation of a block, but YamlDotNet counts it as one column. An editor shows it wider, so
    /// the reviewer could see another structure than the program.
    /// </summary>
    private void RefuseTabInIndentation(int offset, bool isBlock)
    {
        var line = _text.Span[..offset].LastIndexOf('\n') + 1;
        if (FindTabInIndentation(line, offset) is { } tab)
        {
            throw TabInIndentation(tab);
        }

        // "- <tab>key: value": the tab decides the column of the mapping.
        var before = isBlock ? _text.Span[line..offset].IndexOf('\t') : -1;
        if (before >= 0)
        {
            throw TabInIndentation(line + before);
        }
    }

    private static DocumentException TabInIndentation(int offset) =>
        new(ErrorCodes.Syntax, "A tab is not allowed in the indentation.", offset);

    /// <summary>The first tab between the offsets that has only spaces, or nothing, between it and the start of its line.</summary>
    private int? FindTabInIndentation(int start, int end)
    {
        var text = _text.Span;
        var inIndentation = start == 0 || text[start - 1] == '\n';
        for (var i = start; i < end; i++)
        {
            if (inIndentation && text[i] == '\t')
            {
                return i;
            }

            inIndentation = text[i] == '\n' || (inIndentation && text[i] == ' ');
        }

        return null;
    }

    /// <summary>
    /// The parser is too tolerant between two nodes of a flow collection: it accepts {"a""b"} as {"a": "b"}, {"a": {} "b": 1}
    /// without the comma, and [:1] as [1]. So the text between the nodes is compared here: the one separator that belongs there,
    /// space, comments, and the question mark of a key.
    /// </summary>
    private void CheckSeparator(Collection parent, NodeEvent node, int offset)
    {
        var isValue = parent.Key is not null;

        // The parser is strict about blocks, and an empty value has its own error.
        if ((parent.Block && !isValue) || node is Scalar { Value: "", Style: ScalarStyle.Plain })
        {
            return;
        }

        var isKey = !isValue && parent.Node is JsonObject;
        var separator = isValue ? ':' : ',';
        var missing = isValue || parent.HasEntry;
        var inComment = false;
        for (var i = parent.LastEnd; i < offset; i++)
        {
            var c = _text.Span[i];
            inComment = (inComment || c == '#') && c != '\n';
            if (inComment || c is ' ' or '\t' or '\n' or '\r' || (isKey && c == '?'))
            {
                continue;
            }

            if (c != separator || !missing)
            {
                throw new DocumentException(ErrorCodes.Syntax, "This character is not expected here.", i);
            }

            missing = false;
        }

        if (missing)
        {
            throw new DocumentException(ErrorCodes.Syntax, $"A '{separator}' is missing before this.", offset);
        }
    }

    private void Open(JsonNode node, bool block, int offset)
    {
        if (_open.Count == MaxDepth)
        {
            throw new DocumentException(ErrorCodes.TooDeep, $"The document is nested deeper than {MaxDepth} levels.", offset);
        }

        Attach(node, offset);
        var hasBrackets = !block && offset < _text.Length && _text.Span[offset] is '{' or '[';
        _open.Push(new Collection(node, offset, block, hasBrackets));
    }

    private void Close(int offset)
    {
        var closed = _open.Pop();
        if (_open.TryPeek(out var parent))
        {
            // The end event is at the closing bracket. The mapping in [a: 1] has none, so it ends with its last value.
            parent.LastEnd = closed.HasBrackets ? offset + 1 : closed.LastEnd;
        }
    }

    private void Attach(JsonNode node, int offset)
    {
        if (!_open.TryPeek(out var parent))
        {
            _tree.SetRoot(node, offset);
        }
        else if (parent.Node is JsonArray list)
        {
            list.Add(node);
            parent.HasEntry = true;
            _tree.Add(node, offset, offset);
        }
        else
        {
            parent.Node.AsObject().Add(parent.Key!, node);
            _tree.Add(node, parent.KeyOffset, offset);
            parent.Key = null;
        }
    }

    private string ReadKey(NodeEvent node, JsonObject mapping, int offset)
    {
        if (node is not Scalar scalar)
        {
            throw new DocumentException(ErrorCodes.InvalidKey, "A key must be a string, not a list or a mapping.", offset);
        }

        CheckText(scalar, offset);
        if (scalar.Style == ScalarStyle.Plain)
        {
            if (scalar.Value == "<<")
            {
                throw new DocumentException(ErrorCodes.MergeKey, "Merge keys are not allowed.", offset);
            }

            if (IsNull(scalar.Value) || scalar.Value is "true" or "false" || IsInteger(scalar.Value))
            {
                throw new DocumentException(ErrorCodes.InvalidKey, "A key must be a string. Write this key in quotes.", offset);
            }
        }

        if (mapping.ContainsKey(scalar.Value))
        {
            throw new DocumentException(ErrorCodes.DuplicateKey, $"The key '{ForeignText.ForTerminal(scalar.Value)}' occurs twice.", offset);
        }

        return scalar.Value;
    }

    private JsonValue ReadScalar(Scalar scalar, int offset)
    {
        var value = scalar.Value;
        CheckText(scalar, offset);
        if (scalar.Style != ScalarStyle.Plain)
        {
            return JsonValue.Create(value);
        }

        if (IsNull(value))
        {
            throw new DocumentException(ErrorCodes.Null, "Null and an empty value are not allowed. Leave out the field.", offset);
        }

        if (value is "true" or "false")
        {
            return JsonValue.Create(value == "true");
        }

        if (!IsInteger(value))
        {
            return JsonValue.Create(value);
        }

        return long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? JsonValue.Create(number)
            : throw new DocumentException(ErrorCodes.IntegerRange, "The integer does not fit into 64 bits.", offset);
    }

    private void CheckText(Scalar scalar, int offset)
    {
        var value = scalar.Value;
        if (DocumentText.CountCharacters(value) > MaxScalarCharacters)
        {
            throw new DocumentException(ErrorCodes.ScalarTooLong, $"The text is longer than {MaxScalarCharacters} characters.", offset);
        }

        // A NUL in the file was refused before. This one was written as an escape.
        if (value.Contains('\0'))
        {
            throw new DocumentException(ErrorCodes.Character, "The text has an escape for U+0000, which is not allowed.", offset);
        }

        // Inside a flow collection the parser accepts these as the first character, but YAML reserves them.
        if (scalar.Style == ScalarStyle.Plain && value is ['|' or '>' or '%' or '@' or '`', ..])
        {
            throw new DocumentException(ErrorCodes.Syntax, "A text that starts with this character needs quotes.", offset);
        }

        // Other parsers read [a:] and [?] as a mapping with an empty value.
        if (scalar.Style == ScalarStyle.Plain && _open.TryPeek(out var around) && !around.Block && (value == "?" || value.EndsWith(':')))
        {
            throw new DocumentException(ErrorCodes.Syntax, "A text that is a question mark or ends with a colon needs quotes here.", offset);
        }

        if (scalar.Style == ScalarStyle.DoubleQuoted)
        {
            RefuseWrongEscape(offset, ToOffset(scalar.End));
        }
    }

    /// <summary>The parser does not check the digits of the second half of a surrogate pair: it reads \ude0} as some character.</summary>
    private void RefuseWrongEscape(int start, int end)
    {
        var text = _text.Span[..end];
        for (var i = start; i + 1 < text.Length; i++)
        {
            if (text[i] != '\\')
            {
                continue;
            }

            i++;
            var digits = text[i] switch { 'x' => 2, 'u' => 4, 'U' => 8, _ => 0 };
            var rest = text[(i + 1)..];
            if (rest.Length < digits || rest[..digits].ContainsAnyExcept(HexDigits))
            {
                throw new DocumentException(ErrorCodes.Syntax, "The escape does not have the right number of hex digits.", i - 1);
            }
        }
    }

    private static bool IsNull(string value) => value is "" or "~" or "null" or "Null" or "NULL";

    /// <summary>An integer as JSON writes it: no plus sign, no leading zero, no other base.</summary>
    private static bool IsInteger(string value)
    {
        var digits = value.AsSpan(value.StartsWith('-') ? 1 : 0);
        return digits is "0" || (digits.Length > 0 && digits[0] != '0' && !digits.ContainsAnyExceptInRange('0', '9'));
    }
}
