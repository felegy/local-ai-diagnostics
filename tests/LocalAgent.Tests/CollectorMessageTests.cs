using LocalAgent.Capabilities;

namespace LocalAgent.Tests;

public class CollectorMessageTests
{
    private static CollectorResult Result(CollectorStatus status, params string[] warnings) =>
        new(status, warnings, [], Truncated: false, TimeSpan.Zero, ExitCode: null, EvidenceOrigin.HostRoot, ProgramVersion: null);

    [Theory]
    [InlineData("Unavailable")]
    [InlineData("Denied")]
    [InlineData("Timeout")]
    [InlineData("Failed")]
    public void A_result_that_is_not_ok_needs_a_warning(string name)
    {
        var status = Enum.Parse<CollectorStatus>(name);

        Assert.Throws<ArgumentException>(() => Result(status));
        Assert.Equal(["why"], Result(status, "why").Warnings);
    }

    [Fact]
    public void A_good_result_needs_no_warning()
    {
        Assert.Empty(Result(CollectorStatus.Ok).Warnings);
    }

    // The messages must not say how the work is done (ADR-0034), so no stream, socket, process or class of a collector is in them.
    [Theory]
    [InlineData(typeof(CollectorRequest))]
    [InlineData(typeof(CollectorResult))]
    [InlineData(typeof(CollectorArtifact))]
    public void A_message_holds_only_plain_values(Type message)
    {
        Type[] plain =
        [
            typeof(string), typeof(int), typeof(int?), typeof(bool), typeof(TimeSpan), typeof(CancellationToken), typeof(ReadOnlyMemory<byte>),
            typeof(IReadOnlyList<string>), typeof(IReadOnlyList<CollectorArtifact>), typeof(CapabilityLimits),
            typeof(Documents.CapabilityParams), typeof(CollectorStatus), typeof(EvidenceOrigin),
        ];

        Assert.Empty(message.GetProperties().Select(p => p.PropertyType).Except(plain));
    }
}
