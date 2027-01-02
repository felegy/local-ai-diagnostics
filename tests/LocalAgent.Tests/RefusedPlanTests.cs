using System.Reflection;
using System.Text.RegularExpressions;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

public class RefusedPlanTests
{
    private const int MaxAllocated = 16 * 1024 * 1024;

    public static TheoryData<string, string, int, int> Cases()
    {
        var data = new TheoryData<string, string, int, int>();
        foreach (var (file, code, line, column) in PlanCorpus.Refused)
        {
            data.Add(file, code, line, column);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void A_refused_plan_has_its_code_and_position(string file, string code, int line, int column)
    {
        var error = PlanCorpus.Refuse(PlanCorpus.ReadRefused(file));

        Assert.Equal((code, line, column), (error.Code, error.Line, error.Column));
    }

    [Fact]
    public void Every_refused_file_is_in_the_table_once()
    {
        var files = Directory.EnumerateFiles(Path.Combine(PlanCorpus.Root, "refused")).Select(f => Path.GetFileName(f)!);

        Assert.Equal(files.Order(StringComparer.Ordinal), PlanCorpus.Refused.Select(r => r.File).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Every_error_code_has_a_refused_plan()
    {
        var codes = typeof(ErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (string)f.GetRawConstantValue()!).ToList();

        Assert.All(codes, code => Assert.Matches(new Regex(@"^plan\.[a-z]+(_[a-z]+)*\z"), code));

        // The reader does not know the registry, so a plan for this code is in the other table (PlanResolverTests).
        Assert.Contains(PlanCorpus.Unresolved, r => r.Code == ErrorCodes.UnknownCapability);
        Assert.True(codes.Remove(ErrorCodes.UnknownCapability));
        Assert.Equal(codes.Order(StringComparer.Ordinal), PlanCorpus.Refused.Select(r => r.Code).Distinct().Order(StringComparer.Ordinal));
    }

    // Some tools repair such files without a word. Then the case is still refused, or accepted, but for another reason.
    [Fact]
    public void Git_and_editors_did_not_change_the_fragile_files()
    {
        Assert.Equal(PlanReader.MaxBytes + 1, PlanCorpus.ReadRefused("size-64k-plus-1.yaml").Length);
        Assert.Equal(PlanReader.MaxBytes, PlanCorpus.ReadAccepted("size-64k.yaml").Length);
        Assert.True(PlanCorpus.ReadRefused("encoding-bom.yaml").AsSpan().StartsWith((byte[])[0xEF, 0xBB, 0xBF]));
        Assert.Contains((byte)0xFF, PlanCorpus.ReadRefused("encoding-invalid-byte.yaml"));
        Assert.Contains((byte)0, PlanCorpus.ReadRefused("character-nul.yaml"));
        Assert.Equal(6, PlanCorpus.ReadAccepted("crlf.yaml").Count(b => b == '\r'));
        Assert.DoesNotContain((byte)'\n', PlanCorpus.ReadRefused("character-cr-line-ends.yaml"));
        Assert.Contains((byte)'\t', PlanCorpus.ReadAccepted("pretty-with-tabs.json"));
        Assert.NotEqual((byte)'\n', PlanCorpus.ReadAccepted("no-last-line-break.yaml")[^1]);
        Assert.Empty(PlanCorpus.ReadRefused("empty-file.yaml"));
    }

    [Fact]
    public void A_message_is_one_short_line_of_printable_ASCII()
    {
        Assert.All(PlanCorpus.Refused, r =>
        {
            var message = PlanCorpus.Refuse(PlanCorpus.ReadRefused(r.File)).Message;

            Assert.InRange(message.Length, 1, 500);
            Assert.All(message, c => Assert.InRange(c, ' ', '~'));
        });
    }

    [Fact]
    public void A_hostile_field_name_is_escaped_in_the_message()
    {
        var error = PlanCorpus.Refuse(PlanCorpus.ReadRefused("unknown-hostile-name.yaml"));

        Assert.Equal(@"The field '\u001b[2J\u000a\u0027x\u0027' is unknown.", error.Message);
    }

    [Fact]
    public void A_refused_plan_does_not_spend_much_memory()
    {
        Assert.All(PlanCorpus.Refused, r =>
        {
            var bytes = PlanCorpus.ReadRefused(r.File);
            var before = GC.GetAllocatedBytesForCurrentThread();
            PlanCorpus.Refuse(bytes);

            Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, MaxAllocated);
        });
    }

    [Fact]
    public void A_file_above_the_limit_is_refused_before_it_is_decoded()
    {
        var bytes = new byte[64 * 1024 * 1024];
        var before = GC.GetAllocatedBytesForCurrentThread();
        var error = PlanCorpus.Refuse(bytes);

        Assert.Equal(ErrorCodes.TooLarge, error.Code);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 64 * 1024);
    }
}
