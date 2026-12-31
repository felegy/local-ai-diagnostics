namespace LocalAgent.Cli;

internal static class Help
{
    public static void Write(CommandTable table, TextWriter output)
    {
        output.WriteLine("LocalAI Diagnostics");
        output.WriteLine();
        output.WriteLine(table.Commands.Count == 0 ? "Usage: local-agent OPTION" : "Usage: local-agent COMMAND [OPTION...]");

        if (table.Commands.Count > 0)
        {
            output.WriteLine();
            output.WriteLine("Commands:");
            var width = table.Commands.Max(c => c.Name.Length);
            foreach (var command in table.Commands)
            {
                output.WriteLine($"  {command.Name.PadRight(width)}  {command.Help}");
                WriteOptions(output, "    ", command.Options);
            }
        }

        output.WriteLine();
        output.WriteLine("Options:");
        var global = table.Options.Select(o => new CommandOption(o.Name, o.Help));
        // Without a command there is nothing that the options of every command could change.
        WriteOptions(output, "  ", [.. global, .. table.Commands.Count > 0 ? table.EveryCommand : []]);
    }

    private static void WriteOptions(TextWriter output, string indent, IReadOnlyList<CommandOption> options)
    {
        var shown = options.Select(o => (Usage: o.ValueName is null ? o.Name : $"{o.Name} {o.ValueName}", o.Help)).ToList();
        var width = shown.Count > 0 ? shown.Max(o => o.Usage.Length) : 0;
        foreach (var (usage, help) in shown)
        {
            output.WriteLine($"{indent}{usage.PadRight(width)}  {help}");
        }
    }
}
