using LocalAgent.Cli;

namespace LocalAgent.Tests;

public class TextOutputTests
{
    [Fact]
    public void Text_is_written_as_UTF_8_without_a_byte_order_mark()
    {
        using var stream = new MemoryStream();

        TextOutput.Over(stream).WriteLine("é");

        // No flush here: a line must reach the stream at once, so that a failed write is seen where it happens.
        Assert.Equal([0xc3, 0xa9, 0x0a], stream.ToArray());
    }
}
