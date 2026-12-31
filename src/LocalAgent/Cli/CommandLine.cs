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
            // Today a handler only writes. A handler that reads files must turn its own failures into its own errors.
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
    private static void Tell(TextWriter error, Action<TextWriter> message)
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
        Tell(error, w => w.WriteLine($"local-agent: {what} '{ForeignText.ForTerminal(argument)}'. See 'local-agent --help'."));
        return ExitCodes.Usage;
    }
}
