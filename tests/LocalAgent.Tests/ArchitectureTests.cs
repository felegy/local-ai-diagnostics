using LocalAgent.Cli;

namespace LocalAgent.Tests;

public class ArchitectureTests
{
    // The .NET assemblies that the program may use. A new one is a decision: think about what it lets the program do before
    // you add it. System.Net.* (network) and System.Diagnostics.Process (starting programs) are not here.
    private static readonly string[] Allowed =
    [
        "System.Collections",
        "System.Console",
        "System.Linq",
        "System.Memory",
        "System.Runtime",
        "System.Runtime.InteropServices", // Marshal, for the imports of the module Host. NativeImportTests limits its use
        "System.Text.Encoding.Extensions", // UTF8Encoding, for the output
        "System.Text.Json",
        "System.Text.RegularExpressions", // generated patterns
        "YamlDotNet", // the only run-time package (ADR-0042)
    ];

    // This sees what the compiler put into local-agent.dll, however the code or the project file names it. It cannot see what
    // one of the allowed assemblies can do by itself (System.Runtime reads files and environment variables) or what a package
    // does inside. NativeImportTests looks at the native functions.
    [Fact]
    public void The_program_references_only_allowed_assemblies()
    {
        var referenced = typeof(CommandTable).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        Assert.NotEmpty(referenced);
        Assert.Empty(referenced.Except(Allowed, StringComparer.Ordinal));
    }

    // A search for two texts, no more. Reflection is part of System.Runtime, so the test above cannot see it. This search
    // misses code that needs neither text, for example "var methods = typeof(T).GetMethods();" or a global using in a project
    // file. System.Net is searched too, because a few of its types are in System.Runtime.
    [Theory]
    [InlineData("System.Net")]
    [InlineData("System.Reflection")]
    public void The_sources_do_not_name_a_forbidden_namespace(string forbidden)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "LocalAgent.slnx")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var source = Path.Combine(root.FullName, "src");

        // bin and obj hold generated files, not sources.
        var files = Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(source, f).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .ToList();

        Assert.NotEmpty(files);
        Assert.All(files, f => Assert.DoesNotContain(forbidden, File.ReadAllText(f), StringComparison.Ordinal));
    }
}
