using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

/// <summary>
/// Writes the JSON schema of a contract type from the same metadata and attributes that <see cref="ContractReader"/> reads
/// (ADR-0042). It is part of the tests, because the program does not need a schema at run time. Whatever it does not know is an
/// error: a schema that leaves something out looks complete.
/// </summary>
internal static class SchemaWriter
{
    // The order of the keywords in a schema. A keyword that is not here is not written.
    private static readonly string[] Keywords =
    [
        "$schema", "$id", "title", "type", "const", "properties", "required", "additionalProperties", "items", "minItems", "maxItems",
        "minLength", "maxLength", "pattern", "description",
    ];

    // The relaxed encoder keeps a backtick as it is. The file is not put into HTML.
    private static readonly JsonSerializerOptions Layout = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <exception cref="NotSupportedException">The contract has something that this writer does not know.</exception>
    public static string Write(JsonTypeInfo contract, string id, string title)
    {
        var options = new JsonSchemaExporterOptions { TreatNullObliviousAsNonNullable = true, TransformSchemaNode = Transform };
        var schema = contract.GetJsonSchemaAsNode(options).AsObject();
        schema.Add("$schema", "https://json-schema.org/draft/2020-12/schema");
        schema.Add("$id", id);
        schema.Add("title", title);
        return Ordered(schema).ToJsonString(Layout) + "\n";
    }

    // The exporter calls this for the inner nodes first. So the items of a list are done when the list comes.
    private static JsonObject Transform(JsonSchemaExporterContext context, JsonNode node)
    {
        var type = context.TypeInfo;
        var name = TypeName(type);
        if (type.Kind == JsonTypeInfoKind.Object)
        {
            // A contract record. An attribute on it can change what the serializer accepts.
            RefuseUnknownAttributes(type.Type.GetCustomAttributes(inherit: false), $"the type {type.Type.Name}");
        }

        var exported = node as JsonObject ?? throw Unknown($"the exporter gave no object for the type {type.Type.Name}");
        if (exported.ContainsKey("$ref"))
        {
            throw Unknown($"a reference to another part of the schema, for the type {type.Type.Name}");
        }

        // The type is what the reader expects. The exporter adds "null" for an optional member, but the reader refuses null.
        var exportedTypes = exported["type"] switch
        {
            JsonArray several => several.Select(t => t!.GetValue<string>()).Where(t => t != "null").ToList(),
            { } one => [one.GetValue<string>()],
            null => [],
        };
        if (exportedTypes is not [var only] || only != name)
        {
            throw Unknown($"the exporter does not give the type '{name}' for {type.Type.Name}");
        }

        var schema = new JsonObject { ["type"] = name };
        if (type.Kind == JsonTypeInfoKind.Object)
        {
            schema.Add("properties", exported["properties"]?.DeepClone() ?? new JsonObject());
            if (exported["required"] is { } required)
            {
                schema.Add("required", required.DeepClone());
            }

            // The reader refuses each field that the contract does not have.
            schema.Add("additionalProperties", false);
        }
        else if (type.Kind == JsonTypeInfoKind.Enumerable)
        {
            schema.Add("items", exported["items"]?.DeepClone() ?? throw Unknown($"a list without items, {type.Type.Name}"));
        }

        if (context.PropertyInfo is { } property)
        {
            AddAttributes(schema, property);
        }

        return schema;
    }

    // The same types as in ContractReader.CheckType.
    private static string TypeName(JsonTypeInfo type) => type.Kind switch
    {
        JsonTypeInfoKind.Object => "object",
        JsonTypeInfoKind.Enumerable => "array",
        _ when type.Type == typeof(JsonObject) => "object",
        _ when type.Type == typeof(string) => "string",
        _ when type.Type == typeof(bool) => "boolean",
        _ when type.Type == typeof(int) => "integer",
        _ => throw Unknown($"the type {type.Type}"),
    };

    private static void AddAttributes(JsonObject schema, JsonPropertyInfo property)
    {
        var provider = property.AttributeProvider ?? throw Unknown($"no attributes for the field {property.Name}");
        var attributes = provider.GetCustomAttributes(inherit: false);
        RefuseUnknownAttributes(
            attributes.Where(a => a is not (ContractRuleAttribute or SchemaDescriptionAttribute)), $"the field {property.Name}");

        foreach (var attribute in attributes)
        {
            if (attribute is SchemaDescriptionAttribute description)
            {
                schema.Add("description", description.Text);
            }
            else if (attribute is ContractRuleAttribute { EachItem: false } rule)
            {
                AddRule(schema, rule, property.Name);
            }
            else if (attribute is ContractRuleAttribute itemRule)
            {
                if ((string?)schema["type"] != "array")
                {
                    throw Unknown($"{itemRule.GetType().Name} is for each item, but {property.Name} is not a list");
                }

                AddRule(schema["items"]!.AsObject(), itemRule, property.Name);
            }
        }
    }

    // Add, and not the indexer: two rules that need the same keyword would otherwise leave only one of them in the schema.
    private static void AddRule(JsonObject schema, ContractRuleAttribute rule, string field)
    {
        var type = (string)schema["type"]!;
        switch (rule)
        {
            case ContractVersionAttribute version when type == "integer":
                schema.Add("const", version.Version);
                break;
            case TextLengthAttribute length when type == "string":
                schema.Add("minLength", length.Min);
                schema.Add("maxLength", length.Max);
                break;
            case ItemCountAttribute count when type == "array":
                schema.Add("minItems", count.Min);
                schema.Add("maxItems", count.Max);
                break;
            case PatternAttribute pattern when type == "string":
                schema.Add("pattern", SchemaPattern(pattern.Pattern));
                break;
            default:
                throw Unknown($"{rule.GetType().Name} on the field {field} with the type '{type}'");
        }
    }

    /// <summary>
    /// A JSON schema reads a pattern as ECMA-262 does. There is no \z, and $ is the end of the text. Only a part of the syntax
    /// means the same in .NET, so the rest is refused: a $ in the middle, a group that starts with (?, an escape of a letter or a
    /// digit such as \d, and a dot outside of brackets.
    /// </summary>
    internal static string SchemaPattern(string pattern)
    {
        if (!pattern.StartsWith('^') || !pattern.EndsWith(@"\z", StringComparison.Ordinal))
        {
            throw Unknown($"a pattern that does not cover the whole text: {pattern}");
        }

        var body = pattern[1..^2];
        var inBrackets = false;
        for (var i = 0; i < body.Length; i++)
        {
            switch (body[i])
            {
                case '\\' when i + 1 < body.Length && !char.IsAsciiLetterOrDigit(body[i + 1]):
                    i++;
                    break;
                case '[':
                    inBrackets = true;
                    break;
                case ']':
                    inBrackets = false;
                    break;
                case '\\':
                case '$':
                case '.' when !inBrackets:
                case '(' when i + 1 < body.Length && body[i + 1] == '?':
                    throw Unknown($"a pattern that can mean something else in a JSON schema: {pattern}");
            }
        }

        return $"^{body}$";
    }

    // The compiler adds attributes about nullability. Every other attribute can change what is accepted.
    private static void RefuseUnknownAttributes(IEnumerable<object> attributes, string place)
    {
        var unknown = attributes.FirstOrDefault(a => a.GetType().Namespace != "System.Runtime.CompilerServices");
        if (unknown is not null)
        {
            throw Unknown($"the attribute {unknown.GetType().Name} on {place}");
        }
    }

    private static JsonObject Ordered(JsonObject schema)
    {
        var unknown = schema.Select(p => p.Key).Except(Keywords, StringComparer.Ordinal).FirstOrDefault();
        if (unknown is not null)
        {
            throw Unknown($"the keyword {unknown}");
        }

        var ordered = new JsonObject();
        foreach (var keyword in Keywords)
        {
            if (schema[keyword] is not { } value)
            {
                continue;
            }

            ordered.Add(keyword, keyword switch
            {
                // The names below "properties" are fields, not keywords. They keep the order of the record.
                "properties" => new JsonObject(value.AsObject().Select(
                    p => KeyValuePair.Create(p.Key, (JsonNode?)Ordered(p.Value!.AsObject())))),
                "items" => Ordered(value.AsObject()),
                _ => value.DeepClone(),
            });
        }

        return ordered;
    }

    private static NotSupportedException Unknown(string what) => new($"The schema writer does not know this: {what}.");
}
