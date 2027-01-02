using System.Text.Json;
using LocalAgent.Capabilities;
using LocalAgent.Cli;

namespace LocalAgent.Tests;

public class CollectorsCommandTests
{
    private const string Known = "Known capabilities: system.kernel, graphics.drm_connectors, graphics.edid.";

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter { NewLine = "\n" };
        using var error = new StringWriter { NewLine = "\n" };
        var code = CommandLine.Run(CommandTable.Product, args, () => output, () => error);
        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public void The_list_has_one_line_for_each_capability()
    {
        Assert.Equal(
            (0,
                "system.kernel            native  personal  Shows which kernel and which distribution release run, the kernel command "
                    + "line, and if the kernel is tainted.\n"
                    + "graphics.drm_connectors  native  low       Shows which display connectors exist, which of them are connected and "
                    + "enabled, and which modes the kernel offers there.\n"
                    + "graphics.edid            native  personal  Shows what each connected monitor says about itself: its name, its "
                    + "preferred mode and the modes that it supports.\n",
                ""),
            Run("collectors", "list"));
    }

    [Fact]
    public void The_list_with_json_is_one_object()
    {
        var (code, output, error) = Run("collectors", "list", "--json");

        Assert.Equal((0, ""), (code, error));
        var line = Assert.Single(output.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        var collectors = JsonDocument.Parse(line).RootElement.GetProperty("collectors").EnumerateArray().ToList();
        Assert.Equal(CapabilityRegistry.Product.Capabilities.Select(c => c.Id), collectors.Select(c => c.GetProperty("id").GetString()));
        Assert.All(collectors, c => Assert.Equal(
            ["id", "version", "class", "sensitivity", "summary"], c.EnumerateObject().Select(p => p.Name)));
    }

    [Fact]
    public void A_capability_is_shown_with_every_field_and_the_rules_of_its_parameters()
    {
        Assert.Equal(
            (0,
                "graphics.edid\n"
                    + "  version: 1\n"
                    + "  class: native\n"
                    + "  summary: Shows what each connected monitor says about itself: its name, its preferred mode and the modes that "
                    + "it supports.\n"
                    + "  sensitivity: personal. The EDID can hold the serial number of the monitor.\n"
                    + "  reads:\n"
                    + "    /sys/class/drm/card*-*/edid\n"
                    + "  parameters:\n"
                    + "    connector (optional): Read only this connector, for example card1-HDMI-A-1. Without it, all connectors are "
                    + "read.\n"
                    + "      pattern: ^card[0-9]{1,3}-[A-Za-z][A-Za-z-]{0,30}-[0-9]{1,3}\\z\n"
                    + "  limits: timeout 30000 ms, stdout_limit 1048576 bytes, memory_limit 33554432 bytes, tasks_limit 0\n",
                ""),
            Run("collectors", "show", "graphics.edid"));
    }

    [Fact]
    public void A_capability_with_json_is_one_object()
    {
        var (code, output, error) = Run("collectors", "show", "--json", "graphics.edid");

        Assert.Equal((0, ""), (code, error));
        Assert.Equal(
            """{"id":"graphics.edid","version":1,"class":"native","""
                + "\"summary\":\"Shows what each connected monitor says about itself: its name, its preferred mode and the modes that it supports.\","
                + "\"sensitivity\":\"personal\",\"sensitivity_reason\":\"The EDID can hold the serial number of the monitor.\","
                + "\"reads\":[\"/sys/class/drm/card*-*/edid\"],"
                + "\"params\":[{\"name\":\"connector\",\"required\":false,"
                + "\"description\":\"Read only this connector, for example card1-HDMI-A-1. Without it, all connectors are read.\","
                + "\"pattern\":\"^card[0-9]{1,3}-[A-Za-z][A-Za-z-]{0,30}-[0-9]{1,3}\\\\z\"}],"
                + "\"limits\":{\"timeout_ms\":30000,\"stdout_limit_bytes\":1048576,\"memory_limit_bytes\":33554432,\"tasks_limit\":0}}"
                + "\n",
            output);
    }

    // A rule that the command cannot show would be an internal error here.
    [Fact]
    public void Every_capability_of_the_registry_can_be_shown()
    {
        Assert.All(CapabilityRegistry.Product.Capabilities, capability =>
        {
            foreach (var args in new string[][] { ["collectors", "show", capability.Id], ["collectors", "show", capability.Id, "--json"] })
            {
                var (code, output, error) = Run(args);

                Assert.Equal((0, ""), (code, error));
                Assert.Contains(capability.Id, output, StringComparison.Ordinal);
            }
        });
        Assert.Contains("  parameters: none\n", Run("collectors", "show", "system.kernel").Output, StringComparison.Ordinal);
        Assert.Contains("\"params\":[]", Run("collectors", "show", "system.kernel", "--json").Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("graphics.hdmi", "graphics.hdmi")]
    [InlineData("GRAPHICS.EDID", "GRAPHICS.EDID")]
    [InlineData("graphics.edid ", "graphics.edid ")]
    [InlineData("graphics.edid\n", @"graphics.edid\u000a")]
    [InlineData("\u001b[2J\u202e'", @"\u001b[2J\u202e\u0027")]
    [InlineData("", "")]
    [InlineData("validate", "validate")]
    public void An_unknown_id_is_wrong_usage_and_lists_the_known_ones(string id, string shown)
    {
        var message = $"The capability '{shown}' is unknown. {Known}";

        Assert.Equal((2, "", $"local-agent: capability.unknown: {message}\n"), Run("collectors", "show", id));

        var (code, output, error) = Run("collectors", "show", id, "--json");
        Assert.Equal((2, ""), (code, output));
        Assert.All(error.TrimEnd('\n'), c => Assert.InRange(c, ' ', '~'));
        var detail = JsonDocument.Parse(error).RootElement.GetProperty("error");
        Assert.Equal(["code", "message"], detail.EnumerateObject().Select(p => p.Name));
        Assert.Equal("capability.unknown", detail.GetProperty("code").GetString());
        Assert.Equal(message, detail.GetProperty("message").GetString());
    }

    [Fact]
    public void A_long_id_is_cut_in_the_message()
    {
        var (code, _, error) = Run("collectors", "show", new string('x', 100_000));

        Assert.Equal(2, code);
        Assert.Contains("'" + new string('x', 64) + "...'", error, StringComparison.Ordinal);
        Assert.InRange(error.Length, 1, 300);
    }

    // The first line is the message of the parser. It is text also with --json, and no handler runs.
    [Theory]
    [InlineData("missing command after 'collectors'", "collectors")]
    [InlineData("unknown command 'collectors unknown'", "collectors", "unknown")]
    [InlineData("unknown command 'collectors unknown'", "collectors", "unknown", "--json")]
    [InlineData("unknown command 'collectors '", "collectors", "")]
    [InlineData(@"unknown command 'collectors \u001b'", "collectors", "\u001b")]
    [InlineData("unknown command 'collectors list'", "collectors list")]
    [InlineData("unknown option '--json'", "collectors", "--json", "list")]
    [InlineData("unknown option '--json'", "--json", "collectors", "list")]
    [InlineData("missing argument 'ID'", "collectors", "show")]
    [InlineData("missing argument 'ID'", "collectors", "show", "--json")]
    [InlineData("unexpected argument 'graphics.edid'", "collectors", "show", "system.kernel", "graphics.edid")]
    [InlineData("unexpected argument 'system.kernel'", "collectors", "list", "system.kernel")]
    [InlineData("unknown option '-x'", "collectors", "show", "-x")]
    [InlineData("unknown option '-'", "collectors", "show", "-")]
    [InlineData("unknown option '--plan'", "collectors", "show", "--plan", "a")]
    [InlineData("option given twice '--json'", "collectors", "show", "--json", "system.kernel", "--json")]
    public void A_wrong_command_line_of_collectors_ends_with_code_2(string message, params string[] args)
    {
        Assert.Equal((2, "", $"local-agent: {message}. See 'local-agent --help'.\n"), Run(args));
    }

    [Theory]
    [InlineData("collectors", "--help")]
    [InlineData("collectors", "list", "--help")]
    [InlineData("collectors", "show", "--help")]
    public void A_global_option_works_after_the_words_of_a_command(params string[] args)
    {
        var (code, output, error) = Run(args);

        Assert.Equal((0, ""), (code, error));
        Assert.StartsWith("LocalAI Diagnostics\n", output, StringComparison.Ordinal);
    }
}
