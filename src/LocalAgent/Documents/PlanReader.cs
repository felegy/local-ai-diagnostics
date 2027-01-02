using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace LocalAgent.Documents;

/// <summary>
/// A plan with a valid form. That is no permission: the registry and the policy decide what runs (ADR-0022). The tree is what the
/// record was made from, with the places in the file.
/// </summary>
internal sealed record PlanDocument(DiagnosticPlan Plan, DocumentTree Tree)
{
    /// <summary>An error about the tool of a step, with the place of its id.</summary>
    /// <param name="step">The index in <see cref="DiagnosticPlan.Collect"/>.</param>
    /// <param name="message">Safe to show: foreign text in it went through <see cref="ForeignText"/>.</param>
    public DocumentError ErrorAtTool(int step, string code, string message) =>
        Tree.ErrorOf(new(code, message, Tree.OffsetOf(StepAt(step)["tool"]!)));

    /// <summary>Checks the parameters of a step against the contract of its capability. A step without params is checked too.</summary>
    /// <param name="contract">The metadata of a type below <see cref="CapabilityParams"/>.</param>
    public bool TryReadParams(
        int step, JsonTypeInfo contract, [NotNullWhen(true)] out CapabilityParams? parameters, [NotNullWhen(false)] out DocumentError? error)
    {
        parameters = null;
        error = null;
        try
        {
            parameters = (CapabilityParams)ContractReader.ReadField(
                Tree, StepAt(step), "params", contract, string.Create(CultureInfo.InvariantCulture, $"collect[{step}]"));
            return true;
        }
        catch (DocumentException e)
        {
            error = Tree.ErrorOf(e);
            return false;
        }
    }

    // The tree and not the record, because only the tree has the places. The record was made from it, so the step is there.
    private JsonObject StepAt(int step) => Tree.Root["collect"]![step]!.AsObject();
}

internal static class PlanReader
{
    /// <summary>A caller that reads a file can stop one byte after this limit.</summary>
    public const int MaxBytes = 64 * 1024;

    /// <summary>The error of a file above <see cref="MaxBytes"/>, also for a caller that did not read the whole file.</summary>
    public static DocumentError TooLarge() => new(ErrorCodes.TooLarge, $"The file is larger than {MaxBytes} bytes.", 1, 1);

    /// <summary>
    /// Every input ends in a plan or in one error. If a document has several errors, the layers decide which one comes: first the
    /// size, then the characters, then the YAML profile, then the contract. In a layer it is the first one in the file, with two
    /// exceptions in the contract: a wrong version comes before all others, and a missing field comes after the errors in the
    /// fields that are there.
    /// </summary>
    public static bool TryRead(
        ReadOnlySpan<byte> utf8, [NotNullWhen(true)] out PlanDocument? plan, [NotNullWhen(false)] out DocumentError? error)
    {
        plan = null;
        error = null;
        if (utf8.Length > MaxBytes)
        {
            error = TooLarge();
            return false;
        }

        var refused = DocumentText.Decode(utf8, out var text);
        if (refused is null)
        {
            try
            {
                var tree = YamlTreeReader.Read(text);
                plan = new(ContractReader.Read(tree, ContractJson.Default.DiagnosticPlan), tree);
                return true;
            }
            catch (DocumentException e)
            {
                refused = e;
            }
        }

        error = text.ErrorOf(refused);
        return false;
    }
}
