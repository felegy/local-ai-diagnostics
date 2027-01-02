using System.Text.Json;
using LocalAgent.Capabilities;
using LocalAgent.Documents;
using LocalAgent.Host;
using LocalAgent.Policy;

namespace LocalAgent.Cli;

/// <summary>validate: reads a plan file and shows what it would run. It opens no file but the plan, and it collects nothing.</summary>
internal static class ValidateCommand
{
    public const string Plan = "--plan";

    // Codes of a plan file that the program cannot read. They are not codes of a document (ErrorCodes).
    private const string NotFound = "file.not_found";
    private const string NotRegular = "file.not_regular";
    private const string Unreadable = "file.unreadable";

    public static int Run(Invocation invocation)
    {
        var path = invocation.Options[Plan]!;

        // The reader also refuses such a path, but only this message tells the operator what to do.
        if (!NativePath.TryEncode(path, out _))
        {
            return CommandError.Fail(invocation, ExitCodes.Usage, new(Unreadable,
                $"The path '{ForeignText.ForPath(path)}' cannot be used. It is empty, or it has a NUL character, the character "
                    + "U+FFFD or bytes that are not UTF-8. Rename the file."));
        }

        var file = FileReader.Read(path, PlanReader.MaxBytes);
        if (file.Error == FileReadError.TooLarge)
        {
            return Refuse(invocation, PlanReader.TooLarge());
        }

        if (file.Bytes is not { } bytes)
        {
            var shown = ForeignText.ForPath(path);
            return CommandError.Fail(invocation, ExitCodes.Usage, file.Error switch
            {
                FileReadError.Missing => new(NotFound, $"The file '{shown}' does not exist."),
                FileReadError.NotRegularFile => new(NotRegular, $"'{shown}' is not a regular file."),
                FileReadError.Denied => new(Unreadable, $"The file '{shown}' cannot be read. Permission is denied."),
                _ => new ErrorDetail(Unreadable, $"The file '{shown}' cannot be read."),
            });
        }

        if (!PlanReader.TryRead(bytes, out var document, out var error)
            || !PlanResolver.TryResolve(document, CapabilityRegistry.Product, out var plan, out error))
        {
            return Refuse(invocation, error);
        }

        Accept(invocation, plan);
        return ExitCodes.Done;
    }

    private static void Accept(Invocation invocation, ResolvedPlan plan)
    {
        var output = invocation.Output;
        if (invocation.Json)
        {
            var steps = new ValidateStep[plan.Steps.Count];
            for (var i = 0; i < steps.Length; i++)
            {
                var step = plan.Steps[i];
                var capability = step.Capability;
                steps[i] = new(
                    capability.Id,
                    step.Optional,
                    capability.Version,
                    capability.Class.Name(),
                    capability.Sensitivity.Name(),
                    capability.Reads,
                    JsonSerializer.SerializeToElement(step.Params, capability.Params),
                    LimitsReply.Of(step.Limits));
            }

            var reply = new ValidateReply(plan.Id, steps, ToolsChecked: true, plan.HighestSensitivity.Name());
            output.WriteLine(JsonSerializer.Serialize(reply, CliJson.Default.ValidateReply));
            return;
        }

        output.WriteLine($"Plan '{ForeignText.ForTerminal(plan.Id)}' is resolved. Nothing was collected.");
        output.WriteLine("Steps:");
        for (var i = 0; i < plan.Steps.Count; i++)
        {
            WriteStep(output, i + 1, plan.Steps[i]);
        }

        output.WriteLine($"Highest sensitivity: {plan.HighestSensitivity.Name()}");
    }

    // The id, the reads and the reason are texts of this program. A parameter comes from the plan.
    private static void WriteStep(TextWriter output, int number, ResolvedStep step)
    {
        var capability = step.Capability;
        output.WriteLine($"  {number}. {capability.Id}{(step.Optional ? " (optional)" : "")}");
        output.WriteLine($"     version: {capability.Version}");
        output.WriteLine($"     class: {capability.Class.Name()}");
        output.WriteLine($"     sensitivity: {capability.Sensitivity.Name()}. {capability.SensitivityReason}");

        var parameters = new List<string>();
        foreach (var parameter in JsonSerializer.SerializeToElement(step.Params, capability.Params).EnumerateObject())
        {
            parameters.Add($"{parameter.Name}={ForeignText.ForTerminal(parameter.Value.ToString())}");
        }

        output.WriteLine($"     parameters: {(parameters.Count == 0 ? "none" : string.Join(", ", parameters))}");
        output.WriteLine("     reads:");
        foreach (var path in capability.Reads)
        {
            output.WriteLine($"       {path}");
        }

        output.WriteLine($"     limits: {LimitsReply.Of(step.Limits).Text}");
    }

    private static int Refuse(Invocation invocation, DocumentError error) =>
        CommandError.Fail(
            invocation, ExitCodes.DocumentRefused, new(error.Code, error.Message, error.Line, error.Column));
}
