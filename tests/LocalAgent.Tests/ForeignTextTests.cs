namespace LocalAgent.Tests;

public class ForeignTextTests
{
    // A path keeps 24 UTF-16 units of its start and 40 of its end.
    private static string Head(char c) => new(c, 24);

    private static string Tail(char c) => new(c, 40);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(63)]
    [InlineData(64)]
    public void A_path_up_to_64_characters_is_whole(int length) =>
        Assert.Equal(new string('a', length), ForeignText.ForPath(new string('a', length)));

    [Theory]
    [InlineData(65)]
    [InlineData(100_000)]
    public void A_longer_path_is_cut_in_the_middle(int length)
    {
        var path = Head('s') + new string('m', length - 64) + Tail('e');

        Assert.Equal(Head('s') + "..." + Tail('e'), ForeignText.ForPath(path));
    }

    [Fact]
    public void The_file_name_at_the_end_stays() =>
        Assert.Equal(
            "/home/someone/a/very/lon...ectory/of/the/plans/hdmi-resolution.yaml",
            ForeignText.ForPath("/home/someone/a/very/long/way/to/a/directory/of/the/plans/hdmi-resolution.yaml"));

    [Fact]
    public void A_long_file_name_alone_keeps_its_start_and_its_end() =>
        Assert.Equal(
            "plan-of-the-first-laptop...the-monitor-on-the-second-connector.yaml",
            ForeignText.ForPath("plan-of-the-first-laptop-with-a-problem-of-the-monitor-on-the-second-connector.yaml"));

    [Theory]
    [InlineData('\u001b', @"\u001b")]
    [InlineData('\n', @"\u000a")]
    [InlineData('\u202e', @"\u202e")]
    [InlineData('\'', @"\u0027")]
    [InlineData('\\', @"\\")]
    public void Characters_that_need_escapes_are_escaped_on_both_sides_and_no_escape_is_split(char c, string shown)
    {
        var expected = string.Concat(Enumerable.Repeat(shown, 24)) + "..." + string.Concat(Enumerable.Repeat(shown, 40));

        Assert.Equal(expected, ForeignText.ForPath(new string(c, 1000)));
    }

    private const string Pair = "\ud83d\ude00";

    private const string ShownPair = @"\ud83d\ude00";

    [Fact]
    public void A_pair_that_ends_at_the_cut_stays_whole()
    {
        var path = new string('s', 22) + Pair + new string('m', 10) + Pair + new string('e', 38);

        Assert.Equal(new string('s', 22) + ShownPair + "..." + ShownPair + new string('e', 38), ForeignText.ForPath(path));
    }

    // Both halves go, so the shown text is one unit shorter on that side.
    [Fact]
    public void A_pair_across_the_cut_is_left_out()
    {
        var path = new string('s', 23) + Pair + new string('m', 10) + Pair + new string('e', 39);

        Assert.Equal(new string('s', 23) + "..." + new string('e', 39), ForeignText.ForPath(path));
    }

    [Fact]
    public void Other_text_is_still_cut_at_its_end() =>
        Assert.Equal(new string('a', 64) + "...", ForeignText.ForTerminal(new string('a', 64) + "b"));
}
