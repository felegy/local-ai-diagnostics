using System.Text.Json;
using System.Text.Json.Nodes;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

public class AcceptedPlanTests
{
    public static TheoryData<string> Files() => [.. PlanCorpus.Accepted];

    [Theory]
    [MemberData(nameof(Files))]
    public void A_valid_plan_is_accepted(string file)
    {
        var plan = PlanCorpus.Accept(PlanCorpus.ReadAccepted(file)).Plan;

        Assert.Equal(1, plan.Version);
        Assert.NotEmpty(plan.Collect);
    }

    [Fact]
    public void The_example_of_the_repository_is_accepted()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "LocalAgent.slnx")))
        {
            root = root.Parent ?? throw new InvalidOperationException("No repository around the tests.");
        }

        var plan = PlanCorpus.Accept(File.ReadAllBytes(Path.Combine(root.FullName, "examples", "hdmi-resolution.yaml"))).Plan;

        Assert.Equal("hdmi-resolution", plan.Diagnostic.Id);
        Assert.Equal(["system.kernel", "graphics.drm_connectors", "graphics.edid"], plan.Collect.Select(s => s.Tool));
        Assert.Equal(2, plan.Analysis!.Questions.Count);
    }

    // The YAML types of docs/architecture/contracts.md, for each spelling in accepted/types.yaml and in its order. The table is
    // written by hand, not taken from the output.
    private static readonly (JsonValueKind Kind, string Text)[] Types =
    [
        (JsonValueKind.True, "true"), (JsonValueKind.False, "false"),
        Number("0"), Number("0"), Number("1"), Number("-1"), Number("42"), Number("9223372036854775807"), Number("-9223372036854775808"),
        Text("True"), Text("TRUE"), Text("False"), Text("FALSE"), Text("yes"), Text("Yes"), Text("no"), Text("NO"), Text("on"), Text("off"),
        Text("y"), Text("n"),
        Text("+1"), Text("01"), Text("-01"), Text("0x1F"), Text("0o7"), Text("1_000"), Text("1.0"), Text("1.5"), Text("-1.5"), Text("1e3"),
        Text(".5"), Text("1."), Text(".inf"), Text("-.inf"), Text(".nan"), Text("--1"), Text("2026-12-30"), Text("12:30:45"),
        Text("nUll"), Text("nil"), Text("none"), Text("<<"), Text("="), Text("a b"), Text(@"C:\x"), Text("x#y"),
        Text("true"), Text("true"), Text("1"), Text("1"), Text("null"), Text("~"), Text(""), Text(""), Text("1"), Text("\u0661"),
        Text("1\n"), Text("true"),
    ];

    private static (JsonValueKind Kind, string Text) Number(string text) => (JsonValueKind.Number, text);

    private static (JsonValueKind Kind, string Text) Text(string text) => (JsonValueKind.String, text);

    [Fact]
    public void Each_spelling_has_the_type_and_the_text_of_the_contract()
    {
        var plan = PlanCorpus.Accept(PlanCorpus.ReadAccepted("types.yaml")).Plan;
        var values = plan.Collect[0].Params!["values"]!.AsArray();

        Assert.Equal(Types, values.Select(v => (v!.GetValueKind(), v.ToString())));
    }

    [Fact]
    public void Escapes_and_block_text_have_the_text_that_YAML_says()
    {
        Assert.Equal(
            "\u00e9 \U0001F600 / \\ \" \n \t \u001b", PlanCorpus.Accept(PlanCorpus.ReadAccepted("escapes.json")).Plan.Diagnostic.Description);

        var block = PlanCorpus.Accept(PlanCorpus.ReadAccepted("block-text.yaml")).Plan;
        Assert.Equal("one\ntwo\n", block.Diagnostic.Description);
        Assert.Equal(["one two"], block.Analysis!.Questions);
    }

    [Fact]
    public void Keys_that_only_look_the_same_stay_apart()
    {
        var parameters = PlanCorpus.Accept(PlanCorpus.ReadAccepted("params-keys.yaml")).Plan.Collect[0].Params!;

        Assert.Equal(["a", "A", "1", "true", "null", "<<", "", "\u00e9", "e\u0301", "\u0430"], parameters.Select(p => p.Key));
    }

    [Fact]
    public void Flow_style_gives_the_same_tree_as_block_style()
    {
        var parameters = PlanCorpus.Accept(PlanCorpus.ReadAccepted("flow-separators.yaml")).Plan.Collect[0].Params!;

        Assert.Equal(
            """{"a":[{"x":1},{"y":"}"},{"z":[]},{"q":{}},[{"u":1}],"v"],"b":[{},{},[],[]],"c":"d","e":"f"}""", parameters.ToJsonString());
    }

    [Fact]
    public void A_field_that_is_absent_is_null_or_false()
    {
        var plan = PlanCorpus.Accept(PlanCorpus.ReadAccepted("minimal.yaml")).Plan;

        Assert.Null(plan.Analysis);
        Assert.Null(plan.Collect[0].Params);
        Assert.False(plan.Collect[0].Optional);
    }

    [Fact]
    public void A_step_can_repeat_with_its_own_parameters_and_places()
    {
        var (plan, tree) = PlanCorpus.Accept(PlanCorpus.ReadAccepted("step-repeated.yaml"));

        Assert.Equal(["card1-HDMI-A-1", "card1-DP-2"], plan.Collect.Select(s => s.Params!["connector"]!.GetValue<string>()));
        Assert.Equal([false, true], plan.Collect.Select(s => s.Optional));
        Assert.Equal((7, 26), tree.PositionOf(tree.Root["collect"]![0]!["params"]!["connector"]!));
        Assert.Equal((10, 18), tree.PositionOf(tree.Root["collect"]![1]!["params"]!["connector"]!));
    }
}
