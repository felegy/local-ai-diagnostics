using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

/// <summary>
/// The schema and the reader give the same verdict for the plans of the corpus. The evaluation here knows only the keywords that
/// SchemaWriter writes. It is not an independent validator, and it reads the tree of this program, not the file.
/// </summary>
public class SchemaCorpusTests
{
    // The codes of the contract. Every other code is about bytes or YAML, which a schema does not see.
    private static readonly string[] ContractCodes =
    [
        ErrorCodes.UnsupportedVersion, ErrorCodes.UnknownField, ErrorCodes.MissingField, ErrorCodes.WrongType, ErrorCodes.Length,
        ErrorCodes.Pattern,
    ];

    private static readonly JsonNode Schema = JsonNode.Parse(SchemaTests.PlanSchema())!;

    public static TheoryData<string> Accepted() => [.. PlanCorpus.Accepted];

    public static TheoryData<string> RefusedByContract() =>
        [.. PlanCorpus.Refused.Where(r => ContractCodes.Contains(r.Code)).Select(r => r.File)];

    [Theory]
    [MemberData(nameof(Accepted))]
    public void The_schema_accepts_what_the_reader_accepts(string file)
    {
        Assert.True(Matches(Tree(PlanCorpus.ReadAccepted(file)), Schema));
    }

    [Theory]
    [MemberData(nameof(RefusedByContract))]
    public void The_schema_refuses_what_the_contract_refuses(string file)
    {
        Assert.False(Matches(Tree(PlanCorpus.ReadRefused(file)), Schema));
    }

    private static JsonNode Tree(byte[] bytes)
    {
        Assert.Null(DocumentText.Decode(bytes, out var text));
        return YamlTreeReader.Read(text).Root;
    }

    private static bool Matches(JsonNode value, JsonNode schema)
    {
        var kind = value.GetValueKind();
        return schema.AsObject().All(keyword => keyword.Key switch
        {
            "$schema" or "$id" or "title" or "description" => true,
            "type" => (string)keyword.Value! switch
            {
                "object" => kind == JsonValueKind.Object,
                "array" => kind == JsonValueKind.Array,
                "string" => kind == JsonValueKind.String,
                "boolean" => kind is JsonValueKind.True or JsonValueKind.False,
                "integer" => kind == JsonValueKind.Number,
                var other => throw new InvalidOperationException($"Unknown type {other}."),
            },
            // The keywords below say nothing about a value of another type. The keyword "type" refuses that one.
            "const" => kind != JsonValueKind.Number || value.GetValue<long>() == (long)keyword.Value!,
            "properties" => kind != JsonValueKind.Object || keyword.Value!.AsObject()
                .All(p => !value.AsObject().ContainsKey(p.Key) || Matches(value[p.Key]!, p.Value!)),
            "required" => kind != JsonValueKind.Object || keyword.Value!.AsArray().All(n => value.AsObject().ContainsKey((string)n!)),
            "additionalProperties" when !(bool)keyword.Value! =>
                kind != JsonValueKind.Object || value.AsObject().All(p => schema["properties"]!.AsObject().ContainsKey(p.Key)),
            "items" => kind != JsonValueKind.Array || value.AsArray().All(i => Matches(i!, keyword.Value!)),
            "minItems" => kind != JsonValueKind.Array || value.AsArray().Count >= (int)keyword.Value!,
            "maxItems" => kind != JsonValueKind.Array || value.AsArray().Count <= (int)keyword.Value!,
            "minLength" => kind != JsonValueKind.String || value.GetValue<string>().EnumerateRunes().Count() >= (int)keyword.Value!,
            "maxLength" => kind != JsonValueKind.String || value.GetValue<string>().EnumerateRunes().Count() <= (int)keyword.Value!,
            // In a schema $ is the end of the text. In .NET it also matches before a last line break.
            "pattern" => kind != JsonValueKind.String
                || Regex.IsMatch(value.GetValue<string>(), ((string)keyword.Value!)[..^1] + @"\z", RegexOptions.CultureInvariant),
            var other => throw new InvalidOperationException($"Unknown keyword {other}."),
        });
    }
}
