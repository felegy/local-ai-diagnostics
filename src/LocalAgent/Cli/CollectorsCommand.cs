using System.Text.Json;
using LocalAgent.Capabilities;
using LocalAgent.Documents;

namespace LocalAgent.Cli;

/// <summary>collectors list and collectors show: what the registry says. Nothing is collected.</summary>
internal static class CollectorsCommand
{
    // The code of an ID on the command line. A plan with an unknown tool has the code of a document instead.
    private const string Unknown = "capability.unknown";

    public static int List(Invocation invocation)
    {
        var capabilities = CapabilityRegistry.Product.Capabilities;
        var output = invocation.Output;
        if (invocation.Json)
        {
            var reply = new CollectorsReply(
                [.. capabilities.Select(c => new CollectorSummary(c.Id, c.Version, c.Class.Name(), c.Sensitivity.Name(), c.Summary))]);
            output.WriteLine(JsonSerializer.Serialize(reply, CliJson.Default.CollectorsReply));
            return ExitCodes.Done;
        }

        var id = capabilities.Max(c => c.Id.Length);
        var kind = capabilities.Max(c => c.Class.Name().Length);
        var sensitivity = capabilities.Max(c => c.Sensitivity.Name().Length);
        foreach (var c in capabilities)
        {
            output.WriteLine(
                $"{c.Id.PadRight(id)}  {c.Class.Name().PadRight(kind)}  {c.Sensitivity.Name().PadRight(sensitivity)}  {c.Summary}");
        }

        return ExitCodes.Done;
    }

    public static int Show(Invocation invocation)
    {
        var id = invocation.Argument!;
        var registry = CapabilityRegistry.Product;
        if (registry.Find(id) is not { } capability)
        {
            var known = string.Join(", ", registry.Capabilities.Select(c => c.Id));
            return CommandError.Fail(invocation, ExitCodes.Usage, new(
                Unknown, $"The capability '{ForeignText.ForTerminal(id)}' is unknown. Known capabilities: {known}."));
        }

        var parameters = ContractReader.Describe(capability.Params)
            .Select(f => new ParameterReply(f.Name, f.Required, f.Description, PatternOf(f)))
            .ToList();
        var reply = new CollectorReply(
            capability.Id,
            capability.Version,
            capability.Class.Name(),
            capability.Summary,
            capability.Sensitivity.Name(),
            capability.SensitivityReason,
            capability.Reads.Count > 0 ? capability.Reads : null,
            capability.Argv.Count > 0 ? capability.Argv : null,
            parameters,
            LimitsReply.Of(capability.Limits));

        if (invocation.Json)
        {
            invocation.Output.WriteLine(JsonSerializer.Serialize(reply, CliJson.Default.CollectorReply));
        }
        else
        {
            Write(invocation.Output, reply);
        }

        return ExitCodes.Done;
    }

    // A rule that this command cannot show must not be left out. So it ends the command, and a test shows every capability.
    private static string? PatternOf(ContractField field) => field.Rules switch
    {
        [] => null,
        [PatternAttribute pattern] => pattern.Pattern,
        _ => throw new InvalidOperationException($"The rules of the parameter {field.Name} cannot be shown."),
    };

    // Every text here is a text of this program.
    private static void Write(TextWriter output, CollectorReply reply)
    {
        output.WriteLine(reply.Id);
        output.WriteLine($"  version: {reply.Version}");
        output.WriteLine($"  class: {reply.Class}");
        output.WriteLine($"  summary: {reply.Summary}");
        output.WriteLine($"  sensitivity: {reply.Sensitivity}. {reply.SensitivityReason}");
        WriteLines(output, "reads", reply.Reads);
        WriteLines(output, "argv", reply.Argv);
        output.WriteLine(reply.Params.Count == 0 ? "  parameters: none" : "  parameters:");
        foreach (var parameter in reply.Params)
        {
            var description = parameter.Description is null ? "" : $": {parameter.Description}";
            output.WriteLine($"    {parameter.Name} ({(parameter.Required ? "required" : "optional")}){description}");
            if (parameter.Pattern is not null)
            {
                output.WriteLine($"      pattern: {parameter.Pattern}");
            }
        }

        output.WriteLine($"  limits: {reply.Limits.Text}");
    }

    private static void WriteLines(TextWriter output, string name, IReadOnlyList<string>? lines)
    {
        if (lines is null)
        {
            return;
        }

        output.WriteLine($"  {name}:");
        foreach (var line in lines)
        {
            output.WriteLine($"    {line}");
        }
    }
}
