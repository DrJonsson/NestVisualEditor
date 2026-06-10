namespace NestVisualEditor.Models;

public sealed record DiagramMatchView(
    Guid StructureId,
    Guid SimpleId,
    IReadOnlyList<string> Values,
    double X,
    double Y,
    double Width,
    double Height,
    double LinkX1,
    double LinkY1,
    double LinkX2,
    double LinkY2);
