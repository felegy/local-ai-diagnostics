using System.Text;
using LocalAgent.Host;

namespace LocalAgent.Tests;

public class NativePathTests
{
    [Theory]
    [InlineData("a")]
    [InlineData("/dir/plan.yaml")]
    [InlineData("árvíztűrő 日本 😀")] // two, three and four bytes for one character
    [InlineData("line\nbreak")] // a legal file name
    public void A_path_becomes_its_UTF8_bytes_and_one_zero_byte(string path)
    {
        Assert.True(NativePath.TryEncode(path, out var bytes));
        Assert.Equal([.. Encoding.UTF8.GetBytes(path), 0], bytes);
    }

    // The buffer has exactly the needed size, so a missing zero byte cannot hide behind spare zeros. Many lengths, because a
    // wrong size could be right for some of them.
    [Fact]
    public void The_zero_byte_is_the_last_byte_and_the_only_zero_for_every_length()
    {
        for (var length = 1; length <= 5000; length++)
        {
            Assert.True(NativePath.TryEncode(new string('x', length), out var bytes));
            Assert.Equal(length + 1, bytes.Length);
            Assert.Equal(length, Array.IndexOf(bytes, (byte)0));
        }
    }

    public static TheoryData<string> Refused =>
    [
        "",
        "\0",
        "plan.yaml\0",
        "plan\0.yaml",
        "\ud800", // a high surrogate alone
        "plan\ud83d.yaml",
        "plan.yaml\udc00", // a low surrogate alone
        "\ude00\ud83d", // a pair in the wrong order
        "\ufffd",
        "plan\ufffd.yaml",
    ];

    // The runner cannot show some of these characters in a name, so the cases are not listed one by one.
    [Theory]
    [MemberData(nameof(Refused), DisableDiscoveryEnumeration = true)]
    public void A_path_that_can_name_another_file_is_refused(string path)
    {
        Assert.False(NativePath.TryEncode(path, out var bytes));
        Assert.Empty(bytes);
    }
}
