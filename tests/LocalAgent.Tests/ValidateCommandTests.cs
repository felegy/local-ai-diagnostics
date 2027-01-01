using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using LocalAgent.Cli;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

public sealed class ValidateCommandTests : IDisposable
{
    private const string NotChecked = "The tools were not compared with the registry. So this does not say that the plan can run.\n";

    // A plan of two steps. The second tool has no entry in any registry, and validate does not look.
    private const string Plan = """
        version: 1
        diagnostic:
          id: probe-plan
          description: A plan of the tests.
        collect:
          - tool: system.kernel
          - tool: no.such_tool
            optional: true
        """;

    private readonly string _directory = Directory.CreateTempSubdirectory("local-agent-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string Name(string name) => Path.Combine(_directory, name);

    private string FileOf(string content, string name = "plan.yaml")
    {
        File.WriteAllText(Name(name), content);
        return Name(name);
    }

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter { NewLine = "\n" };
        using var error = new StringWriter { NewLine = "\n" };
        var code = CommandLine.Run(CommandTable.Product, args, () => output, () => error);
        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public void An_accepted_plan_is_named_with_its_steps_and_what_was_not_checked()
    {
        var (code, output, error) = Run("validate", "--plan", FileOf(Plan));

        Assert.Equal((0, ""), (code, error));
        Assert.Equal(
            "Plan 'probe-plan' is well formed.\nSteps:\n  1. system.kernel\n  2. no.such_tool (optional)\n" + NotChecked, output);
    }

    [Fact]
    public void An_accepted_plan_with_json_is_one_object()
    {
        var (code, output, error) = Run("validate", "--plan", FileOf(Plan), "--json");

        Assert.Equal((0, ""), (code, error));
        Assert.Equal(
            """{"plan":"probe-plan","steps":[{"tool":"system.kernel","optional":false},{"tool":"no.such_tool","optional":true}],"tools_checked":false}"""
                + "\n",
            output);
    }

    [Fact]
    public void A_refused_plan_has_its_code_line_and_column()
    {
        var file = FileOf("version: 2\n");

        Assert.Equal(
            (3, "", "local-agent: plan.unsupported_version at line 1, column 10: The value of 'version' is not a version that "
                + "this program can read. It reads version 1.\n"),
            Run("validate", "--plan", file));
        Assert.Equal(
            (3, "", """{"error":{"code":"plan.unsupported_version","message":"The value of \u0027version\u0027 is not a version that this program can read. It reads version 1.","line":1,"column":10}}"""
                + "\n"),
            Run("validate", "--plan", file, "--json"));
    }

    [Fact]
    public void A_file_above_the_limit_is_a_refused_plan()
    {
        var file = FileOf(new string('#', PlanReader.MaxBytes + 1));

        Assert.Equal(
            (3, "", "local-agent: plan.too_large at line 1, column 1: The file is larger than 65536 bytes.\n"),
            Run("validate", "--plan", file));
        Assert.Equal(
            (3, "", """{"error":{"code":"plan.too_large","message":"The file is larger than 65536 bytes.","line":1,"column":1}}""" + "\n"),
            Run("validate", "--plan", file, "--json"));
    }

    private static string FileError(string code, string message) => $"local-agent: {code}: {message}\n";

    private static void IsFileError(string path, string code, string message)
    {
        Assert.Equal((2, "", FileError(code, message)), Run("validate", "--plan", path));

        var (exit, output, error) = Run("validate", "--plan", path, "--json");

        Assert.Equal((2, ""), (exit, output));
        Assert.EndsWith("}}\n", error, StringComparison.Ordinal);
        var detail = JsonDocument.Parse(error).RootElement.GetProperty("error");
        // No line and no column: there is no place in a document.
        Assert.Equal(["code", "message"], detail.EnumerateObject().Select(p => p.Name));
        Assert.Equal(code, detail.GetProperty("code").GetString());
        Assert.Equal(message, detail.GetProperty("message").GetString());
    }

    [Fact]
    public void A_missing_file_is_wrong_usage() =>
        IsFileError(Name("nothing"), "file.not_found", $"The file '{ForeignText.ForTerminal(Name("nothing"))}' does not exist.");

    [Theory]
    [InlineData("/dev/zero")]
    [InlineData("/dev/null")]
    [InlineData("/")]
    public void What_is_not_a_regular_file_is_wrong_usage(string path) =>
        IsFileError(path, "file.not_regular", $"'{path}' is not a regular file.");

    [Fact]
    public void A_file_without_the_right_to_read_is_wrong_usage()
    {
        Assert.SkipWhen(Environment.IsPrivilegedProcess, "root may read every file");
        var file = FileOf(Plan);
        File.SetUnixFileMode(file, UnixFileMode.None);

        IsFileError(file, "file.unreadable", $"The file '{ForeignText.ForTerminal(file)}' cannot be read. Permission is denied.");
    }

    [Fact]
    public void A_file_that_fails_in_the_read_is_wrong_usage() =>
        IsFileError("/proc/self/mem", "file.unreadable", "The file '/proc/self/mem' cannot be read.");

    [Theory]
    [InlineData("")]
    [InlineData("plan\0.yaml")]
    [InlineData("plan\ufffd.yaml")]
    public void A_path_that_cannot_be_used_asks_for_another_name(string path) =>
        IsFileError(
            path,
            "file.unreadable",
            $"The path '{ForeignText.ForTerminal(path)}' cannot be used. It is empty, or it has a NUL character, the character "
                + "U+FFFD or bytes that are not UTF-8. Rename the file.");

    // A line break, a terminal escape, a right-to-left override, a quote and a backslash in a name of a file.
    private const string HostileName = "a\nb\u001b]0;t\u0007\u202e'\\";

    private const string Shown = @"a\u000ab\u001b]0;t\u0007\u202e\u0027\\";

    [Fact]
    public void A_long_path_keeps_its_file_name_in_text_and_json()
    {
        var path = "/nothing/" + new string('d', 100) + "/\u001b[2J-plan.yaml";
        var shown = "/nothing/" + new string('d', 15) + "..." + new string('d', 25) + @"/\u001b[2J-plan.yaml";

        var (code, _, error) = Run("validate", "--plan", path);

        Assert.Equal(2, code);
        Assert.Equal(FileError("file.not_found", $"The file '{shown}' does not exist."), error);
        var json = Run("validate", "--plan", path, "--json").Error;
        Assert.Equal(
            $"The file '{shown}' does not exist.",
            JsonDocument.Parse(json).RootElement.GetProperty("error").GetProperty("message").GetString());
    }

    [Fact]
    public void Foreign_text_in_a_path_does_not_reach_the_terminal()
    {
        var (code, output, error) = Run("validate", "--plan", HostileName);

        Assert.Equal((2, ""), (code, output));
        Assert.Equal(FileError("file.not_found", $"The file '{Shown}' does not exist."), error);

        var json = Run("validate", "--plan", HostileName, "--json").Error;
        Assert.All(json.TrimEnd('\n'), c => Assert.InRange(c, ' ', '~'));
        Assert.Equal(
            $"The file '{Shown}' does not exist.",
            JsonDocument.Parse(json).RootElement.GetProperty("error").GetProperty("message").GetString());
    }

    // The name of the file is not in the output of an accepted plan at all.
    [Fact]
    public void A_file_with_a_hostile_name_is_read()
    {
        var (code, output, error) = Run("validate", "--plan", FileOf(Plan, HostileName));

        Assert.Equal((0, ""), (code, error));
        Assert.StartsWith("Plan 'probe-plan' is well formed.\n", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Foreign_text_in_a_plan_does_not_reach_the_terminal(bool json)
    {
        var file = Path.Combine(PlanCorpus.Root, "refused", "unknown-hostile-name.yaml");

        var (code, output, error) = json ? Run("validate", "--plan", file, "--json") : Run("validate", "--plan", file);

        Assert.Equal((3, ""), (code, output));
        Assert.All(error.TrimEnd('\n'), c => Assert.InRange(c, ' ', '~'));
    }

    // The pattern of a tool has no length limit, and the text output cuts a long one.
    [Fact]
    public void A_long_tool_is_cut_in_the_text_and_whole_in_the_json()
    {
        var tool = "a." + new string('b', 100);
        var file = FileOf(Plan.Replace("no.such_tool", tool, StringComparison.Ordinal));

        Assert.Contains($"  2. {tool[..64]}... (optional)\n", Run("validate", "--plan", file).Output, StringComparison.Ordinal);
        Assert.Contains($"\"{tool}\"", Run("validate", "--plan", file, "--json").Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("version: 2\n", 3)]
    [InlineData(null, 2)]
    public void An_error_message_that_cannot_be_written_keeps_the_exit_code(string? content, int expected)
    {
        var file = content is null ? Name("nothing") : FileOf(content);
        using var output = new StringWriter();

        var code = CommandLine.Run(CommandTable.Product, ["validate", "--plan", file], () => output, () => new ClosedWriter());

        Assert.Equal(expected, code);
    }

    /// <summary>Notes which options a handler looks at.</summary>
    private sealed class Watched(IReadOnlyDictionary<string, string?> options) : IReadOnlyDictionary<string, string?>
    {
        public HashSet<string> Seen { get; } = new(StringComparer.Ordinal);

        public string? this[string key] => Note(key, options[key]);

        public IEnumerable<string> Keys => options.Keys;

        public IEnumerable<string?> Values => options.Values;

        public int Count => options.Count;

        public bool ContainsKey(string key) => Note(key, options.ContainsKey(key));

        public bool TryGetValue(string key, [MaybeNullWhen(false)] out string? value)
        {
            Seen.Add(key);
            return options.TryGetValue(key, out value);
        }

        public IEnumerator<KeyValuePair<string, string?>> GetEnumerator() => options.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private T Note<T>(string key, T value)
        {
            Seen.Add(key);
            return value;
        }
    }

    // ADR-0035: the compiler does not prove that a handler and its declared options agree.
    [Fact]
    public void Each_handler_of_the_product_uses_each_of_its_options_and_json()
    {
        Assert.NotEmpty(CommandTable.Product.Commands);
        foreach (var command in CommandTable.Product.Commands)
        {
            var given = new Watched(command.Options.ToDictionary(o => o.Name, o => o.ValueName is null ? null : Name("nothing")));
            var answers = new List<string>();
            foreach (var json in new[] { false, true })
            {
                using var output = new StringWriter { NewLine = "\n" };
                using var error = new StringWriter { NewLine = "\n" };
                command.Handler(new Invocation(given, json, output, error));
                answers.Add(output.ToString() + error);
            }

            Assert.Equal(command.Options.Select(o => o.Name).Order(StringComparer.Ordinal), given.Seen.Order(StringComparer.Ordinal));
            Assert.NotEqual(answers[0], answers[1]);
        }
    }
}
