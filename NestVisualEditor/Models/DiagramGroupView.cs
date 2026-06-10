namespace NestVisualEditor.Models;

public sealed record DiagramGroupView(
    Guid StructureId,
    string Title,
    StructureState State,
    double X,
    double Y,
    double Width,
    double Height);
