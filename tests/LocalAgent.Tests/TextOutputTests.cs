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

    [Fact]
    public void A_descriptor_that_is_not_open_gives_a_writer_that_fails_and_opens_nothing()
    {
        var writer = TextOutput.ForDescriptor(1_000_000, () => throw new InvalidOperationException("must not open"));

        Assert.Throws<IOException>(() => writer().WriteLine("x"));
    }

    [Fact]
    public void An_open_descriptor_gives_a_writer_over_its_stream()
    {
        using var file = File.OpenRead(typeof(TextOutputTests).Assembly.Location);
        using var stream = new MemoryStream();

        var writer = TextOutput.ForDescriptor((int)file.SafeFileHandle.DangerousGetHandle(), () => stream);
        writer().WriteLine("x");

        Assert.Equal("x\n"u8.ToArray(), stream.ToArray());
    }

    [Fact]
    public void A_descriptor_that_cannot_be_seen_gives_a_writer_that_fails_and_opens_nothing()
    {
        // As without /proc: the directory that would show the descriptor is not there.
        var writer = TextOutput.ForDescriptor(1, () => throw new InvalidOperationException("must not open"), "/nonexistent/fd/");

        Assert.Throws<IOException>(() => writer().WriteLine("x"));
    }
}
