namespace LocalAgent.Cli;

internal static class Help
{
    public static void Write(CommandTable table, TextWriter output)
    {
        output.WriteLine("LocalAI Diagnostics");
        output.WriteLine();
        output.WriteLine(table.Commands.Count == 0 ? "Usage: local-agent OPTION" : "Usage: local-agent COMMAND [ARGUMENT] [OPTION...]");

        if (table.Commands.Count > 0)
        {
            output.WriteLine();
            output.WriteLine("Commands:");
            var width = table.Commands.Max(c => Usage(c).Length);
            foreach (var command in table.Commands)
            {
                output.WriteLine($"  {Usage(command).PadRight(width)}  {command.Help}");
                WriteOptions(output, "    ", command.Options);
            }
        }

        output.WriteLine();
        output.WriteLine("Options:");
        // A loop, not Select: the LINQ form made the Native AOT binary about 285 KB larger.
        var options = new List<CommandOption>();
        foreach (var option in table.Options)
        {
            options.Add(new CommandOption(option.Name, option.Help));
        }

        // Without a command there is nothing that the options of every command could change.
        if (table.Commands.Count > 0)
        {
            options.AddRange(table.EveryCommand);
        }

        WriteOptions(output, "  ", options);
    }

    private static void WriteOptions(TextWriter output, string indent, IReadOnlyList<CommandOption> options)
    {
        var width = 0;
        foreach (var option in options)
        {
            width = Math.Max(width, Usage(option).Length);
        }

        foreach (var option in options)
        {
            output.WriteLine($"{indent}{Usage(option).PadRight(width)}  {option.Help}");
        }
    }

    private static string Usage(Command command) =>
        command.ArgumentName is null ? command.Name : $"{command.Name} {command.ArgumentName}";

    private static string Usage(CommandOption option) =>
        option.ValueName is null ? option.Name : $"{option.Name} {option.ValueName}";
}
