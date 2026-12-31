namespace LocalAgent.Cli;

/// <summary>The exit codes that exist so far (docs/architecture/cli.md#exit-codes).</summary>
internal static class ExitCodes
{
    public const int Done = 0;
    public const int InternalError = 1;
    public const int Usage = 2;
    public const int DocumentRefused = 3;
}
