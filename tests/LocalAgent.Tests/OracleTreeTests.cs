using LocalAgent.Documents;

namespace LocalAgent.Tests;

/// <summary>
/// Writes the trees of this program as JSON files, so that tests/oracles.py can compare them with independent tools
/// (ADR-0037). The program itself needs no command for that. The script fails for a tree that is missing.
/// </summary>
public class OracleTreeTests
{
    [Fact]
    public void The_trees_for_the_oracles_are_written()
    {
        var target = Path.Combine(AppContext.BaseDirectory, "oracle-trees");
        if (Directory.Exists(target))
        {
            Directory.Delete(target, recursive: true);
        }

        var written = Write(target, "accepted", Path.Combine(PlanCorpus.Root, "accepted"), "*");
        written += Write(target, "refused", Path.Combine(PlanCorpus.Root, "refused"), "*");
        written += Write(target, "examples", Path.Combine(Repository.Root, "examples"), "*.yaml");

        Assert.True(written > PlanCorpus.Accepted.Count);
    }

    // A file that the YAML layers refuse has no tree. A file that only the contract refuses has one.
    private static int Write(string target, string name, string source, string pattern)
    {
        var directory = Directory.CreateDirectory(Path.Combine(target, name));
        var written = 0;
        foreach (var file in Directory.EnumerateFiles(source, pattern))
        {
            var bytes = File.ReadAllBytes(file);
            if (bytes.Length > PlanReader.MaxBytes || DocumentText.Decode(bytes, out var text) is not null)
            {
                continue;
            }

            try
            {
                var json = YamlTreeReader.Read(text).Root.ToJsonString();
                File.WriteAllText(Path.Combine(directory.FullName, Path.GetFileName(file) + ".json"), json);
                written++;
            }
            catch (DocumentException)
            {
            }
        }

        return written;
    }
}
