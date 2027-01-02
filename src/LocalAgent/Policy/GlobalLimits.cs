using LocalAgent.Capabilities;

namespace LocalAgent.Policy;

/// <summary>The limits that no capability can go above (docs/architecture/overview.md#budgets). They are compiled in (ADR-0041).</summary>
internal static class GlobalLimits
{
    public static CapabilityLimits Collector { get; } = new(
        TimeSpan.FromSeconds(30), MaxBytes: 1024 * 1024, MaxMemoryBytes: 256 * 1024 * 1024, MaxProcesses: 32);

    /// <summary>The lower one of each limit. A test keeps the registry within the global limits, and this holds without the test.</summary>
    public static CapabilityLimits Narrow(CapabilityLimits limits) => new(
        limits.Timeout < Collector.Timeout ? limits.Timeout : Collector.Timeout,
        Math.Min(limits.MaxBytes, Collector.MaxBytes),
        Math.Min(limits.MaxMemoryBytes, Collector.MaxMemoryBytes),
        Math.Min(limits.MaxProcesses, Collector.MaxProcesses));
}
