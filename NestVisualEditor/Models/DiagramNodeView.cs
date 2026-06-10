namespace NestVisualEditor.Models;

public sealed record DiagramNodeView(
    Guid StructureId,
    Guid NodeId,
    string PartName,
    StructureState State,
    bool IsRoot,
    double X,
    double Y,
    double Width,
    double Height);
