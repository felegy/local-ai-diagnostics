namespace LocalAgent.Cli;

/// <summary>
/// Makes each failed write to a standard stream an IOException. The stream of the runtime gives other types for some errors:
/// ArgumentOutOfRangeException for EFBIG and OperationCanceledException for ECANCELED (docs/architecture/verified-facts.md).
/// Only the write of the runtime runs inside the two catches, so the same types from the code of this program stay bugs.
/// </summary>
internal sealed class OutputStream(Stream inner) : Stream
{
    public override bool CanRead => false;

    public override bool CanSeek => false;

    public override bool CanWrite => inner.CanWrite;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    public override void Write(ReadOnlySpan<byte> buffer)
    {
        try
        {
            inner.Write(buffer);
        }
        catch (Exception e) when (IsOtherWriteFailure(e))
        {
            throw Failure(e);
        }
    }

    public override void Flush()
    {
        try
        {
            inner.Flush();
        }
        catch (Exception e) when (IsOtherWriteFailure(e))
        {
            throw Failure(e);
        }
    }

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    private static bool IsOtherWriteFailure(Exception e) => e is ArgumentOutOfRangeException or OperationCanceledException;

    private static IOException Failure(Exception cause) => new("A write to the stream failed.", cause);
}
