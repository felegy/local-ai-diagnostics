using LocalAgent.Cli;

// Both ForDescriptor calls look at their descriptor here, before Run opens any stream.
return CommandLine.Run(
    CommandTable.Product,
    args,
    TextOutput.ForDescriptor(1, Console.OpenStandardOutput),
    TextOutput.ForDescriptor(2, Console.OpenStandardError));
