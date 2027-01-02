using System.Text.Json.Nodes;

namespace LocalAgent.Documents;

// The contract of a plan, version 1 (docs/architecture/contracts.md#plan). A parameter without a default value is a required
// field. An optional field is absent, never null: the YAML profile has no null.

internal sealed record DiagnosticPlan(
    [property: ContractVersion(1)] int Version,
    PlanDiagnostic Diagnostic,
    [property: ItemCount(1, 10)] IReadOnlyList<PlanStep> Collect,
    PlanAnalysis? Analysis = null);

internal sealed record PlanDiagnostic(
    [property: DiagnosticId, SchemaDescription("Used in the session directory name.")] string Id,
    [property: TextLength(1, 500)] string Description);

/// <param name="Tool">The id as the plan names it. Only its form was checked. The registry decides if it exists.</param>
/// <param name="Params">Here it can hold anything that the YAML profile allows. The contract of the capability checks it later, when the plan
/// is compared with the registry.</param>
/// <param name="Optional">A failure of this step does not make the session partial.</param>
internal sealed record PlanStep(
    [property: CapabilityId, SchemaDescription("A capability id from `local-agent collectors list`.")] string Tool,
    [property: SchemaDescription("Checked against the parameter contract of the capability.")] JsonObject? Params = null,
    [property: SchemaDescription("true: a failure of this step does not make the session partial.")] bool Optional = false);

internal sealed record PlanAnalysis(
    [property: ItemCount(1, 10), TextLength(1, 300, EachItem = true),
        SchemaDescription("Questions for the report and, if enabled locally, the local model.")] IReadOnlyList<string> Questions);
