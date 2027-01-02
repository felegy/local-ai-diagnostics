namespace LocalAgent.Cli;

/// <summary>Runs a command and returns the exit code.</summary>
internal delegate int CommandHandler(Invocation invocation);

/// <summary>Runs an option that every command has, and returns the exit code.</summary>
internal delegate int GlobalHandler(CommandTable table, TextWriter output);

/// <param name="ValueName">The name of the value in the help. Null for a flag.</param>
internal sealed record CommandOption(string Name, string Help, string? ValueName = null, bool Required = false);

/// <param name="Name">One word or two, with a space between them. Each word is one argument of the command line.</param>
internal sealed record Command(string Name, string Help, IReadOnlyList<CommandOption> Options, CommandHandler Handler)
{
    /// <summary>The name in the help of the one argument that the command needs. Null if it has none.</summary>
    public string? ArgumentName { get; init; }
}

internal sealed record GlobalOption(string Name, string Help, GlobalHandler Handler);

/// <summary>What a handler gets. The parser checked the whole command line before.</summary>
/// <param name="Options">The options of the command that the caller gave, each with its value. A flag has null.</param>
/// <param name="Json">The caller asked for one JSON object instead of text.</param>
/// <param name="Argument">The argument of a command that has one. It is foreign text.</param>
internal sealed record Invocation(
    IReadOnlyDictionary<string, string?> Options, bool Json, TextWriter Output, TextWriter Error, string? Argument = null);

/// <summary>
/// The one static table of the command line (ADR-0035). Dispatch and --help both come from it. A command is added only by the
/// milestone that implements it: there are no placeholders.
/// </summary>
/// <param name="Options">Options that stand in the place of a command.</param>
internal sealed record CommandTable(IReadOnlyList<Command> Commands, IReadOnlyList<GlobalOption> Options)
{
    public const string Json = "--json";

    /// <summary>The flags that every command takes. They change how a command answers, not what it does.</summary>
    public IReadOnlyList<CommandOption> EveryCommand { get; } = [new(Json, "Print one JSON object instead of text. For every command.")];

    public static CommandTable Product { get; } = new(
        [
            new(
                "validate",
                "Parse, check and resolve a plan. It collects nothing.",
                [new(ValidateCommand.Plan, "The plan file.", ValueName: "FILE", Required: true)],
                ValidateCommand.Run),
            new("collectors list", "List the capabilities that a plan can name.", [], CollectorsCommand.List),
            new("collectors show", "Show all that the program says about one capability.", [], CollectorsCommand.Show)
            {
                ArgumentName = "ID",
            },
        ],
        [
            new("--help", "Show this help.", (table, output) =>
            {
                Help.Write(table, output);
                return ExitCodes.Done;
            }),
            new("--version", "Show the version and the commit.", (_, output) =>
            {
                output.WriteLine("local-agent " + BuildInfo.Version);
                return ExitCodes.Done;
            }),
        ]);
}
