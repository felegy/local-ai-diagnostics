using System.Text.Json;

namespace LocalAgent.Cli;

/// <summary>How a handler reports an error with a code (docs/architecture/cli.md#options-for-every-command).</summary>
internal static class CommandError
{
    /// <summary>Writes the error to stderr and returns the exit code. The code stays if the message cannot be written.</summary>
    public static int Fail(Invocation invocation, int code, ErrorDetail detail)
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
