using LocalAgent.Cli;

namespace LocalAgent.Tests;

public sealed class StandardDescriptorsTests : IDisposable
{
    // No process has this many descriptors, so it is closed. The tests cannot close 0, 1 or 2, because the runner uses them.
    private const int Closed = 1_000_000;

    private readonly string _directory = Directory.CreateTempSubdirectory("local-agent-").FullName;

    public void Dispose() => Directory.Delete(_directory);

    // How many descriptors of this process are open on the directory of the test.
    private int OpenOnDirectory() =>
        Directory.EnumerateFileSystemEntries("/proc/self/fd").Count(f => new FileInfo(f).LinkTarget == _directory);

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

    [Fact]
    public void Each_closed_descriptor_is_held_by_one_open_directory()
    {
        var held = StandardDescriptors.HoldClosed([Closed, Closed + 1], _directory);

        Assert.Equal(2, OpenOnDirectory());
        Assert.All(held, h => h.Dispose());
        Assert.Equal(0, OpenOnDirectory());
    }

    [Fact]
    public void Nothing_is_opened_for_a_descriptor_that_is_open()
    {
        using var file = File.OpenRead(typeof(StandardDescriptorsTests).Assembly.Location);

        Assert.Empty(StandardDescriptors.HoldClosed([(int)file.SafeFileHandle.DangerousGetHandle()], _directory));
        Assert.Equal(0, OpenOnDirectory());
    }

    [Fact]
    public void A_directory_that_cannot_be_opened_holds_nothing_and_throws_nothing() =>
        Assert.Empty(StandardDescriptors.HoldClosed([Closed], Path.Combine(_directory, "missing")));
}
