namespace NestVisualEditor.Models;

public sealed record DiagramSimpleView(
    Guid StructureId,
    Guid SimpleId,
    Guid ParentNodeId,
    string Value,
    SimpleComparison Comparison,
    IReadOnlyList<string> Matches,
    StructureState State,
    double X,
    double Y,
    double Width,
    double Height);
