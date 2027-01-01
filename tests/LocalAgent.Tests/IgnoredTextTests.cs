using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

/// <summary>
/// The parser drops some text without an event. A reader of the file would see text that the program does not know about. So
/// text that is not a comment is in the tree, or the plan is refused.
/// </summary>
public class IgnoredTextTests
{
    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    [Theory]
    [InlineData("hidden")]
    [InlineData("%hidden")]
    [InlineData("\n%hidden\n")]
    [InlineData("\nhidden\n")]
    [InlineData("\n%hidden\n...\n")]
    [InlineData("\n...\n%hidden\n")]
    [InlineData("\n--- hidden\n")]
    [InlineData(" hidden ")]
    [InlineData("]hidden")]
    [InlineData("!hidden ")]
    [InlineData("&hidden ")]
    [InlineData("|hidden\n")]
    public void Text_at_any_place_is_in_the_tree_or_the_plan_is_refused(string text)
    {
        // In a comment the text is ignored on purpose.
        var plans = PlanCorpus.Accepted.Select(PlanCorpus.ReadAccepted).Where(b => b.Length < 1024)
            .Select(Encoding.UTF8.GetString).Where(p => !p.Contains('#', StringComparison.Ordinal)).ToList();
        Assert.True(plans.Count > 5);

        foreach (var plan in plans)
        {
            for (var at = 0; at <= plan.Length; at++)
            {
                var changed = plan.Insert(at, text);
                if (DocumentText.Decode(Encoding.UTF8.GetBytes(changed), out var decoded) is not null)
                {
                    continue;
                }

                try
                {
                    var tree = YamlTreeReader.Read(decoded).Root.ToJsonString(Plain);
                    Assert.True(tree.Contains("hidden", StringComparison.Ordinal), $"At {at} the text is ignored: {changed}");
                }
                catch (DocumentException)
                {
                }
            }
        }
    }
}
