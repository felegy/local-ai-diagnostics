using LocalAgent.Cli;

// All of this comes before Run opens the streams, because an open stream takes the lowest free number. The looks come before
// the hold as a second barrier: a closed stream then gets a writer that always fails. The other order also gives no false
// success, because a held descriptor is open but refuses the write.
var openOutput = TextOutput.ForDescriptor(1, Console.OpenStandardOutput);
var openError = TextOutput.ForDescriptor(2, Console.OpenStandardError);
var held = StandardDescriptors.HoldClosed([0, 1, 2]);

_ = System.Text.Json.JsonSerializer.Serialize(args);
var code = CommandLine.Run(CommandTable.Product, args, openOutput, openError);
GC.KeepAlive(held);
return code;
