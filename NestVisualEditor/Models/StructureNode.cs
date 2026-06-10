namespace NestVisualEditor.Models;

public sealed class StructureNode
{
    public StructureNode(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; }

    public string Name { get; set; }
}
