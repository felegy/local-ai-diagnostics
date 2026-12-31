using System.Text.Json.Serialization;

namespace LocalAgent.Cli;

// What --json prints (docs/architecture/cli.md#options-for-every-command). It is a contract: a caller reads it. The default
// encoder of the writer escapes every character outside of printable ASCII, so no text from outside reaches a terminal as it is.

/// <param name="Plan">The id of the plan.</param>
/// <param name="ToolsChecked">The tools were compared with the registry. It comes with slice 1.2 of M1, so it is false.</param>
internal sealed record ValidateReply(string Plan, IReadOnlyList<ValidateStep> Steps, bool ToolsChecked);

internal sealed record ValidateStep(string Tool, bool Optional);

internal sealed record ErrorReply(ErrorDetail Error);

/// <param name="Line">The place in a document. An error that is not about a document has none.</param>
internal sealed record ErrorDetail(string Code, string Message, int? Line = null, int? Column = null);

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ValidateReply))]
[JsonSerializable(typeof(ErrorReply))]
internal sealed partial class CliJson : JsonSerializerContext;
