using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalAgent.Capabilities;

namespace LocalAgent.Cli;

// What --json prints (docs/architecture/cli.md#options-for-every-command). It is a contract: a caller reads it. The default
// encoder of the writer escapes every character outside of printable ASCII, so no text from outside reaches a terminal as it is.

/// <param name="Plan">The id of the plan.</param>
/// <param name="ToolsChecked">The tools were compared with the registry. An accepted plan always has true.</param>
/// <param name="Sensitivity">The highest one of the steps.</param>
internal sealed record ValidateReply(string Plan, IReadOnlyList<ValidateStep> Steps, bool ToolsChecked, string Sensitivity);

/// <param name="Params">The checked parameters, as the contract of the capability writes them.</param>
internal sealed record ValidateStep(
    string Tool,
    bool Optional,
    int Version,
    string Class,
    string Sensitivity,
    IReadOnlyList<string> Reads,
    JsonElement Params,
    LimitsReply Limits);

/// <summary>The limits of a capability descriptor (docs/architecture/contracts.md#capability-descriptor), with their units.</summary>
internal sealed record LimitsReply(long TimeoutMs, int StdoutLimitBytes, long MemoryLimitBytes, int TasksLimit)
{
    public static LimitsReply Of(CapabilityLimits limits) =>
        new((long)limits.Timeout.TotalMilliseconds, limits.MaxBytes, limits.MaxMemoryBytes, limits.MaxProcesses);

    // A property for people, not a field of the JSON object.
    [JsonIgnore]
    public string Text => string.Create(
        CultureInfo.InvariantCulture,
        $"timeout {TimeoutMs} ms, stdout_limit {StdoutLimitBytes} bytes, memory_limit {MemoryLimitBytes} bytes, tasks_limit {TasksLimit}");
}

internal sealed record CollectorsReply(IReadOnlyList<CollectorSummary> Collectors);

internal sealed record CollectorSummary(string Id, int Version, string Class, string Sensitivity, string Summary);

/// <param name="Reads">Native: the paths. Left out for a capability that runs a program.</param>
/// <param name="Argv">The program with its fixed arguments. Left out for a native capability.</param>
internal sealed record CollectorReply(
    string Id,
    int Version,
    string Class,
    string Summary,
    string Sensitivity,
    string SensitivityReason,
    IReadOnlyList<string>? Reads,
    IReadOnlyList<string>? Argv,
    IReadOnlyList<ParameterReply> Params,
    LimitsReply Limits);

/// <param name="Pattern">A pattern for the whole value. Left out for a field without one.</param>
internal sealed record ParameterReply(string Name, bool Required, string? Description, string? Pattern);

internal sealed record ErrorReply(ErrorDetail Error);

/// <param name="Line">The place in a document. An error that is not about a document has none.</param>
internal sealed record ErrorDetail(string Code, string Message, int? Line = null, int? Column = null);

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ValidateReply))]
[JsonSerializable(typeof(CollectorsReply))]
[JsonSerializable(typeof(CollectorReply))]
[JsonSerializable(typeof(ErrorReply))]
internal sealed partial class CliJson : JsonSerializerContext;
