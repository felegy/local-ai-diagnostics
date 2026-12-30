using LocalAgent.Cli;

// The order matters: look at every descriptor, then hold the closed ones, and only then let Run open the streams.
var openOutput = TextOutput.ForDescriptor(1, Console.OpenStandardOutput);
var openError = TextOutput.ForDescriptor(2, Console.OpenStandardError);
var held = StandardDescriptors.HoldClosed([0, 1, 2]);

var code = CommandLine.Run(CommandTable.Product, args, openOutput, openError);
GC.KeepAlive(held);
return code;
