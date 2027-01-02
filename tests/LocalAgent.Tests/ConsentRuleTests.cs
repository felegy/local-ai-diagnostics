using LocalAgent.Capabilities;
using LocalAgent.Policy;

namespace LocalAgent.Tests;

public class ConsentRuleTests
{
    // The table of docs/architecture/cli.md#consent, each cell with and without a host capability. The names are texts, because
    // the types are internal and a test method is public.
    [Theory]
    // Sensitivity, host, Terminal, --yes, No terminal
    [InlineData("Low", false, "Run", "Run", "Run")]
    [InlineData("Personal", false, "AskYesNo", "Run", "NeedsPerson")]
    [InlineData("SecretProne", false, "AskCapabilityId", "AskCapabilityId", "NeedsPerson")]
    [InlineData("Low", true, "AskCapabilityId", "AskCapabilityId", "NeedsPerson")]
    [InlineData("Personal", true, "AskCapabilityId", "AskCapabilityId", "NeedsPerson")]
    [InlineData("SecretProne", true, "AskCapabilityId", "AskCapabilityId", "NeedsPerson")]
    public void Every_cell_of_the_table_is_kept(string sensitivity, bool host, string terminal, string yes, string noTerminal)
    {
        var highest = Enum.Parse<Sensitivity>(sensitivity);

        Assert.Equal(terminal, ConsentRule.Decide(highest, host, yes: false, terminal: true).ToString());
        Assert.Equal(yes, ConsentRule.Decide(highest, host, yes: true, terminal: true).ToString());
        Assert.Equal(noTerminal, ConsentRule.Decide(highest, host, yes: false, terminal: false).ToString());
    }

    // The table has no cell for --yes without a terminal. --yes is the answer to y/N, so nothing is left to ask. A typed id
    // has no such answer, so a person is still needed.
    [Theory]
    [InlineData("Low", false, "Run")]
    [InlineData("Personal", false, "Run")]
    [InlineData("SecretProne", false, "NeedsPerson")]
    [InlineData("Low", true, "NeedsPerson")]
    [InlineData("Personal", true, "NeedsPerson")]
    [InlineData("SecretProne", true, "NeedsPerson")]
    public void Without_a_terminal_yes_answers_only_the_simple_question(string sensitivity, bool host, string expected)
    {
        Assert.Equal(expected, ConsentRule.Decide(Enum.Parse<Sensitivity>(sensitivity), host, yes: true, terminal: false).ToString());
    }

    [Fact]
    public void An_unknown_sensitivity_gets_the_strictest_rule()
    {
        Assert.Equal(ConsentDecision.AskCapabilityId, ConsentRule.Decide((Sensitivity)9, false, yes: true, terminal: true));
        Assert.Equal(ConsentDecision.NeedsPerson, ConsentRule.Decide((Sensitivity)(-1), false, yes: true, terminal: false));
    }
}
