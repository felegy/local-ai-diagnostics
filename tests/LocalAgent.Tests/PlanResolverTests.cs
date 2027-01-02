using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalAgent.Capabilities;
using LocalAgent.Documents;
using LocalAgent.Policy;

namespace LocalAgent.Tests;

// A capability with a required parameter. The product has none yet.
internal sealed record RequiredParams([property: ConnectorName] string Connector) : CapabilityParams;

[JsonSerializable(typeof(RequiredParams))]
internal sealed partial class RequiredParamsJson : JsonSerializerContext
{
    public static RequiredParamsJson Strict { get; } =
        new(new JsonSerializerOptions(ContractJson.Default.Options) { TypeInfoResolver = null });
}

public class PlanResolverTests
{
    private const string Head = "version: 1\ndiagnostic: { id: a, description: b }\ncollect:\n";

    private static byte[] Plan(string steps) => Encoding.UTF8.GetBytes(Head + steps);

    private static DocumentError Refuse(byte[] bytes, CapabilityRegistry? registry = null)
    {
        Assert.False(PlanResolver.TryResolve(
            PlanCorpus.Accept(bytes), registry ?? CapabilityRegistry.Product, out var resolved, out var error));
        Assert.Null(resolved);
        return error;
    }

    private static ResolvedPlan Resolve(string steps, CapabilityRegistry? registry = null)
    {
        Assert.True(
            PlanResolver.TryResolve(
                PlanCorpus.Accept(Plan(steps)), registry ?? CapabilityRegistry.Product, out var resolved, out var error),
            error?.ToString());
        Assert.Null(error);
        return resolved;
    }

    private static DocumentError RefuseText(string steps, CapabilityRegistry? registry = null) =>
        Refuse(Plan(steps), registry);

    // A registry with one changed entry, for cases that the product does not have yet.
    private static CapabilityRegistry With(Func<CapabilityDescriptor, CapabilityDescriptor> change) =>
        new([.. CapabilityRegistry.Product.Capabilities.Select(c => c.Id == "graphics.drm_connectors" ? change(c) : c)]);

    public static TheoryData<string, string, int, int> Cases()
    {
        var data = new TheoryData<string, string, int, int>();
        foreach (var (file, code, line, column) in PlanCorpus.Unresolved)
        {
            data.Add(file, code, line, column);
        }

        return data;
    }

    // The form of each of these plans is valid, and the registry refuses it. Validation is not authorization (ADR-0022).
    [Theory]
    [MemberData(nameof(Cases))]
    public void A_plan_that_the_registry_refuses_has_its_code_and_position(string file, string code, int line, int column)
    {
        var error = Refuse(PlanCorpus.ReadUnresolved(file));

        Assert.Equal((code, line, column), (error.Code, error.Line, error.Column));
        Assert.InRange(error.Message.Length, 1, 500);
        Assert.All(error.Message, c => Assert.InRange(c, ' ', '~'));
        Assert.NotEqual(ContractReader.SecondBarrier, error.Message);
    }

    [Fact]
    public void Every_unresolved_file_is_in_the_table_once()
    {
        var files = Directory.EnumerateFiles(Path.Combine(PlanCorpus.Root, "unresolved")).Select(f => Path.GetFileName(f)!);

        Assert.Equal(files.Order(StringComparer.Ordinal), PlanCorpus.Unresolved.Select(r => r.File).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_message_for_an_unknown_capability_lists_the_known_ones()
    {
        Assert.Equal(
            "The capability 'graphics.hdmi' is unknown. Known capabilities: system.kernel, graphics.drm_connectors, graphics.edid.",
            RefuseText("  - tool: graphics.hdmi\n").Message);
    }

    [Fact]
    public void A_long_unknown_id_is_cut_in_the_message()
    {
        var message = Refuse(PlanCorpus.ReadUnresolved("capability-long.yaml")).Message;

        Assert.StartsWith($"The capability 'a.{new string('b', 62)}...' is unknown.", message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_hostile_parameter_name_is_escaped_in_the_message()
    {
        Assert.Equal(
            @"The field '\u001b[2J\u000a\u0027x' is unknown in 'collect[0].params'.",
            Refuse(PlanCorpus.ReadUnresolved("params-hostile-name.yaml")).Message);
    }

    // A reader copies the samples of the specification, so each plan in it must resolve with this program.
    [Fact]
    public void Every_sample_plan_in_the_contracts_resolves()
    {
        const string fence = "```yaml\n";
        var page = File.ReadAllText(Path.Combine(Repository.Root, "docs", "architecture", "contracts.md"));
        var plans = page.Split(fence).Skip(1)
            .Select(rest => rest[..(rest.IndexOf("\n```", StringComparison.Ordinal) + 1)])
            .Where(block => block.Contains("\ndiagnostic:", StringComparison.Ordinal))
            .ToList();

        // The samples of the sections "Plan" and "Output of validate". The change set is no plan.
        Assert.Equal(2, plans.Count);
        var resolved = plans.Select(text =>
        {
            Assert.True(
                PlanResolver.TryResolve(PlanCorpus.Accept(text), CapabilityRegistry.Product, out var plan, out var error),
                $"{error}\n{text}");
            return plan;
        }).ToList();

        // The first one is the sample that shows the whole form, so it keeps a step with "optional: true".
        Assert.Equal("hdmi-resolution", resolved[0].Id);
        Assert.Contains(resolved[0].Steps, s => s.Optional);
    }

    // What a command line knows is no capability (ADR-0035). The names come from the table, so a new command is tested too.
    [Fact]
    public void A_command_an_option_and_a_handler_are_no_capability()
    {
        var table = Cli.CommandTable.Product;
        var names = table.Commands.Select(c => c.Name)
            .Concat(table.Commands.SelectMany(c => c.Name.Split(' ')))
            .Concat(table.Commands.Select(c => c.Name.Replace(' ', '.')))
            .Concat(table.Commands.SelectMany(c => c.Options).Concat(table.EveryCommand).Select(o => o.Name))
            .Concat(table.Options.Select(o => o.Name))
            .Concat(table.Commands.Select(c => $"{c.Handler.Method.DeclaringType!.Name}.{c.Handler.Method.Name}"))
            .Concat([typeof(CapabilityRegistry).FullName!, typeof(EdidParams).FullName!, "System.Diagnostics.Process", "/usr/bin/id"])
            .ToList();

        Assert.Contains("validate", names);
        Assert.Contains("ValidateCommand.Run", names);
        Assert.All(names, name =>
        {
            foreach (var tool in new[] { name, name.ToLowerInvariant(), name.TrimStart('-') })
            {
                Assert.Contains(RefusalOf(tool), new[] { ErrorCodes.Pattern, ErrorCodes.UnknownCapability });
            }
        });
        Assert.Equal(ErrorCodes.UnknownCapability, RefusalOf("validatecommand.run"));
    }

    [Theory]
    [InlineData("Graphics.edid")]
    [InlineData("graphics.EDID")]
    [InlineData("GRAPHICS.EDID")]
    [InlineData("graph\u0131cs.edid")]
    public void An_id_in_another_case_has_a_wrong_form(string tool)
    {
        Assert.Equal(ErrorCodes.Pattern, RefusalOf(tool));
    }

    private static string RefusalOf(string tool)
    {
        var bytes = Plan($"  - tool: \"{tool}\"\n");
        return PlanReader.TryRead(bytes, out _, out var error) ? Refuse(bytes).Code : error.Code;
    }

    [Fact]
    public void A_missing_required_parameter_is_refused_with_and_without_params()
    {
        var registry = With(c => c with { Params = RequiredParamsJson.Strict.RequiredParams });

        // Without the mapping, the step is the mapping that needs it.
        var absent = RefuseText("  - tool: graphics.drm_connectors\n", registry);
        var empty = RefuseText("  - tool: graphics.drm_connectors\n    params: {}\n", registry);

        Assert.Equal((ErrorCodes.MissingField, 4, 5), (absent.Code, absent.Line, absent.Column));
        Assert.Equal("The field 'collect[0].params.connector' is missing.", absent.Message);
        Assert.Equal((ErrorCodes.MissingField, 5, 13), (empty.Code, empty.Line, empty.Column));
    }

    [Theory]
    [InlineData("card1-HDMI-A-1")]
    [InlineData("card0-eDP-1")]
    [InlineData("card999-DVI-I-999")]
    [InlineData("card1-Writeback-1")]
    public void The_name_of_a_connector_is_accepted(string name)
    {
        var step = Assert.Single(Resolve($"  - tool: graphics.edid\n    params: {{ connector: {name} }}\n").Steps);

        Assert.Equal(new EdidParams(name), step.Params);
    }

    [Fact]
    public void The_steps_keep_the_order_of_the_plan_and_take_everything_else_from_the_registry()
    {
        var plan = Resolve(
            """
              - tool: graphics.edid
                params: { connector: card1-DP-2 }
              - tool: system.kernel
                optional: true
              - tool: graphics.edid
              - tool: graphics.drm_connectors
                params: {}

            """);

        Assert.Equal("a", plan.Id);
        Assert.Equal(
            ["graphics.edid", "system.kernel", "graphics.edid", "graphics.drm_connectors"], plan.Steps.Select(s => s.Capability.Id));
        Assert.Equal<CapabilityParams>(
            [new EdidParams("card1-DP-2"), new NoParams(), new EdidParams(), new NoParams()], plan.Steps.Select(s => s.Params));
        Assert.Equal([false, true, false, false], plan.Steps.Select(s => s.Optional));
        Assert.All(plan.Steps, s => Assert.Same(CapabilityRegistry.Product.Find(s.Capability.Id), s.Capability));
        Assert.All(plan.Steps, s => Assert.Equal(s.Capability.Limits, s.Limits));
    }

    [Fact]
    public void The_same_plan_gives_the_same_steps_again()
    {
        var document = PlanCorpus.Accept(Plan("  - tool: graphics.edid\n  - tool: system.kernel\n"));

        Assert.True(PlanResolver.TryResolve(document, CapabilityRegistry.Product, out var first, out _));
        Assert.True(PlanResolver.TryResolve(document, CapabilityRegistry.Product, out var second, out _));
        Assert.Equal(first.Steps, second.Steps);
    }

    // The registry test finds such an entry first. This is for an entry that gets past it.
    [Fact]
    public void A_limit_above_the_global_one_becomes_the_global_one()
    {
        var global = GlobalLimits.Collector;
        var large = new CapabilityLimits(global.Timeout * 2, global.MaxBytes + 1, global.MaxMemoryBytes + 1, global.MaxProcesses + 1);
        var small = new CapabilityLimits(TimeSpan.FromSeconds(1), 2, 3, 4);

        Assert.Equal(global, Resolve("  - tool: graphics.drm_connectors\n", With(c => c with { Limits = large })).Steps[0].Limits);
        Assert.Equal(small, Resolve("  - tool: graphics.drm_connectors\n", With(c => c with { Limits = small })).Steps[0].Limits);
    }

    [Theory]
    [InlineData("  - tool: graphics.drm_connectors\n", "Low")]
    [InlineData("  - tool: graphics.drm_connectors\n  - tool: graphics.edid\n", "Personal")]
    [InlineData("  - tool: system.kernel\n  - tool: graphics.drm_connectors\n", "Personal")]
    public void The_highest_sensitivity_counts_wherever_its_step_is(string steps, string expected)
    {
        Assert.Equal(expected, Resolve(steps).HighestSensitivity.ToString());
        Assert.False(Resolve(steps).HasHostCapability);
    }

    [Fact]
    public void A_host_capability_and_a_secret_prone_one_are_seen_also_if_the_step_is_optional()
    {
        const string steps = "  - tool: system.kernel\n  - tool: graphics.drm_connectors\n    optional: true\n  - tool: graphics.edid\n";

        Assert.True(Resolve(steps, With(c => c with { Class = CapabilityClass.Host })).HasHostCapability);
        Assert.Equal(
            Sensitivity.SecretProne, Resolve(steps, With(c => c with { Sensitivity = Sensitivity.SecretProne })).HighestSensitivity);
    }

    // The registry test finds an undefined class first. This is for an entry that gets past it: it must not get the milder consent.
    [Theory]
    [InlineData((int)CapabilityClass.Native, false)]
    [InlineData((int)CapabilityClass.Sandboxed, false)]
    [InlineData((int)CapabilityClass.Host, true)]
    [InlineData(9, true)]
    [InlineData(-1, true)]
    public void Only_a_known_class_other_than_host_counts_as_not_host(int value, bool expected)
    {
        var plan = Resolve("  - tool: graphics.drm_connectors\n", With(c => c with { Class = (CapabilityClass)value }));

        Assert.Equal(expected, plan.HasHostCapability);
        Assert.Equal(
            expected ? ConsentDecision.NeedsPerson : ConsentDecision.Run,
            ConsentRule.Decide(plan.HighestSensitivity, plan.HasHostCapability, yes: true, terminal: false));
    }

    [Fact]
    public void Checked_parameters_are_written_without_null()
    {
        static string Write(CapabilityParams parameters, CapabilityDescriptor capability) =>
            JsonSerializer.Serialize(parameters, capability.Params);

        var edid = CapabilityRegistry.Product.Find("graphics.edid")!;

        Assert.Equal("{}", Write(new EdidParams(), edid));
        Assert.Equal("""{"connector":"card1-DP-2"}""", Write(new EdidParams("card1-DP-2"), edid));
        Assert.Equal("{}", Write(new NoParams(), CapabilityRegistry.Product.Find("system.kernel")!));
    }

    // A search for texts, no more, as in ArchitectureTests. Resolving must be a pure function, and consent too.
    [Fact]
    public void The_policy_names_no_file_no_clock_and_no_environment()
    {
        var files = Directory.GetFiles(Path.Combine(Repository.Root, "src", "LocalAgent", "Policy"), "*.cs", SearchOption.AllDirectories);

        Assert.NotEmpty(files);
        Assert.All(files, f => Assert.DoesNotMatch(
            @"System\.IO|\bFile\.|\bDirectory\.|\bEnvironment\.|\bDateTime|\bTimeProvider\b|\bStopwatch\b|\bConsole\.|LocalAgent\.Host|\bRandom\b",
            File.ReadAllText(f)));
    }

    [Fact]
    public void Every_changed_plan_ends_in_a_resolved_plan_or_in_the_error_type()
    {
        const int rounds = 10_000;

        // Only the steps change. A change before them nearly always ends in the reader, which has its own test.
        List<byte[]> steps =
        [
            [.. "  - tool: graphics.edid\n    params: { connector: card1-HDMI-A-1 }\n"u8],
            [.. "  - tool: system.kernel\n    params: {}\n  - tool: graphics.drm_connectors\n    optional: true\n"u8],
            [.. "  - { tool: graphics.edid, params: { \"connector\": \"card0-eDP-1\" } }\n  - tool: graphics.edid\n"u8],
        ];
        int resolved = 0, refused = 0;

        // The round is the seed, so a failure can be repeated alone.
        for (var seed = 0; seed < rounds; seed++)
        {
            byte[] bytes = [.. Encoding.UTF8.GetBytes(Head), .. Change(steps, new Random(seed))];
            try
            {
                if (!PlanReader.TryRead(bytes, out var document, out _))
                {
                    continue;
                }

                if (PlanResolver.TryResolve(document, CapabilityRegistry.Product, out var plan, out var error))
                {
                    resolved++;
                    Assert.All(plan.Steps, s => Assert.Contains(s.Capability, CapabilityRegistry.Product.Capabilities));
                }
                else
                {
                    refused++;
                    Assert.True(error.Line >= 1 && error.Column >= 1);
                    Assert.NotEqual(ContractReader.SecondBarrier, error.Message);
                }
            }
            catch (Exception e)
            {
                Assert.Fail($"Seed {seed}, input {Convert.ToBase64String(bytes)}: {e}");
            }
        }

        // If one of the two is rare, the changes do not test much.
        Assert.InRange(resolved, rounds / 50, rounds);
        Assert.InRange(refused, rounds / 50, rounds);
    }

    // Mostly letters that an id or a name can have. The signs of YAML nearly always end in the reader (PlanMutationTests).
    private static byte[] Change(List<byte[]> steps, Random random)
    {
        var letters = "aegikmnrstxz019_-.-AHM/:{} \n"u8;
        var bytes = steps[random.Next(steps.Count)].ToList();
        for (var changes = random.Next(1, 3); changes > 0; changes--)
        {
            var at = random.Next(bytes.Count);
            switch (random.Next(3))
            {
                case 0:
                    bytes[at] = letters[random.Next(letters.Length)];
                    break;
                case 1:
                    bytes.Insert(at, letters[random.Next(letters.Length)]);
                    break;
                default:
                    bytes.RemoveAt(at);
                    break;
            }
        }

        return [.. bytes];
    }
}
