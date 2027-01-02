using LocalAgent.Documents;

namespace LocalAgent.Capabilities;

/// <summary>
/// The one static list of what this program can collect. Nothing is discovered, and a plan cannot add an entry. An entry describes
/// a capability. It does not say that a plan may use it: that is the task of the module Policy.
/// </summary>
internal sealed record CapabilityRegistry(IReadOnlyList<CapabilityDescriptor> Capabilities)
{
    // The starting limits of docs/architecture/overview.md#budgets. The work is done in this process, so the memory is the budget of
    // the whole program, and there is no child process.
    private static readonly CapabilityLimits Native = new(
        TimeSpan.FromSeconds(30), MaxBytes: 1024 * 1024, MaxMemoryBytes: 32 * 1024 * 1024, MaxProcesses: 0);

    public static CapabilityRegistry Product { get; } = new(
    [
        new(
            "system.kernel",
            Version: 1,
            CapabilityClass.Native,
            "Shows which kernel and which distribution release run, the kernel command line, and if the kernel is tainted.",
            Sensitivity.Personal,
            "The kernel command line can hold the UUIDs of LUKS volumes and file systems.",
            Reads: ["/proc/sys/kernel/osrelease", "/proc/sys/kernel/tainted", "/etc/os-release", "/proc/cmdline"],
            ContractJson.Default.NoParams,
            Native),
        new(
            "graphics.drm_connectors",
            Version: 1,
            CapabilityClass.Native,
            "Shows which display connectors exist, which of them are connected and enabled, and which modes the kernel offers there.",
            Sensitivity.Low,
            "It has only names, states and modes of connectors.",
            Reads: ["/sys/class/drm/card*-*/status", "/sys/class/drm/card*-*/enabled", "/sys/class/drm/card*-*/modes"],
            ContractJson.Default.NoParams,
            Native),
        new(
            "graphics.edid",
            Version: 1,
            CapabilityClass.Native,
            "Shows what each connected monitor says about itself: its name, its preferred mode and the modes that it supports.",
            Sensitivity.Personal,
            "The EDID can hold the serial number of the monitor.",
            Reads: ["/sys/class/drm/card*-*/edid"],
            ContractJson.Default.EdidParams,
            Native),
    ]);

    /// <summary>The entry with exactly this id, or null.</summary>
    public CapabilityDescriptor? Find(string id) => Capabilities.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.Ordinal));
}
