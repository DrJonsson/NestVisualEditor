namespace NestVisualEditor.Models;

public sealed class StructureSimple
{
    public StructureSimple(Guid id, Guid parentNodeId)
    {
        Id = id;
        ParentNodeId = parentNodeId;
    }

    public Guid Id { get; }

    public Guid ParentNodeId { get; set; }

    public string Value { get; set; } = string.Empty;

    public SimpleComparison Comparison { get; set; } = SimpleComparison.Equals;

    public List<string> Matches { get; } = [];

    public bool HasValue => !string.IsNullOrWhiteSpace(Value);
}
