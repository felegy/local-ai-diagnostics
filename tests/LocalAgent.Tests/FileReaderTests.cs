using System.Net.Sockets;
using System.Runtime.InteropServices;
using LocalAgent.Host;

namespace LocalAgent.Tests;

public sealed class FileReaderTests : IDisposable
{
    private const int Limit = 100;

    // Far more than a refusal needs. A read that waits for a FIFO never ends, so the length changes no verdict.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly string _directory = Directory.CreateTempSubdirectory("local-agent-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [DllImport("libc", EntryPoint = "mkfifo", ExactSpelling = true)]
    private static extern int MakeFifo(ref byte path, uint mode);

    private string Name(string name) => Path.Combine(_directory, name);

    private string FileOf(int length, string name = "file")
    {
        File.WriteAllBytes(Name(name), Content(length));
        return Name(name);
    }

    private static byte[] Content(int length) => [.. Enumerable.Range(0, length).Select(i => (byte)i)];

    // The read runs in a thread of the pool. If it blocks, the test fails and the thread does not keep the runner alive.
    private static Task<FileReadResult> Read(string path, int limit = Limit) =>
        Task.Run(() => FileReader.Read(path, limit), TestContext.Current.CancellationToken)
            .WaitAsync(Patience, TestContext.Current.CancellationToken);

    private static async Task IsRead(byte[] expected, string path, int limit = Limit)
    {
        var result = await Read(path, limit);
        Assert.Null(result.Error);
        Assert.Equal(expected, result.Bytes);
    }

    private static async Task IsRefused(FileReadError expected, string path, int limit = Limit)
    {
        var result = await Read(path, limit);
        Assert.Equal(expected, result.Error);
        Assert.Null(result.Bytes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(Limit - 1)]
    [InlineData(Limit)]
    public Task A_regular_file_up_to_the_limit_gives_its_bytes(int length) => IsRead(Content(length), FileOf(length));

    [Theory]
    [InlineData(Limit + 1)]
    [InlineData(Limit * 1000)]
    public Task A_file_above_the_limit_is_too_large(int length) => IsRefused(FileReadError.TooLarge, FileOf(length));

    [Fact]
    public async Task With_the_limit_zero_only_an_empty_file_is_read()
    {
        await IsRead([], FileOf(0), limit: 0);
        await IsRefused(FileReadError.TooLarge, FileOf(1), limit: 0);
    }

    // The limit is a constant of the program, so a wrong one is an error of the programmer and not of the file.
    [Theory]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void A_limit_that_no_buffer_can_hold_is_an_error_of_the_caller(int limit) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => FileReader.Read(FileOf(1), limit));

    // The kernel makes these files while they are read. Their reported size is 0, and one read gives only a part.
    [Fact]
    public async Task A_file_that_reports_no_size_and_gives_short_reads_is_read_to_its_end()
    {
        const string maps = "/proc/self/maps";
        Assert.Equal(0, new FileInfo(maps).Length);

        var result = await Read(maps, 16 * 1024 * 1024);

        Assert.Null(result.Error);
        // One read gives at most one memory page of 4096 bytes. The test process has far more mappings than fit there.
        Assert.True(result.Bytes!.Length > 2 * 4096, $"only {result.Bytes.Length} bytes");
        Assert.Equal((byte)'\n', result.Bytes[^1]);
        await IsRefused(FileReadError.TooLarge, maps, 4096 + 1);
    }

    // The memory of the process looks like a regular file, but nothing is mapped at its start, so the read gives an error.
    [Fact]
    public Task An_error_during_the_read_fails_without_an_exception() => IsRefused(FileReadError.Failed, "/proc/self/mem");

    [Fact]
    public Task A_name_with_characters_outside_of_ASCII_is_read() =>
        IsRead(Content(3), FileOf(3, "árvíztűrő 日本 😀"));

    [Fact]
    public Task A_link_to_a_regular_file_is_followed()
    {
        File.CreateSymbolicLink(Name("link"), FileOf(5));
        return IsRead(Content(5), Name("link"));
    }

    [Fact]
    public Task A_dangling_link_is_missing()
    {
        File.CreateSymbolicLink(Name("link"), Name("nothing"));
        return IsRefused(FileReadError.Missing, Name("link"));
    }

    [Fact]
    public Task A_link_to_itself_fails()
    {
        File.CreateSymbolicLink(Name("link"), Name("link"));
        return IsRefused(FileReadError.Failed, Name("link"));
    }

    [Fact]
    public async Task A_missing_file_or_directory_is_missing()
    {
        await IsRefused(FileReadError.Missing, Name("nothing"));
        await IsRefused(FileReadError.Missing, Name("nothing/file"));
        await IsRefused(FileReadError.Missing, FileOf(1) + "/below-a-file");
    }

    [Fact]
    public async Task A_directory_is_not_a_regular_file()
    {
        await IsRefused(FileReadError.NotRegularFile, _directory);
        await IsRefused(FileReadError.NotRegularFile, "/");
    }

    [Fact]
    public async Task A_FIFO_is_not_a_regular_file_and_does_not_block()
    {
        Assert.True(NativePath.TryEncode(Name("fifo"), out var path));
        Assert.Equal(0, MakeFifo(ref path[0], 0x180)); // 0600
        File.CreateSymbolicLink(Name("link"), Name("fifo"));

        await IsRefused(FileReadError.NotRegularFile, Name("fifo"));
        await IsRefused(FileReadError.NotRegularFile, Name("link"));
    }

    [Fact]
    public async Task A_socket_is_not_a_regular_file()
    {
        using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        socket.Bind(new UnixDomainSocketEndPoint(Name("socket")));

        await IsRefused(FileReadError.NotRegularFile, Name("socket"));
    }

    [Theory]
    [InlineData("/dev/zero")]
    [InlineData("/dev/null")]
    public Task A_device_is_not_a_regular_file(string device) => IsRefused(FileReadError.NotRegularFile, device);

    [Fact]
    public async Task A_file_without_the_right_to_read_is_denied()
    {
        Assert.SkipWhen(Environment.IsPrivilegedProcess, "root may read every file");
        var file = FileOf(1);
        File.SetUnixFileMode(file, UnixFileMode.None);

        await IsRefused(FileReadError.Denied, file);
    }

    [Fact]
    public async Task A_file_below_a_closed_directory_is_denied()
    {
        Assert.SkipWhen(Environment.IsPrivilegedProcess, "root may enter every directory");
        Directory.CreateDirectory(Name("closed"));
        var file = FileOf(1, "closed/file");
        File.SetUnixFileMode(Name("closed"), UnixFileMode.None);
        try
        {
            await IsRefused(FileReadError.Denied, file);
        }
        finally
        {
            // Without the right to enter it, the cleanup cannot delete it.
            File.SetUnixFileMode(Name("closed"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("plan\0.yaml")]
    [InlineData("plan\ufffd.yaml")]
    public Task A_path_that_the_helper_refuses_fails(string path) => IsRefused(FileReadError.Failed, path);

    [Fact]
    public Task A_name_that_is_too_long_fails() => IsRefused(FileReadError.Failed, Name(new string('x', 5000)));

    // Counts only the descriptors on the file of this test, because other tests run in the same process. A lost handle would
    // keep its descriptor until the garbage collector finds it, so the count comes at once.
    [Fact]
    public void Refusals_after_the_open_and_reads_leave_no_descriptor_open()
    {
        var file = FileOf(Limit + 1);
        for (var i = 0; i < 5000; i++)
        {
            Assert.Equal(FileReadError.TooLarge, FileReader.Read(file, Limit).Error);
            Assert.Null(FileReader.Read(file, Limit + 1).Error);
        }

        Assert.Equal(0, Directory.EnumerateFileSystemEntries("/proc/self/fd").Count(f => new FileInfo(f).LinkTarget == file));
    }
}
