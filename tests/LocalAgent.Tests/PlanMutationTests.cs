using System.Diagnostics;
using LocalAgent.Documents;

namespace LocalAgent.Tests;

public class PlanMutationTests
{
    private const int Rounds = 20_000;

    // One input needs far less than a millisecond. The limit is high, so that a busy machine does not fail the test.
    private static readonly TimeSpan MaxTime = TimeSpan.FromSeconds(5);

    // Characters with a meaning in YAML. Random bytes alone are nearly always only invalid UTF-8.
    private static readonly byte[] Special = [.. "\t\n\r :-?{}[],#'\"|>&*!%@`~<01\\=.eux+"u8, 0x00, 0x1B, 0xC2, 0x85, 0xE2, 0x80, 0xA8, 0xFF];

    [Fact]
    public void Every_changed_plan_ends_in_a_plan_or_in_the_error_type()
    {
        var plans = PlanCorpus.Accepted.Select(PlanCorpus.ReadAccepted).Where(b => b.Length < 2048).ToList();
        var accepted = 0;

        // The round is the seed, so a failure can be repeated alone.
        for (var seed = 0; seed < Rounds; seed++)
        {
            var bytes = Change(plans, new Random(seed));
            var clock = Stopwatch.StartNew();
            try
            {
                if (PlanReader.TryRead(bytes, out var plan, out var error))
                {
                    accepted++;
                    Assert.Null(error);
                    Assert.Equal(1, plan.Plan.Version);
                }
                else
                {
                    Assert.True(error.Line >= 1 && error.Column >= 1);
                    Assert.NotEqual(ContractReader.SecondBarrier, error.Message);
                }

                Assert.InRange(clock.Elapsed, TimeSpan.Zero, MaxTime);
            }
            catch (Exception e)
            {
                Assert.Fail($"Seed {seed}, input {Convert.ToBase64String(bytes)}: {e}");
            }
        }

        // If nearly all or nearly no changed plans pass, the changes do not test much.
        Assert.InRange(accepted, Rounds / 50, Rounds / 2);
    }

    private static byte[] Change(List<byte[]> plans, Random random)
    {
        var bytes = plans[random.Next(plans.Count)].ToList();
        for (var changes = random.Next(1, 5); changes > 0; changes--)
        {
            var at = random.Next(bytes.Count);
            var value = random.Next(4) == 0 ? (byte)random.Next(256) : Special[random.Next(Special.Length)];
            switch (random.Next(4))
            {
                case 0:
                    bytes[at] = value;
                    break;
                case 1:
                    bytes.Insert(at, value);
                    break;
                case 2 when bytes.Count > 1:
                    bytes.RemoveAt(at);
                    break;
                default:
                    var length = random.Next(1, Math.Min(40, bytes.Count - at) + 1);
                    bytes.InsertRange(random.Next(bytes.Count + 1), bytes.GetRange(at, length));
                    break;
            }
        }

        return [.. bytes];
    }
}
