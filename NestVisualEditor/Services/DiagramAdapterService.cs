using NestVisualEditor.Models;

namespace NestVisualEditor.Services;

public sealed class DiagramAdapterService
{
    private const double PartXGap = 190;
    private const double LeafYGap = 120;
    private const double ConnectorRadius = 6;
    private const double PartLabelWidth = 112;
    private const double PartLabelHeight = 30;
    private const double SimpleWidth = 160;
    private const double SimpleHeight = 62;
    private const double MatchPanelWidth = 176;
    private const double MatchPanelBaseHeight = 46;
    private const double MatchPanelRowHeight = 20;
    private const double MatchPanelXGap = 34;
    private const int VisibleMatchLimit = 3;

    public DiagramView Build(IEnumerable<WorkspaceStructure> structures)
    {
        var view = new DiagramView();
        foreach (var structure in structures)
        {
            AddStructure(view, structure);
        }

        var maxPartX = view.Parts.Count == 0 ? 0 : view.Parts.Max(part => Math.Max(part.X1, Math.Max(part.X2, part.LabelX + part.LabelWidth)));
        var maxConnectorX = view.Connectors.Count == 0 ? 0 : view.Connectors.Max(connector => connector.X + connector.Radius);
        var maxSimpleX = view.Simples.Count == 0 ? 0 : view.Simples.Max(simple => simple.X + simple.Width);
        var maxMatchX = view.Matches.Count == 0 ? 0 : view.Matches.Max(match => match.X + match.Width);
        var maxPartY = view.Parts.Count == 0 ? 0 : view.Parts.Max(part => Math.Max(part.Y1, Math.Max(part.Y2, part.LabelY + part.LabelHeight)));
        var maxConnectorY = view.Connectors.Count == 0 ? 0 : view.Connectors.Max(connector => connector.Y + connector.Radius);
        var maxSimpleY = view.Simples.Count == 0 ? 0 : view.Simples.Max(simple => simple.Y + simple.Height);
        var maxMatchY = view.Matches.Count == 0 ? 0 : view.Matches.Max(match => match.Y + match.Height);

        view.Width = Math.Max(1200, Math.Max(Math.Max(maxPartX, maxConnectorX), Math.Max(maxSimpleX, maxMatchX)) + 120);
        view.Height = Math.Max(720, Math.Max(Math.Max(maxPartY, maxConnectorY), Math.Max(maxSimpleY, maxMatchY)) + 120);

        return view;
    }

    private static void AddStructure(DiagramView view, WorkspaceStructure structure)
    {
        if (structure.Root is null)
        {
            return;
        }

        structure.RefreshState();
        var origin = (structure.X, structure.Y);
        var nodes = structure.Nodes.ToDictionary(node => node.Id);
        var childrenByParent = structure.Edges
            .GroupBy(edge => edge.ParentNodeId)
            .ToDictionary(group => group.Key, group => group.Select(edge => edge.ChildNodeId).ToArray());
        var parentByChild = structure.Edges.ToDictionary(edge => edge.ChildNodeId, edge => edge.ParentNodeId);
        var simplesByParent = structure.Simples
            .GroupBy(simple => simple.ParentNodeId)
            .ToDictionary(group => group.Key, group => group.ToArray());
        var partOutputPoints = new Dictionary<Guid, (double X, double Y)>();
        var simpleCenterPoints = new Dictionary<Guid, (double X, double Y)>();
        var row = 0;

        double Layout(Guid nodeId, int depth)
        {
            var childYs = new List<double>();

            if (childrenByParent.TryGetValue(nodeId, out var childIds))
            {
                foreach (var childId in childIds)
                {
                    childYs.Add(Layout(childId, depth + 1));
                }
            }

            if (simplesByParent.TryGetValue(nodeId, out var simples))
            {
                foreach (var simple in simples)
                {
                    var simpleY = origin.Y + row * LeafYGap;
                    simpleCenterPoints[simple.Id] = (origin.X + (depth + 1) * PartXGap, simpleY);
                    childYs.Add(simpleY);
                    row++;
                }
            }

            if (childYs.Count == 0)
            {
                childYs.Add(origin.Y + row * LeafYGap);
                row++;
            }

            var outputY = childYs.Average();
            partOutputPoints[nodeId] = (origin.X + (depth + 1) * PartXGap, outputY);
            return outputY;
        }

        var rootOutputY = Layout(structure.RootNodeId, 0);
        var rootInputPoint = (X: origin.X, Y: rootOutputY);
        view.Connectors.Add(new DiagramConnectorView(
            structure.Id,
            $"{structure.Id}:root-input",
            rootInputPoint.X,
            rootInputPoint.Y,
            ConnectorRadius));

        foreach (var (nodeId, outputPoint) in partOutputPoints)
        {
            var hasChildParts = childrenByParent.TryGetValue(nodeId, out var childPartIds) && childPartIds.Length > 0;
            var hasSimples = simplesByParent.TryGetValue(nodeId, out var simpleTerminals) && simpleTerminals.Length > 0;
            if (!hasChildParts && hasSimples)
            {
                continue;
            }

            view.Connectors.Add(new DiagramConnectorView(
                structure.Id,
                nodeId.ToString(),
                outputPoint.X,
                outputPoint.Y,
                ConnectorRadius));
        }

        foreach (var node in structure.Nodes)
        {
            if (!partOutputPoints.TryGetValue(node.Id, out var endPoint))
            {
                continue;
            }

            var startPoint = parentByChild.TryGetValue(node.Id, out var parentId) &&
                             partOutputPoints.TryGetValue(parentId, out var parentPoint)
                ? parentPoint
                : rootInputPoint;
            var labelX = (startPoint.X + endPoint.X) / 2 - PartLabelWidth / 2;
            var labelY = (startPoint.Y + endPoint.Y) / 2 - PartLabelHeight / 2;

            view.Parts.Add(new DiagramPartView(
                structure.Id,
                node.Id,
                node.Name,
                structure.GetNodeStatusLabel(node.Id),
                structure.GetNodeState(node.Id),
                node.Id == structure.RootNodeId,
                startPoint.X,
                startPoint.Y,
                endPoint.X,
                endPoint.Y,
                labelX,
                labelY,
                PartLabelWidth,
                PartLabelHeight));
        }

        foreach (var simple in structure.Simples)
        {
            if (!simpleCenterPoints.TryGetValue(simple.Id, out var simpleCenter))
            {
                continue;
            }

            var diagramSimple = new DiagramSimpleView(
                structure.Id,
                simple.Id,
                simple.ParentNodeId,
                simple.Value,
                simple.Comparison,
                simple.Matches.ToArray(),
                structure.GetNodeState(simple.ParentNodeId),
                simpleCenter.X,
                simpleCenter.Y - SimpleHeight / 2,
                SimpleWidth,
                SimpleHeight);

            view.Simples.Add(diagramSimple);

            if (simple.Matches.Count == 0)
            {
                continue;
            }

            var visibleMatchCount = Math.Min(VisibleMatchLimit, simple.Matches.Count);
            var overflowRowCount = simple.Matches.Count > VisibleMatchLimit ? 1 : 0;
            var matchHeight = MatchPanelBaseHeight + (visibleMatchCount + overflowRowCount) * MatchPanelRowHeight;
            var matchX = diagramSimple.X + diagramSimple.Width + MatchPanelXGap;
            var matchY = diagramSimple.Y + (diagramSimple.Height - matchHeight) / 2;
            var matchPanel = new DiagramMatchView(
                structure.Id,
                simple.Id,
                simple.Matches.ToArray(),
                matchX,
                matchY,
                MatchPanelWidth,
                matchHeight,
                diagramSimple.X + diagramSimple.Width,
                diagramSimple.Y + diagramSimple.Height / 2,
                matchX,
                matchY + matchHeight / 2);

            view.Matches.Add(matchPanel);
            view.Links.Add(new DiagramLinkView(
                structure.Id,
                simple.Id,
                simple.Id,
                matchPanel.LinkX1,
                matchPanel.LinkY1,
                matchPanel.LinkX2,
                matchPanel.LinkY2));
        }
    }

}
