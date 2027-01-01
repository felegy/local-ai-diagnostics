using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalAgent.Documents;

/// <summary>The JSON metadata of all contract types, with the options of ADR-0042.</summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    AllowDuplicateProperties = false,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(DiagnosticPlan))]
internal sealed partial class ContractJson : JsonSerializerContext;
