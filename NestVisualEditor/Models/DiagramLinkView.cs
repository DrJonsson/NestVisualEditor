namespace NestVisualEditor.Models;

public sealed record DiagramLinkView(
    Guid StructureId,
    Guid ParentNodeId,
    Guid ChildNodeId,
    double X1,
    double Y1,
    double X2,
    double Y2);
