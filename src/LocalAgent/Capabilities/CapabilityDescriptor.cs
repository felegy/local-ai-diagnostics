using System.Text.Json.Serialization.Metadata;

namespace LocalAgent.Capabilities;

/// <summary>How a capability does its work (ADR-0039). Each one has exactly one class.</summary>
internal enum CapabilityClass
{
    /// <summary>Code of this program that reads the declared paths.</summary>
    Native,

    /// <summary>A program in the sandbox.</summary>
    Sandboxed,

    /// <summary>A program outside of the sandbox. Each one needs an entry in docs/security/threat-model.md.</summary>
    Host,
}

/// <summary>How private the result is. The order counts: a plan is as sensitive as its highest step.</summary>
internal enum Sensitivity
{
    Low,
    Personal,
    SecretProne,
}

/// <summary>What one step may use at most.</summary>
/// <param name="MaxBytes">What the step may take in: the bytes of all files, or the stdout of the program.</param>
/// <param name="MaxProcesses">How many processes the step may start. A native one starts none.</param>
internal sealed record CapabilityLimits(TimeSpan Timeout, int MaxBytes, long MaxMemoryBytes, int MaxProcesses);

/// <summary>
/// Everything that the program says about a capability (docs/architecture/contracts.md#capability-descriptor). It is compiled in. A
/// plan can name the id, and nothing else here comes from a plan.
/// </summary>
/// <param name="Version">It changes when a fact changes its meaning.</param>
/// <param name="Summary">One sentence: what it answers.</param>
/// <param name="Reads">Native: the only paths that the reader allows. A * stands for a part of one name.</param>
/// <param name="Params">The metadata of a type below <see cref="Documents.CapabilityParams"/>.</param>
internal sealed record CapabilityDescriptor(
    string Id,
    int Version,
    CapabilityClass Class,
    string Summary,
    Sensitivity Sensitivity,
    string SensitivityReason,
    IReadOnlyList<string> Reads,
    JsonTypeInfo Params,
    CapabilityLimits Limits)
{
    /// <summary>Sandboxed and host: the absolute program and its fixed arguments. Empty for a native capability.</summary>
    public IReadOnlyList<string> Argv { get; init; } = [];
}

/// <summary>The names in documents and in the output. They are part of the contract, so they do not come from the C# names.</summary>
internal static class CapabilityNames
{
    public static string Name(this CapabilityClass value) => value switch
    {
        CapabilityClass.Native => "native",
        CapabilityClass.Sandboxed => "sandboxed",
        CapabilityClass.Host => "host",
        _ => throw new ArgumentOutOfRangeException(nameof(value)),
    };

    public static string Name(this Sensitivity value) => value switch
    {
        Sensitivity.Low => "low",
        Sensitivity.Personal => "personal",
        Sensitivity.SecretProne => "secret_prone",
        _ => throw new ArgumentOutOfRangeException(nameof(value)),
    };
}
