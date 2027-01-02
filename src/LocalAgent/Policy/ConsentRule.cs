using LocalAgent.Capabilities;

namespace LocalAgent.Policy;

/// <summary>What has to happen before a resolved plan runs.</summary>
internal enum ConsentDecision
{
    /// <summary>Stop. A person has to decide, and there is no terminal to ask.</summary>
    NeedsPerson,

    /// <summary>Show the resolved plan, and ask the operator to type the id of the capability.</summary>
    AskCapabilityId,

    /// <summary>Show the resolved plan, and ask y/N.</summary>
    AskYesNo,
    Run,
}

/// <summary>The table of docs/architecture/cli.md#consent as a pure function. It asks nobody.</summary>
internal static class ConsentRule
{
    /// <param name="yes">The operator gave --yes. It answers y/N, but it never stands for a typed id.</param>
    /// <param name="terminal">There is a terminal to ask the operator.</param>
    public static ConsentDecision Decide(Sensitivity highest, bool hasHostCapability, bool yes, bool terminal) =>
        (highest, hasHostCapability) switch
        {
            (Sensitivity.Low, false) => ConsentDecision.Run,
            (Sensitivity.Personal, false) when yes => ConsentDecision.Run,
            (Sensitivity.Personal, false) => terminal ? ConsentDecision.AskYesNo : ConsentDecision.NeedsPerson,

            // Secret-prone, any host capability, and a value that this rule does not know.
            _ => terminal ? ConsentDecision.AskCapabilityId : ConsentDecision.NeedsPerson,
        };
}
