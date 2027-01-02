using System.Diagnostics.CodeAnalysis;
using LocalAgent.Capabilities;
using LocalAgent.Documents;

namespace LocalAgent.Policy;

/// <summary>
/// One step as it will run. The id, the version, the class, the reads and the sensitivity are those of the descriptor, so no text of
/// the plan stands in for them.
/// </summary>
/// <param name="Params">The checked parameters. To write them as JSON, use the metadata in the descriptor.</param>
/// <param name="Limits">The limits that count: those of the descriptor, within the global ones.</param>
/// <param name="Optional">A failure of this step does not make the session partial.</param>
internal sealed record ResolvedStep(CapabilityDescriptor Capability, CapabilityParams Params, CapabilityLimits Limits, bool Optional);

/// <summary>What the program made of a plan. It is no permission yet: <see cref="ConsentRule"/> says who has to agree.</summary>
/// <param name="Id">The id of the plan.</param>
/// <param name="Steps">In the order of the plan. There is at least one.</param>
internal sealed record ResolvedPlan(string Id, IReadOnlyList<ResolvedStep> Steps)
{
    public Sensitivity HighestSensitivity => Steps.Max(s => s.Capability.Sensitivity);

    /// <summary>
    /// True also for a class that this rule does not know, so that a new or wrong value gets the strictest consent and not a
    /// milder one.
    /// </summary>
    public bool HasHostCapability =>
        Steps.Any(s => s.Capability.Class is not (CapabilityClass.Native or CapabilityClass.Sandboxed));
}

/// <summary>Compares a plan with the registry. This is a pure function: it reads no file, no clock and no environment.</summary>
internal static class PlanResolver
{
    /// <summary>
    /// Every plan with a valid form ends in a resolved plan or in one error, the one of the first wrong step. In a step, the tool
    /// comes before its parameters, because the tool says which parameters there are. One wrong step refuses the whole plan.
    /// </summary>
    public static bool TryResolve(
        PlanDocument document,
        CapabilityRegistry registry,
        [NotNullWhen(true)] out ResolvedPlan? resolved,
        [NotNullWhen(false)] out DocumentError? error)
    {
        resolved = null;
        var steps = new List<ResolvedStep>();
        for (var i = 0; i < document.Plan.Collect.Count; i++)
        {
            var step = document.Plan.Collect[i];
            if (registry.Find(step.Tool) is not { } capability)
            {
                var known = string.Join(", ", registry.Capabilities.Select(c => c.Id));
                error = document.ErrorAtTool(
                    i,
                    ErrorCodes.UnknownCapability,
                    $"The capability '{ForeignText.ForTerminal(step.Tool)}' is unknown. Known capabilities: {known}.");
                return false;
            }

            if (!document.TryReadParams(i, capability.Params, out var parameters, out error))
            {
                return false;
            }

            steps.Add(new(capability, parameters, GlobalLimits.Narrow(capability.Limits), step.Optional));
        }

        resolved = new(document.Plan.Diagnostic.Id, steps);
        error = null;
        return true;
    }
}
