using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

public class ContractTests
{
    // In .NET $ also matches before a last line break, so an id with one would pass.
    [Fact]
    public void Every_pattern_covers_the_whole_text()
    {
        var patterns = typeof(PatternAttribute).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(PatternAttribute)))
            .Select(t => ((PatternAttribute)Activator.CreateInstance(t)!).Pattern)
            .ToList();

        Assert.NotEmpty(patterns);
        Assert.All(patterns, p => Assert.StartsWith("^", p, StringComparison.Ordinal));
        Assert.All(patterns, p => Assert.EndsWith(@"\z", p, StringComparison.Ordinal));
    }

    // The contract check comes first and has the better errors. If it ever misses something, these options still refuse it (ADR-0042).
    [Theory]
    [InlineData("""{"version":1,"diagnostic":{"id":"a","description":"b"},"collect":[],"x":1}""")]
    [InlineData("""{"version":1,"version":1,"diagnostic":{"id":"a","description":"b"},"collect":[]}""")]
    [InlineData("""{"version":1,"diagnostic":{"id":"a","description":"b"}}""")]
    [InlineData("""{"version":1,"diagnostic":{"id":"a","description":null},"collect":[]}""")]
    [InlineData("""{"version":"1","diagnostic":{"id":"a","description":"b"},"collect":[]}""")]
    [InlineData("""{"Version":1,"diagnostic":{"id":"a","description":"b"},"collect":[]}""")]
    public void The_serializer_alone_is_strict_too(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, ContractJson.Default.DiagnosticPlan));
    }

    [Fact]
    public void The_metadata_has_the_limits_of_every_field()
    {
        var limits = new List<string>();
        Collect(ContractJson.Default.DiagnosticPlan, "");

        Assert.Equal(
            [
                "version ContractVersion", "diagnostic.id DiagnosticId", "diagnostic.description TextLength", "collect ItemCount",
                "collect.tool CapabilityId", "analysis.questions ItemCount", "analysis.questions TextLength",
            ],
            limits);

        void Collect(JsonTypeInfo type, string path)
        {
            foreach (var property in type.Properties)
            {
                var name = path + property.Name;
                limits.AddRange(property.AttributeProvider!.GetCustomAttributes(typeof(ContractRuleAttribute), false)
                    .Select(a => $"{name} {a.GetType().Name.Replace("Attribute", "", StringComparison.Ordinal)}")
                    .Order(StringComparer.Ordinal));
                var inner = type.Options.GetTypeInfo(property.PropertyType);
                Collect(inner.ElementType is { } item ? type.Options.GetTypeInfo(item) : inner, name + ".");
            }
        }
    }
}
