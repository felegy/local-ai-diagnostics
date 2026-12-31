namespace LocalAgent.Tests;

internal static class Repository
{
    public static string Root { get; } = Find();

    private static string Find()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "LocalAgent.slnx")))
        {
            root = root.Parent ?? throw new InvalidOperationException("No repository around the tests.");
        }

        return root.FullName;
    }
}
