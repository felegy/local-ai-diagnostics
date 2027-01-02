using System.Globalization;
using System.Text;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

/// <summary>The plans in fixtures/plans. The published binary gets the same files, so no case is made in code.</summary>
internal static class PlanCorpus
{
    public static string Root { get; } = Path.Combine(AppContext.BaseDirectory, "fixtures", "plans");

    public sealed record Refusal(string File, string Code, int Line, int Column);

    public static List<Refusal> Refused { get; } = ReadTable("refused.tsv");

    /// <summary>Plans with a valid form that the registry refuses.</summary>
    public static List<Refusal> Unresolved { get; } = ReadTable("unresolved.tsv");

    private static List<Refusal> ReadTable(string file) =>
        [.. File.ReadLines(Path.Combine(Root, file))
            .Where(line => line.Length > 0 && line[0] != '#')
            .Select(line => line.Split('\t'))
            .Select(cells => new Refusal(cells[0], cells[1], Number(cells[2]), Number(cells[3])))];

    private static int Number(string cell) => int.Parse(cell, CultureInfo.InvariantCulture);

    public static List<string> Accepted { get; } =
        [.. Directory.EnumerateFiles(Path.Combine(Root, "accepted")).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)];

    public static byte[] ReadRefused(string file) => File.ReadAllBytes(Path.Combine(Root, "refused", file));

    public static byte[] ReadUnresolved(string file) => File.ReadAllBytes(Path.Combine(Root, "unresolved", file));

    public static byte[] ReadAccepted(string file) => File.ReadAllBytes(Path.Combine(Root, "accepted", file));

    public static PlanDocument Accept(byte[] bytes)
    {
        Assert.True(PlanReader.TryRead(bytes, out var plan, out var error), error?.ToString());
        Assert.Null(error);
        return plan;
    }

    public static PlanDocument Accept(string text) => Accept(Encoding.UTF8.GetBytes(text));

    public static DocumentError Refuse(byte[] bytes)
    {
        Assert.False(PlanReader.TryRead(bytes, out var plan, out var error));
        Assert.Null(plan);
        return error;
    }
}
