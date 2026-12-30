using System.Text;

namespace LocalAgent.Cli;

/// <summary>Stands for a stream that cannot be opened. It fails at the first write, so only a run that writes there fails.</summary>
internal sealed class ClosedWriter : TextWriter
{
    public override Encoding Encoding => Encoding.UTF8;

    public override void Write(char value) => throw new IOException("The stream is not open.");
}
