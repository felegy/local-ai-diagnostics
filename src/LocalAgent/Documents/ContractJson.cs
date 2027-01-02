using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalAgent.Documents;

/// <summary>
/// The JSON metadata of all contract types, with the options of ADR-0042. An optional field without a value is left out when it is
/// written, because a contract has no null there.
/// </summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    AllowDuplicateProperties = false,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(DiagnosticPlan))]
[JsonSerializable(typeof(NoParams))]
[JsonSerializable(typeof(EdidParams))]
internal sealed partial class ContractJson : JsonSerializerContext;
