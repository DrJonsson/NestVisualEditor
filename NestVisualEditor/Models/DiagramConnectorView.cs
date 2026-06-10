namespace NestVisualEditor.Models;

public sealed record DiagramConnectorView(
    Guid StructureId,
    string ConnectorKey,
    double X,
    double Y,
    double Radius);
