using System.Runtime.InteropServices;

namespace LocalAgent.Cli;

internal static class CommandLine
{
    /// <summary>
    /// Runs one command line. The streams are opened here, inside the guarded part. So every run ends with an exit code, also
    /// when a stream is closed or full, and no text of an exception is shown: it can hold foreign bytes.
    /// </summary>
    public static int Run(CommandTable table, IReadOnlyList<string> args, Func<TextWriter> openOutput, Func<TextWriter> openError)
    {
        var error = Open(openError);
        try
        {
            var output = Open(openOutput);
            var code = Dispatch(table, args, output, error);
            if (code == ExitCodes.Done)
            {
                output.Flush();
            }

            return code;
        }
        catch (Exception e) when (IsStreamFailure(e))
        {
            // Only a write gets here. A handler that reads a file gets a result and no exception for it, see FileReader.
            Tell(error, w => w.WriteLine("local-agent: cannot write the output."));
            return ExitCodes.InternalError;
        }
        catch (Exception)
        {
            Tell(error, w => w.WriteLine("local-agent: internal error. This is a bug."));
            return ExitCodes.InternalError;
        }
    }

    private static TextWriter Open(Func<TextWriter> open)
    {
        try
        {
            return open();
        }
        catch (Exception e) when (IsStreamFailure(e))
        {
            return new ClosedWriter();
        }
    }

    // .NET reports a full disk as IOException, and a closed descriptor as UnauthorizedAccessException. At the first write, the
    // runtime sets up the console. If no descriptor is free for that, it throws Win32Exception. ExternalException is its base
    // class. It is here instead, because Win32Exception needs one more assembly, and no code of ours throws either of them.
    private static bool IsStreamFailure(Exception e) => e is IOException or UnauthorizedAccessException or ExternalException;

    // A message that cannot be written is lost. It must not change the exit code.
    public static void Tell(TextWriter error, Action<TextWriter> message)
    {
        try
        {
            message(error);
            error.Flush();
        }
        catch (Exception e) when (IsStreamFailure(e))
        {
        }
    }

    private static int Dispatch(CommandTable table, IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        if (args.Count == 0)
        {
            Tell(error, w =>
            {
                w.WriteLine("local-agent: no arguments");
                Help.Write(table, w);
            });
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

        return RunCommand(table, command, args, output, error);
    }

    // The whole line is checked before the handler runs. The first error from the left is reported, then a missing option.
    private static int RunCommand(
        CommandTable table, Command command, IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        var given = new Dictionary<string, string?>(StringComparer.Ordinal);
        var json = false;
        for (var i = 1; i < args.Count; i++)
        {
            var argument = args[i];
            var option = command.Options.Concat(table.EveryCommand)
                .FirstOrDefault(o => string.Equals(o.Name, argument, StringComparison.Ordinal));
            if (option is null)
            {
                return Refuse(error, argument.StartsWith('-') ? "unknown option" : "unexpected argument", argument);
            }

            string? value = null;
            if (option.ValueName is not null)
            {
                // A value that starts with "-" is taken for the next option, so that a forgotten value does not take it.
                if (i + 1 == args.Count || args[i + 1].StartsWith('-'))
                {
                    return Refuse(error, "missing value for option", option.Name);
                }

                value = args[++i];
            }

            if (!given.TryAdd(option.Name, value))
            {
                return Refuse(error, "option given twice", option.Name);
            }

            json |= option.Name == CommandTable.Json;
        }

        if (command.Options.FirstOrDefault(o => o.Required && !given.ContainsKey(o.Name)) is { } missing)
        {
            return Refuse(error, "missing option", missing.Name);
        }

        given.Remove(CommandTable.Json);
        return command.Handler(new Invocation(given, json, output, error));
    }

    private static GlobalOption? FindGlobal(CommandTable table, string name) =>
        table.Options.FirstOrDefault(o => string.Equals(o.Name, name, StringComparison.Ordinal));

    private static int Refuse(TextWriter error, string what, string argument)
    {
        Tell(error, w => w.WriteLine($"local-agent: {what} '{ForeignText.ForTerminal(argument)}'. See 'local-agent --help'."));
        return ExitCodes.Usage;
    }
}
