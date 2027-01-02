using System.Text.Json.Nodes;

namespace LocalAgent.Documents;

/// <summary>
/// The JSON form of a document, with the place of every node. A later check, for example of the parameters of a step, can so name
/// a line and a column too.
/// </summary>
internal sealed class DocumentTree(DocumentText text)
{
    private readonly Dictionary<JsonNode, (int Key, int Value)> _offsets = new(ReferenceEqualityComparer.Instance);

    // The parser gives a node for every document, so this is set before anybody else sees the tree.
    public JsonNode Root { get; private set; } = null!;

    public void SetRoot(JsonNode root, int offset)
    {
        Root = root;
        Add(root, offset, offset);
    }

    public void Add(JsonNode node, int keyOffset, int valueOffset) => _offsets.Add(node, (keyOffset, valueOffset));

    /// <summary>Where the value starts.</summary>
    public int OffsetOf(JsonNode node) => _offsets[node].Value;

    /// <summary>Where the key of this value starts. For an item of a list it is the value itself.</summary>
    public int KeyOffsetOf(JsonNode node) => _offsets[node].Key;

    public (int Line, int Column) PositionOf(JsonNode node) => text.PositionOf(OffsetOf(node));

    public DocumentError ErrorOf(DocumentException refused) => text.ErrorOf(refused);
}
