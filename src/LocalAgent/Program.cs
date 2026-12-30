using LocalAgent.Cli;

return CommandLine.Run(
    CommandTable.Product,
    args,
    TextOutput.Over(Console.OpenStandardOutput()),
    TextOutput.Over(Console.OpenStandardError()));
