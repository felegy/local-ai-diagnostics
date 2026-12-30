using LocalAgent.Cli;

namespace LocalAgent.Tests;

public class StandardDescriptorsTests
{
    // No process has this many descriptors, so it is closed. The tests cannot close 0, 1 or 2, because the runner uses them.
    private const int Closed = 1_000_000;

    [Fact]
    public void The_look_tells_open_from_closed_and_closes_nothing()
    {
        using var file = File.OpenRead(typeof(StandardDescriptorsTests).Assembly.Location);
        var descriptor = (int)file.SafeFileHandle.DangerousGetHandle();

        Assert.True(StandardDescriptors.IsOpen(descriptor));
        // The look does not own the descriptor, so it must not close it.
        Assert.True(StandardDescriptors.IsOpen(descriptor));

        Assert.False(StandardDescriptors.IsOpen(Closed));
        Assert.False(StandardDescriptors.IsOpen(-1));
    }
}
