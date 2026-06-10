namespace NestVisualEditor.Models;

public sealed record DiagramPartView(
    Guid StructureId,
    Guid PartNodeId,
    string Name,
    string Status,
    StructureState State,
    bool IsRoot,
    double X1,
    double Y1,
    double X2,
    double Y2,
    double LabelX,
    double LabelY,
    double LabelWidth,
    double LabelHeight);
