using LocalAgent.Documents;

namespace LocalAgent.Capabilities;

// What every collector gets and gives back, whatever its class (docs/architecture/contracts.md#request-and-result). The types do not
// say how the work is done: for a native collector this is a call, for the others an argument list and stdout (ADR-0034).

/// <param name="HostRoot">The directory that stands for the root of the host, or null for the running system.</param>
internal sealed record CollectorRequest(
    string Capability,
    int Version,
    CapabilityParams Params,
    CapabilityLimits Limits,
    string? HostRoot,
    CancellationToken Cancellation);

internal enum CollectorStatus
{
    Ok,

    /// <summary>The source does not exist here.</summary>
    Unavailable,

    /// <summary>No permission.</summary>
    Denied,
    Timeout,
    Failed,
}

/// <summary>Where the data comes from. Only <see cref="Live"/> describes the running system.</summary>
internal enum EvidenceOrigin
{
    Live,

    /// <summary>Read below the directory that --host-root names.</summary>
    HostRoot,

    /// <summary>A file that the operator supplied.</summary>
    Operator,
}

/// <summary>Raw bytes, as they were read. They are foreign.</summary>
/// <param name="Name">The name of the file in the evidence. The collector makes it, not the source.</param>
/// <param name="Source">The path or the program that the bytes came from.</param>
internal sealed record CollectorArtifact(string Name, string Source, ReadOnlyMemory<byte> Bytes);

/// <param name="Truncated">A limit cut an artifact, so the facts from it are incomplete.</param>
/// <param name="ExitCode">Null if no program ran.</param>
/// <param name="ProgramVersion">The version of the program that ran. Null if none ran or if the version is unknown.</param>
internal sealed record CollectorResult(
    CollectorStatus Status,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<CollectorArtifact> Artifacts,
    bool Truncated,
    TimeSpan Duration,
    int? ExitCode,
    EvidenceOrigin Origin,
    string? ProgramVersion)
{
    /// <summary>Texts that a person can act on. A result without data must say why, so there is at least one then.</summary>
    public IReadOnlyList<string> Warnings { get; } = Status == CollectorStatus.Ok || Warnings.Count > 0
        ? Warnings
        : throw new ArgumentException("A result that is not ok needs a warning.", nameof(Warnings));
}
