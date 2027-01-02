using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LocalAgent.Documents;

/// <summary>
/// A limit on a member of a contract type. <see cref="ContractReader"/> runs every rule that it finds, and the schema is written
/// from the same attributes (ADR-0042).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
internal abstract class ContractRuleAttribute : Attribute
{
    /// <summary>The rule is about each item of the list, not about the list.</summary>
    public bool EachItem { get; init; }

    public abstract string Code { get; }

    /// <summary>What is wrong with the value, as the end of a sentence, or null. The type of the value was checked before.</summary>
    public abstract string? Refuse(JsonNode value);
}

/// <summary>The only version that this contract type can read. The reader checks it before all other fields.</summary>
internal sealed class ContractVersionAttribute(int version) : ContractRuleAttribute
{
    public int Version { get; } = version;

    public override string Code => ErrorCodes.UnsupportedVersion;

    public override string? Refuse(JsonNode value) =>
        value.GetValue<long>() == Version ? null : $"is not a version that this program can read. It reads version {Version}";
}

/// <summary>Limits of a text in Unicode code points, as minLength and maxLength in JSON Schema.</summary>
internal sealed class TextLengthAttribute(int min, int max) : ContractRuleAttribute
{
    public int Min { get; } = min;

    public int Max { get; } = max;

    public override string Code => ErrorCodes.Length;

    public override string? Refuse(JsonNode value)
    {
        var length = DocumentText.CountCharacters(value.GetValue<string>());
        return length >= Min && length <= Max ? null : $"must have {Min} to {Max} characters, but it has {length}";
    }
}

internal sealed class ItemCountAttribute(int min, int max) : ContractRuleAttribute
{
    public int Min { get; } = min;

    public int Max { get; } = max;

    public override string Code => ErrorCodes.Length;

    public override string? Refuse(JsonNode value)
    {
        var count = value.AsArray().Count;
        return count >= Min && count <= Max ? null : $"must have {Min} to {Max} items, but it has {count}";
    }
}

/// <summary>
/// A pattern for the whole text. Each pattern is a class of its own, because a generated regex needs no interpreter in the binary,
/// and so the text of the pattern and its code cannot differ. The pattern starts with ^ and ends with \z. In a JSON schema the end
/// is $, which means the same there.
/// </summary>
internal abstract class PatternAttribute(string pattern) : ContractRuleAttribute
{
    public string Pattern { get; } = pattern;

    public override string Code => ErrorCodes.Pattern;

    protected abstract Regex Regex { get; }

    public override string? Refuse(JsonNode value) =>
        Regex.IsMatch(value.GetValue<string>()) ? null : $"does not match the pattern {Pattern}";
}

internal sealed partial class DiagnosticIdAttribute() : PatternAttribute(Text)
{
    private const string Text = @"^[a-z0-9][a-z0-9-]{0,62}\z";

    protected override Regex Regex => Generated();

    [GeneratedRegex(Text, RegexOptions.CultureInvariant)]
    private static partial Regex Generated();
}

internal sealed partial class CapabilityIdAttribute() : PatternAttribute(Text)
{
    private const string Text = @"^[a-z][a-z0-9]*\.[a-z][a-z0-9_]*\z";

    protected override Regex Regex => Generated();

    [GeneratedRegex(Text, RegexOptions.CultureInvariant)]
    private static partial Regex Generated();
}

/// <summary>
/// The name that the kernel gives a display connector: the card, the type and a number. The name becomes a part of a path, so it
/// has no slash, no dot and no wildcard. It starts with "card", so it is never an option.
/// </summary>
internal sealed partial class ConnectorNameAttribute() : PatternAttribute(Text)
{
    private const string Text = @"^card[0-9]{1,3}-[A-Za-z][A-Za-z-]{0,30}-[0-9]{1,3}\z";

    protected override Regex Regex => Generated();

    [GeneratedRegex(Text, RegexOptions.CultureInvariant)]
    private static partial Regex Generated();
}

/// <summary>The description of a member in the schema. It checks nothing.</summary>
[AttributeUsage(AttributeTargets.Property)]
internal sealed class SchemaDescriptionAttribute(string text) : Attribute
{
    public string Text { get; } = text;
}
