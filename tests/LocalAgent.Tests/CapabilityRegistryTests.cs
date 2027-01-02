using System.Text.RegularExpressions;
using LocalAgent.Capabilities;
using LocalAgent.Documents;
using LocalAgent.Policy;

namespace LocalAgent.Tests;

public partial class CapabilityRegistryTests
{
    private static IReadOnlyList<CapabilityDescriptor> All => CapabilityRegistry.Product.Capabilities;

    [Fact]
    public void The_registry_has_exactly_the_capabilities_of_this_milestone()
    {
        Assert.Equal(["system.kernel", "graphics.drm_connectors", "graphics.edid"], All.Select(c => c.Id));
    }

    [Fact]
    public void Every_id_is_unique_and_has_the_form_of_the_plan_contract()
    {
        Assert.Equal(All.Count, All.Select(c => c.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(All, c => Assert.Null(new CapabilityIdAttribute().Refuse(c.Id)));

        // The plan contract has no maximum, so the limit is here.
        Assert.All(All, c => Assert.InRange(c.Id.Length, 1, 64));
    }

    [Fact]
    public void Every_entry_is_complete()
    {
        Assert.All(All, c =>
        {
            Assert.InRange(c.Version, 1, int.MaxValue);
            Assert.True(Enum.IsDefined(c.Class));
            Assert.True(Enum.IsDefined(c.Sensitivity));
            Assert.Matches(@"^[A-Z][ -~]{10,198}\.\z", c.Summary);
            Assert.Matches(@"^[A-Z][ -~]{10,198}\.\z", c.SensitivityReason);
        });
    }

    [Fact]
    public void An_entry_declares_what_its_class_needs_and_nothing_else()
    {
        Assert.All(All, c =>
        {
            if (c.Class == CapabilityClass.Native)
            {
                Assert.NotEmpty(c.Reads);
                Assert.Empty(c.Argv);
                Assert.Equal(0, c.Limits.MaxProcesses);
            }
            else
            {
                Assert.Empty(c.Reads);
                Assert.NotEmpty(c.Argv);
                Assert.Matches(@"^/usr/[^*?]+\z", c.Argv[0]);
                Assert.InRange(c.Limits.MaxProcesses, 1, int.MaxValue);
            }
        });
    }

    // A wildcard stays inside one name, so a pattern names a fixed number of directories.
    [Fact]
    public void A_read_pattern_is_an_absolute_path_without_a_way_around()
    {
        Assert.All(All.SelectMany(c => c.Reads), p =>
        {
            Assert.Matches(@"^(/[A-Za-z0-9_*.-]+)+\z", p);
            Assert.DoesNotContain("**", p, StringComparison.Ordinal);
            Assert.DoesNotContain(p.Split('/'), part => part is "." or ".." or "*");
        });
    }

    // A new path is a decision, so this list changes only on purpose.
    [Fact]
    public void The_registry_declares_exactly_these_reads()
    {
        Assert.Equal(
            [
                "system.kernel /proc/sys/kernel/osrelease",
                "system.kernel /proc/sys/kernel/tainted",
                "system.kernel /etc/os-release",
                "system.kernel /proc/cmdline",
                "graphics.drm_connectors /sys/class/drm/card*-*/status",
                "graphics.drm_connectors /sys/class/drm/card*-*/enabled",
                "graphics.drm_connectors /sys/class/drm/card*-*/modes",
                "graphics.edid /sys/class/drm/card*-*/edid",
            ],
            All.SelectMany(c => c.Reads.Select(r => $"{c.Id} {r}")));
    }

    [Fact]
    public void Every_limit_is_above_zero_and_within_the_global_one()
    {
        var global = GlobalLimits.Collector;
        Assert.Equal(new CapabilityLimits(TimeSpan.FromSeconds(30), 1024 * 1024, 256 * 1024 * 1024, 32), global);
        Assert.All(All, c =>
        {
            Assert.InRange(c.Limits.Timeout, TimeSpan.FromMilliseconds(1), global.Timeout);
            Assert.InRange(c.Limits.MaxBytes, 1, global.MaxBytes);
            Assert.InRange(c.Limits.MaxMemoryBytes, 1, global.MaxMemoryBytes);
            Assert.InRange(c.Limits.MaxProcesses, 0, global.MaxProcesses);
        });
    }

    [Fact]
    public void Every_parameter_has_a_description_and_a_rule()
    {
        Assert.All(All, c => Assert.True(c.Params.Type.IsSubclassOf(typeof(CapabilityParams)), c.Id));
        var fields = All.SelectMany(c => ContractReader.Describe(c.Params).Select(f => (c.Id, Field: f))).ToList();

        Assert.All(fields, f => Assert.False(string.IsNullOrEmpty(f.Field.Description)));
        Assert.All(fields, f => Assert.NotEmpty(f.Field.Rules));

        var (id, connector) = Assert.Single(fields);
        Assert.Equal(("graphics.edid", "connector", false), (id, connector.Name, connector.Required));
        Assert.IsType<ConnectorNameAttribute>(Assert.Single(connector.Rules));
    }

    [Fact]
    public void The_exact_id_finds_its_entry()
    {
        Assert.All(All, c => Assert.Same(c, CapabilityRegistry.Product.Find(c.Id)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Graphics.edid")]
    [InlineData("graphics.edid ")]
    [InlineData("graphics.edid\n")]
    [InlineData("graphics")]
    [InlineData("graphics.*")]
    public void Another_id_finds_nothing(string id)
    {
        Assert.Null(CapabilityRegistry.Product.Find(id));
    }

    // Threat T12: an exception to the sandbox needs its row before the code is merged.
    [Fact]
    public void Every_host_entry_is_in_the_exception_list_of_the_threat_model()
    {
        var page = File.ReadAllText(Path.Combine(Repository.Root, "docs", "security", "threat-model.md"));

        Assert.Empty(All.Where(c => c.Class == CapabilityClass.Host).Select(c => c.Id).Except(HostExceptions(page)));
    }

    [Fact]
    public void The_exception_list_is_read_from_its_own_table_only()
    {
        const string page =
            """
            | `other.table` | x |
            ### Host collectors

            | Capability | Why not sandboxed |
            |---|---|
            | `session.gnome` | `not.this` |
            | none yet | |

            ## When something fails
            | `later.table` | x |
            """;

        Assert.Equal(["session.gnome"], HostExceptions(page));
        Assert.Throws<InvalidOperationException>(() => HostExceptions("no such section"));
    }

    private static List<string> HostExceptions(string page)
    {
        var lines = page.Split('\n');
        var start = Array.IndexOf(lines, "### Host collectors");
        if (start < 0)
        {
            throw new InvalidOperationException("The threat model has no list of host collectors.");
        }

        return [.. lines.Skip(start + 1).TakeWhile(l => !l.StartsWith('#'))
            .Select(l => FirstCell().Match(l)).Where(m => m.Success).Select(m => m.Groups[1].Value)];
    }

    // The overview is what a reader believes, so the code must not say something else.
    [Fact]
    public void The_overview_names_the_class_the_sources_and_the_sensitivity_of_every_entry()
    {
        var rows = File.ReadLines(Path.Combine(Repository.Root, "docs", "architecture", "overview.md"))
            .Where(l => FirstCell().IsMatch(l))
            .Select(l => l.Split('|', StringSplitOptions.TrimEntries))
            .ToList();

        Assert.All(All, c =>
        {
            var row = Assert.Single(rows, r => r[1] == $"`{c.Id}`");
            Assert.Equal(c.Class.Name(), row[2]);
            Assert.Equal(c.Sensitivity.Name(), row[5].Split(':')[0]);

            var sources = Quoted().Matches(row[3]).Select(m => m.Groups[1].Value).ToList();
            Assert.All(c.Reads, read => Assert.Contains(sources, s => Covers(s, read)));
            Assert.All(sources, s => Assert.Contains(c.Reads, read => Covers(s, read)));
        });

        // In the table, a directory or a last * stands for the files in it.
        static bool Covers(string source, string read) => source.TrimEnd('*') is var directory && directory.EndsWith('/')
            ? read.StartsWith(directory, StringComparison.Ordinal) && !read[directory.Length..].Contains('/')
            : read == source;
    }

    [Fact]
    public void Every_class_and_sensitivity_has_its_name_from_the_contract()
    {
        Assert.Equal(["native", "sandboxed", "host"], Enum.GetValues<CapabilityClass>().Select(c => c.Name()));
        Assert.Equal(["low", "personal", "secret_prone"], Enum.GetValues<Sensitivity>().Select(s => s.Name()));
        Assert.Throws<ArgumentOutOfRangeException>(() => ((CapabilityClass)9).Name());
        Assert.Throws<ArgumentOutOfRangeException>(() => ((Sensitivity)9).Name());
    }

    [GeneratedRegex(@"^\| `([^`]+)` \|")]
    private static partial Regex FirstCell();

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex Quoted();
}
