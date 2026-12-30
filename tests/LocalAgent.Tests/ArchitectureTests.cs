namespace LocalAgent.Tests;

public class ArchitectureTests
{
    [Theory]
    [InlineData("System.Net")]
    [InlineData("System.Reflection")]
    public void The_sources_do_not_use_a_forbidden_namespace(string forbidden)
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
