using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace LocalAgent.Documents;

/// <summary>
/// Compares a tree with a contract type and then makes the record. The fields, types and limits come from the metadata that the
/// JSON source generator wrote. The serializer has the same strict options, but its errors have no code and no line. So this
/// check comes first, and the serializer is the second barrier.
/// The depth of the recursion is the depth of the contract type, not of the document.
/// </summary>
internal sealed class ContractReader
{
    private readonly DocumentTree _tree;

    private ContractReader(DocumentTree tree) => _tree = tree;

    /// <exception cref="DocumentException">The tree does not match the contract.</exception>
    public static T Read<T>(DocumentTree tree, JsonTypeInfo<T> contract)
        where T : class
    {
        new ContractReader(tree).Check(tree.Root, contract, [], isItem: false, "");
        try
        {
            return tree.Root.Deserialize(contract) ?? throw new JsonException();
        }
        catch (JsonException)
        {
            // The check above is weaker than the serializer. This is a bug, and the document is refused.
            throw new DocumentException(ErrorCodes.WrongType, SecondBarrier, tree.OffsetOf(tree.Root));
        }
    }

    /// <summary>The mutation test looks for this message, because nobody must ever see it.</summary>
    public const string SecondBarrier = "The document does not match its contract.";

    // The path has only names of the contract and numbers, so a message can show it.
    private void Check(JsonNode node, JsonTypeInfo type, IReadOnlyList<ContractRuleAttribute> rules, bool isItem, string path)
    {
        CheckType(node, type, path);
        foreach (var rule in rules)
        {
            if (rule.EachItem == isItem && rule.Refuse(node) is { } reason)
            {
                throw new DocumentException(rule.Code, $"The value of '{path}' {reason}.", _tree.OffsetOf(node));
            }
        }

        if (type.Kind == JsonTypeInfoKind.Object)
        {
            CheckFields(node.AsObject(), type, path);
        }
        else if (type.Kind == JsonTypeInfoKind.Enumerable)
        {
            var item = type.Options.GetTypeInfo(type.ElementType!);
            var items = node.AsArray();
            for (var i = 0; i < items.Count; i++)
            {
                Check(items[i]!, item, rules, isItem: true, $"{path}[{i}]");
            }
        }
    }

    private void CheckFields(JsonObject node, JsonTypeInfo type, string path)
    {
        // Another version can have other fields, so an error about a field would be misleading there.
        foreach (var property in type.Properties)
        {
            var rules = RulesOf(property);
            if (rules.Any(r => r is ContractVersionAttribute) && node[property.Name] is { } version)
            {
                Check(version, type.Options.GetTypeInfo(property.PropertyType), rules, isItem: false, Join(path, property.Name));
            }
        }

        foreach (var (name, value) in node)
        {
            var property = type.Properties.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal))
                ?? throw new DocumentException(
                    ErrorCodes.UnknownField,
                    $"The field '{ForeignText.ForTerminal(name)}' is unknown{(path.Length > 0 ? $" in '{path}'" : "")}.",
                    _tree.KeyOffsetOf(value!));
            Check(value!, type.Options.GetTypeInfo(property.PropertyType), RulesOf(property), isItem: false, Join(path, name));
        }

        foreach (var property in type.Properties)
        {
            if (IsRequired(property) && !node.ContainsKey(property.Name))
            {
                throw new DocumentException(
                    ErrorCodes.MissingField, $"The field '{Join(path, property.Name)}' is missing.", _tree.OffsetOf(node));
            }
        }
    }

    private void CheckType(JsonNode node, JsonTypeInfo type, string path)
    {
        var kind = node.GetValueKind();
        var (matches, expected) = type.Kind switch
        {
            JsonTypeInfoKind.Object => (kind == JsonValueKind.Object, "a mapping"),
            JsonTypeInfoKind.Enumerable => (kind == JsonValueKind.Array, "a list"),
            _ when type.Type == typeof(JsonObject) => (kind == JsonValueKind.Object, "a mapping"),
            _ when type.Type == typeof(string) => (kind == JsonValueKind.String, "a string"),
            _ when type.Type == typeof(bool) => (kind is JsonValueKind.True or JsonValueKind.False, "true or false"),
            _ when type.Type == typeof(int) => (kind == JsonValueKind.Number, "an integer"),
            _ => throw new InvalidOperationException($"No check for the contract type {type.Type}."),
        };
        if (!matches)
        {
            var subject = path.Length > 0 ? $"The value of '{path}'" : "The document";
            throw new DocumentException(ErrorCodes.WrongType, $"{subject} must be {expected}.", _tree.OffsetOf(node));
        }
    }

    // A limit that the trimmer removed would be a limit that nobody checks. So no metadata is an error, not "no rules".
    private static List<ContractRuleAttribute> RulesOf(JsonPropertyInfo property)
    {
        var attributes = property.AttributeProvider
            ?? throw new InvalidOperationException($"No attributes for the contract field {property.Name}.");
        return [.. attributes.GetCustomAttributes(typeof(ContractRuleAttribute), inherit: false).Cast<ContractRuleAttribute>()];
    }

    private static bool IsRequired(JsonPropertyInfo property) =>
        property.IsRequired || property.AssociatedParameter is { HasDefaultValue: false };

    private static string Join(string path, string name) => path.Length > 0 ? $"{path}.{name}" : name;
}
