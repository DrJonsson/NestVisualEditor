namespace NestVisualEditor.Models;

public sealed class DiagramView
{
    public List<DiagramGroupView> Groups { get; } = [];

    public List<DiagramConnectorView> Connectors { get; } = [];

    public List<DiagramPartView> Parts { get; } = [];

    public List<DiagramNodeView> Nodes { get; } = [];

    public List<DiagramSimpleView> Simples { get; } = [];

    public List<DiagramMatchView> Matches { get; } = [];

    public List<DiagramLinkView> Links { get; } = [];

    public double Width { get; set; } = 1200;

    public double Height { get; set; } = 720;
}
