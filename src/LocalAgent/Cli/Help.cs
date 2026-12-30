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
                foreach (var option in command.Options)
                {
                    output.WriteLine($"    {option.Name}  {option.Help}");
                }
            }
        }

        output.WriteLine();
        output.WriteLine("Options:");
        var optionWidth = table.Options.Max(o => o.Name.Length);
        foreach (var option in table.Options)
        {
            output.WriteLine($"  {option.Name.PadRight(optionWidth)}  {option.Help}");
        }
    }
}
