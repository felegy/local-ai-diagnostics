using System.ComponentModel;
using System.Text;
using LocalAgent.Cli;

namespace LocalAgent.Tests;

public class WriteFailureTests
{
    private const string CannotWrite = "local-agent: cannot write the output.\n";

    // A full disk gives IOException. A closed descriptor gives UnauthorizedAccessException.
    public static TheoryData<bool> Failures => [false, true];

    private static Exception Failure(bool closed) =>
        closed ? new UnauthorizedAccessException("secret path") : new IOException("secret path");

    private sealed class FailingWriter(Exception failure) : TextWriter
    {
        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value) => throw failure;
    }

    private static StringWriter Text() => new() { NewLine = "\n" };

    private static int Run(Func<TextWriter> output, Func<TextWriter> error, params string[] args) =>
        CommandLine.Run(CommandTable.Product, args, output, error);

    [Theory]
    [MemberData(nameof(Failures))]
    public void A_failed_write_to_the_output_ends_with_code_1_and_no_text_of_the_exception(bool closed)
    {
        using var error = Text();

        var code = Run(() => new FailingWriter(Failure(closed)), () => error, "--help");

        Assert.Equal(1, code);
        Assert.Equal(CannotWrite, error.ToString());
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public void An_output_that_cannot_be_opened_ends_with_code_1(bool closed)
    {
        using var error = Text();

        var code = Run(() => throw Failure(closed), () => error, "--version");

        Assert.Equal(1, code);
        Assert.Equal(CannotWrite, error.ToString());
    }

    [Fact]
    public void Wrong_usage_keeps_code_2_when_the_output_cannot_be_opened()
    {
        using var error = Text();

        Assert.Equal(2, Run(() => throw Failure(true), () => error, "--nope"));
        Assert.StartsWith("local-agent: unknown option", error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--nope")]
    [InlineData("nope")]
    [InlineData]
    public void Wrong_usage_keeps_code_2_when_the_message_cannot_be_written(params string[] args)
    {
        using var output = Text();

        Assert.Equal(2, Run(() => output, () => new FailingWriter(Failure(false)), args));
        Assert.Equal(2, Run(() => output, () => throw Failure(true), args));
    }

    [Fact]
    public void Too_few_free_descriptors_are_a_failed_write_and_not_a_bug()
    {
        // What the console code of the runtime throws at the first write when it cannot copy a descriptor (EMFILE).
        var failure = new Win32Exception(24);
        using var output = Text();
        using var error = Text();

        Assert.Equal(1, Run(() => new FailingWriter(failure), () => error, "--version"));
        Assert.Equal(CannotWrite, error.ToString());
        Assert.Equal(1, Run(() => new FailingWriter(failure), () => new FailingWriter(failure), "--version"));
        Assert.Equal(2, Run(() => output, () => new FailingWriter(failure), "--nope"));
    }

    [Fact]
    public void A_command_that_succeeds_does_not_need_the_error_stream()
    {
        using var output = Text();

        Assert.Equal(0, Run(() => output, () => throw Failure(true), "--version"));
        Assert.StartsWith("local-agent ", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Two_failed_streams_end_with_code_1()
    {
        var code = Run(() => new FailingWriter(Failure(false)), () => new FailingWriter(Failure(false)), "--help");

        Assert.Equal(1, code);
    }

    [Fact]
    public void A_bug_ends_with_code_1_also_when_the_message_cannot_be_written()
    {
        var table = CommandTable.Product with
        {
            Commands = [new Command("probe", "A command of the tests.", [], _ => throw new InvalidOperationException())],
        };
        using var output = Text();

        var code = CommandLine.Run(table, ["probe"], () => output, () => new FailingWriter(Failure(false)));

        Assert.Equal(1, code);
    }
}
