using LocalAgent.Documents;

namespace LocalAgent.Tests;

public class SchemaTests
{
    private const string PlanFile = "diagnostic-plan.v1.schema.json";

    internal static string PlanSchema() =>
        SchemaWriter.Write(ContractJson.Default.DiagnosticPlan, "urn:local-agent:schema:diagnostic-plan:v1", "Diagnostic plan v1");

    [Fact]
    public void The_schema_file_of_the_plan_is_the_output_of_the_contract_types()
    {
        var difference = SchemaFile.Check(
            Path.Combine(Repository.Root, "schemas", PlanFile),
            PlanSchema(),
            Environment.GetEnvironmentVariable("UPDATE_SCHEMAS"),
            Environment.GetEnvironmentVariable("CI"));

        Assert.True(difference is null, difference);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "true")]
    [InlineData("0", null)]
    [InlineData("1", "true")]
    [InlineData("1", "TRUE")]
    public void A_different_file_is_reported_and_stays_as_it_is(string? update, string? ci)
    {
        using var file = new TemporaryFile("{\n  \"maxLength\": 500\n}\n");

        var difference = SchemaFile.Check(file.Path, "{\n  \"maxLength\": 400\n}\n", update, ci);

        Assert.NotNull(difference);
        Assert.Contains("-2:   \"maxLength\": 500\n+2:   \"maxLength\": 400\n", difference, StringComparison.Ordinal);
        Assert.Contains(SchemaFile.HowToUpdate, difference, StringComparison.Ordinal);
        Assert.Equal("{\n  \"maxLength\": 500\n}\n", File.ReadAllText(file.Path));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("a\r\n")]
    [InlineData("\uFEFFa\n")]
    public void A_difference_in_bytes_only_is_a_difference(string content)
    {
        using var file = new TemporaryFile(content);

        Assert.NotNull(SchemaFile.Check(file.Path, "a\n", update: null, ci: null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public void With_UPDATE_SCHEMAS_the_file_is_rewritten_outside_of_CI(string? ci)
    {
        using var file = new TemporaryFile("old\n");

        Assert.Null(SchemaFile.Check(file.Path, "new\n", "1", ci));
        Assert.Equal("new\n"u8.ToArray(), File.ReadAllBytes(file.Path));
    }

    private sealed class TemporaryFile : IDisposable
    {
        private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("local-agent-test-");

        public TemporaryFile(string content)
        {
            Path = System.IO.Path.Combine(_directory.FullName, "schema.json");
            File.WriteAllText(Path, content);
        }

        public string Path { get; }

        public void Dispose() => _directory.Delete(recursive: true);
    }
}
