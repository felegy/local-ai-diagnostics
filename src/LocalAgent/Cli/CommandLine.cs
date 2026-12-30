namespace LocalAgent.Cli;

internal static class CommandLine
{
    public static int Run(CommandTable table, IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        try
        {
            return Dispatch(table, args, output, error);
        }
        catch (Exception)
        {
            // The text of the exception can hold foreign bytes, so it is not shown.
            error.WriteLine("local-agent: internal error. This is a bug.");
            return ExitCodes.InternalError;
        }
    }

    private static int Dispatch(CommandTable table, IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        if (args.Count == 0)
        {
            error.WriteLine("local-agent: no arguments");
            Help.Write(table, error);
            return ExitCodes.Usage;
        }

        var first = args[0];
        if (FindGlobal(table, first) is { } global)
        {
            return args.Count == 1 ? global.Handler(table, output) : Refuse(error, "unexpected argument", args[1]);
        }

        var command = table.Commands.FirstOrDefault(c => string.Equals(c.Name, first, StringComparison.Ordinal));
        if (command is null)
        {
            return Refuse(error, first.StartsWith('-') ? "unknown option" : "unknown command", first);
        }

        if (args.Count == 2 && FindGlobal(table, args[1]) is { } globalOfCommand)
        {
            return globalOfCommand.Handler(table, output);
        }

        var options = args.Skip(1).ToList();
        foreach (var option in options)
        {
            if (!command.Options.Any(o => string.Equals(o.Name, option, StringComparison.Ordinal)))
            {
                return Refuse(error, option.StartsWith('-') ? "unknown option" : "unexpected argument", option);
            }
        }

        return command.Handler(new Invocation(options, output, error));
    }

    private static GlobalOption? FindGlobal(CommandTable table, string name) =>
        table.Options.FirstOrDefault(o => string.Equals(o.Name, name, StringComparison.Ordinal));

    private static int Refuse(TextWriter error, string what, string argument)
    {
        error.WriteLine($"local-agent: {what} '{ForeignText.ForTerminal(argument)}'. See 'local-agent --help'.");
        return ExitCodes.Usage;
    }
}
