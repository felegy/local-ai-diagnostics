using System.Text.Json;
using LocalAgent.Documents;
using LocalAgent.Host;

namespace LocalAgent.Cli;

/// <summary>validate: reads a plan file and says if it is well formed. It does not look at the registry yet.</summary>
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
            return Fail(invocation, ExitCodes.Usage, new(Unreadable,
                $"The path '{ForeignText.ForTerminal(path)}' cannot be used. It is empty, or it has a NUL character, the character "
                    + "U+FFFD or bytes that are not UTF-8. Rename the file."));
        }

        var file = FileReader.Read(path, PlanReader.MaxBytes);
        if (file.Error == FileReadError.TooLarge)
        {
            return Refuse(invocation, PlanReader.TooLarge());
        }

        if (file.Bytes is not { } bytes)
        {
            var shown = ForeignText.ForTerminal(path);
            return Fail(invocation, ExitCodes.Usage, file.Error switch
            {
                FileReadError.Missing => new(NotFound, $"The file '{shown}' does not exist."),
                FileReadError.NotRegularFile => new(NotRegular, $"'{shown}' is not a regular file."),
                FileReadError.Denied => new(Unreadable, $"The file '{shown}' cannot be read. Permission is denied."),
                _ => new ErrorDetail(Unreadable, $"The file '{shown}' cannot be read."),
            });
        }

        if (!PlanReader.TryRead(bytes, out var document, out var error))
        {
            return Refuse(invocation, error);
        }

        Accept(invocation, document.Plan);
        return ExitCodes.Done;
    }

    private static void Accept(Invocation invocation, DiagnosticPlan plan)
    {
        var output = invocation.Output;
        if (invocation.Json)
        {
            var steps = new ValidateStep[plan.Collect.Count];
            for (var i = 0; i < steps.Length; i++)
            {
                steps[i] = new(plan.Collect[i].Tool, plan.Collect[i].Optional);
            }

            var reply = new ValidateReply(plan.Diagnostic.Id, steps, ToolsChecked: false);
            output.WriteLine(JsonSerializer.Serialize(reply, CliJson.Default.ValidateReply));
            return;
        }

        output.WriteLine($"Plan '{ForeignText.ForTerminal(plan.Diagnostic.Id)}' is well formed.");
        output.WriteLine("Steps:");
        for (var i = 0; i < plan.Collect.Count; i++)
        {
            var step = plan.Collect[i];
            output.WriteLine($"  {i + 1}. {ForeignText.ForTerminal(step.Tool)}{(step.Optional ? " (optional)" : "")}");
        }

        output.WriteLine("The tools were not compared with the registry. So this does not say that the plan can run.");
    }

    private static int Refuse(Invocation invocation, DocumentError error) =>
        Fail(invocation, ExitCodes.DocumentRefused, new(error.Code, error.Message, error.Line, error.Column));

    private static int Fail(Invocation invocation, int code, ErrorDetail detail)
    {
        CommandLine.Tell(invocation.Error, writer => writer.WriteLine(
            invocation.Json
                ? JsonSerializer.Serialize(new ErrorReply(detail), CliJson.Default.ErrorReply)
                : detail.Line is null
                    ? $"local-agent: {detail.Code}: {detail.Message}"
                    : $"local-agent: {detail.Code} at line {detail.Line}, column {detail.Column}: {detail.Message}"));
        return code;
    }
}
