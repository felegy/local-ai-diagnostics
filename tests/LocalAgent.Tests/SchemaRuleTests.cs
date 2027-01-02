using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

// Contract types that only the tests have. Together they use each attribute of the module Documents.
internal sealed record RuleSample(
    [property: TextLength(2, 3)] string? Text = null,
    [property: ItemCount(1, 2), TextLength(2, 3, EachItem = true)] IReadOnlyList<string>? Texts = null,
    [property: DiagnosticId] string? Id = null,
    [property: CapabilityId] string? Tool = null,
    [property: ConnectorName] string? Connector = null,
    [property: SchemaDescription("Only a description.")] string? Described = null);

internal sealed record VersionSample([property: ContractVersion(7)] int Version);

internal sealed record PlainSample(string Name, bool Flag = false, JsonObject? Open = null);

internal sealed record UnknownRuleSample([property: EvenLength] string Name);

internal sealed record ForeignAttributeSample([property: Description("x")] string Name);

internal sealed record UnknownTypeSample(double Ratio);

internal sealed record MisplacedRuleSample([property: TextLength(1, 2)] IReadOnlyList<string> Names);

internal sealed record MisplacedItemRuleSample([property: TextLength(1, 2, EachItem = true)] string Name);

internal sealed record TwoPatternsSample([property: DiagnosticId, CapabilityId] string Name);

internal sealed class EvenLengthAttribute() : ContractRuleAttribute
{
    public override string Code => ErrorCodes.Length;

    public override string? Refuse(JsonNode value) => null;
}

[JsonSerializable(typeof(RuleSample))]
[JsonSerializable(typeof(VersionSample))]
[JsonSerializable(typeof(PlainSample))]
[JsonSerializable(typeof(UnknownRuleSample))]
[JsonSerializable(typeof(ForeignAttributeSample))]
[JsonSerializable(typeof(UnknownTypeSample))]
[JsonSerializable(typeof(MisplacedRuleSample))]
[JsonSerializable(typeof(MisplacedItemRuleSample))]
[JsonSerializable(typeof(TwoPatternsSample))]
internal sealed partial class SampleJson : JsonSerializerContext
{
    // The options of the program, so that the two cannot differ.
    public static SampleJson Strict { get; } = new(new JsonSerializerOptions(ContractJson.Default.Options) { TypeInfoResolver = null });
}

public class SchemaRuleTests
{
    private static string Schema<T>() => SchemaWriter.Write(SampleJson.Strict.GetTypeInfo(typeof(T))!, "urn:test", "Test");

    private static string Member(string field) => JsonNode.Parse(Schema<RuleSample>())!["properties"]![field]!.ToJsonString();

    private static string? Refusal<T>(string json)
        where T : class
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        Assert.Null(DocumentText.Decode(bytes, out var text));
        try
        {
            ContractReader.Read(YamlTreeReader.Read(text), (JsonTypeInfo<T>)SampleJson.Strict.GetTypeInfo(typeof(T))!);
            return null;
        }
        catch (DocumentException e)
        {
            return e.Code;
        }
    }

    [Theory]
    [InlineData("text", """{"type":"string","minLength":2,"maxLength":3}""", "\"ab\"", "\"abcd\"", ErrorCodes.Length)]
    [InlineData("text", """{"type":"string","minLength":2,"maxLength":3}""", "\"abc\"", "\"a\"", ErrorCodes.Length)]
    [InlineData("texts", """{"type":"array","items":{"type":"string","minLength":2,"maxLength":3},"minItems":1,"maxItems":2}""", "[ab]", "[ab, ab, ab]", ErrorCodes.Length)]
    [InlineData("texts", """{"type":"array","items":{"type":"string","minLength":2,"maxLength":3},"minItems":1,"maxItems":2}""", "[ab, ab]", "[]", ErrorCodes.Length)]
    [InlineData("texts", """{"type":"array","items":{"type":"string","minLength":2,"maxLength":3},"minItems":1,"maxItems":2}""", "[abc]", "[abcd]", ErrorCodes.Length)]
    [InlineData("id", """{"type":"string","pattern":"^[a-z0-9][a-z0-9-]{0,62}$"}""", "a-1", "\"a\\n\"", ErrorCodes.Pattern)]
    [InlineData("tool", """{"type":"string","pattern":"^[a-z][a-z0-9]*\\.[a-z][a-z0-9_]*$"}""", "a.b", "ab", ErrorCodes.Pattern)]
    [InlineData("connector", """{"type":"string","pattern":"^card[0-9]{1,3}-[A-Za-z][A-Za-z-]{0,30}-[0-9]{1,3}$"}""", "card1-DP-2", "\"card1-DP-2\\n\"", ErrorCodes.Pattern)]
    public void A_limit_is_in_the_schema_and_the_reader_refuses_what_is_beyond_it(
        string field, string schema, string good, string bad, string code)
    {
        Assert.Equal(schema, Member(field));
        Assert.Null(Refusal<RuleSample>($"{field}: {good}"));
        Assert.Equal(code, Refusal<RuleSample>($"{field}: {bad}"));
    }

    [Fact]
    public void A_version_is_in_the_schema_and_the_reader_refuses_another_one()
    {
        Assert.Equal(
            """{"type":"integer","const":7}""", JsonNode.Parse(Schema<VersionSample>())!["properties"]!["version"]!.ToJsonString());
        Assert.Null(Refusal<VersionSample>("version: 7"));
        Assert.Equal(ErrorCodes.UnsupportedVersion, Refusal<VersionSample>("version: 8"));
    }

    [Fact]
    public void A_description_is_in_the_schema_and_checks_nothing()
    {
        Assert.Equal("""{"type":"string","description":"Only a description."}""", Member("described"));
        Assert.Null(Refusal<RuleSample>("described: anything"));
    }

    [Fact]
    public void An_optional_member_has_no_null_and_no_default_and_only_an_open_mapping_takes_other_fields()
    {
        var schema = JsonNode.Parse(Schema<PlainSample>())!;

        Assert.Equal(
            """{"name":{"type":"string"},"flag":{"type":"boolean"},"open":{"type":"object"}}""", schema["properties"]!.ToJsonString());
        Assert.Equal("""["name"]""", schema["required"]!.ToJsonString());
        Assert.False(schema["additionalProperties"]!.GetValue<bool>());
        Assert.Null(Refusal<PlainSample>("{name: a, open: {anything: 1}}"));
        Assert.Equal(ErrorCodes.UnknownField, Refusal<PlainSample>("{name: a, other: 1}"));
        Assert.Equal(ErrorCodes.MissingField, Refusal<PlainSample>("{flag: true}"));
        Assert.Equal(ErrorCodes.Null, Refusal<PlainSample>("{name: a, open: null}"));
    }

    // A new attribute needs a place in RuleSample or VersionSample, and so a case above.
    [Fact]
    public void Every_attribute_of_the_contracts_has_a_sample()
    {
        var all = typeof(ContractRuleAttribute).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && (t.IsSubclassOf(typeof(ContractRuleAttribute)) || t == typeof(SchemaDescriptionAttribute)));
        var used = new[] { typeof(RuleSample), typeof(VersionSample) }
            .SelectMany(t => t.GetProperties())
            .SelectMany(p => p.GetCustomAttributes(inherit: false))
            .Select(a => a.GetType());

        Assert.Empty(all.Except(used));
    }

    [Theory]
    [InlineData(typeof(UnknownRuleSample), "EvenLengthAttribute")]
    [InlineData(typeof(ForeignAttributeSample), "DescriptionAttribute")]
    [InlineData(typeof(UnknownTypeSample), "System.Double")]
    [InlineData(typeof(MisplacedRuleSample), "TextLengthAttribute")]
    [InlineData(typeof(MisplacedItemRuleSample), "not a list")]
    public void The_writer_refuses_what_it_does_not_know(Type contract, string named)
    {
        var error = Assert.Throws<NotSupportedException>(
            () => SchemaWriter.Write(SampleJson.Strict.GetTypeInfo(contract)!, "urn:test", "Test"));

        Assert.Contains(named, error.Message, StringComparison.Ordinal);
    }

    // The schema has one "pattern", so the second one would be lost.
    [Fact]
    public void Two_rules_for_one_keyword_are_an_error()
    {
        Assert.Throws<ArgumentException>(() => Schema<TwoPatternsSample>());
    }

    [Theory]
    [InlineData(@"^a$")]
    [InlineData(@"a\z")]
    [InlineData(@"^\d\z")]
    [InlineData(@"^a.b\z")]
    [InlineData(@"^a$|b\z")]
    [InlineData(@"^(?i)a\z")]
    public void A_pattern_that_a_schema_would_read_in_another_way_is_an_error(string pattern)
    {
        Assert.Throws<NotSupportedException>(() => SchemaWriter.SchemaPattern(pattern));
    }
}
