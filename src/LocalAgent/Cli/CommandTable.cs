namespace LocalAgent.Cli;

/// <summary>Runs a command and returns the exit code.</summary>
internal delegate int CommandHandler(Invocation invocation);

/// <summary>Runs an option that every command has, and returns the exit code.</summary>
internal delegate int GlobalHandler(CommandTable table, TextWriter output);

internal sealed record CommandOption(string Name, string Help);

internal sealed record Command(string Name, string Help, IReadOnlyList<CommandOption> Options, CommandHandler Handler);

internal sealed record GlobalOption(string Name, string Help, GlobalHandler Handler);

/// <summary>What a handler gets: the options of its command that the caller gave, and where to write.</summary>
internal sealed record Invocation(IReadOnlyList<string> Options, TextWriter Output, TextWriter Error);

/// <summary>
/// The one static table of the command line (ADR-0035). Dispatch and --help both come from it. A command is added only by the
/// milestone that implements it: there are no placeholders.
/// </summary>
internal sealed record CommandTable(IReadOnlyList<Command> Commands, IReadOnlyList<GlobalOption> Options)
{
    public static CommandTable Product { get; } = new(
        [],
        [
            new("--help", "Show this help.", (table, output) =>
            {
                Help.Write(table, output);
                return ExitCodes.Done;
            }),
            new("--version", "Show the version and the commit.", (_, output) =>
            {
                new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp).Dispose();
                output.WriteLine("local-agent " + BuildInfo.Version);
                return ExitCodes.Done;
            }),
        ]);
}
