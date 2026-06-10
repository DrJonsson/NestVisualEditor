using NestGraph.Client;
using NestVisualEditor.Models;

namespace NestVisualEditor.Services;

public sealed class NestGenService
{
    private readonly Nest _nest = new();

    public string LastGraphSnapshot { get; private set; } = string.Empty;

    public NestOperationResult Store(WorkspaceStructure structure, Guid? rootNodeId = null)
    {
        try
        {
            var branchRootNodeId = rootNodeId ?? structure.RootNodeId;
            var validation = ValidateForStore(structure, branchRootNodeId);
            if (validation is not null)
            {
                return validation;
            }

            var partConnections = new Dictionary<Guid, Part>();
            var part = BuildPartTree(structure, branchRootNodeId, allowEmptySimple: false, partConnections: partConnections);
            _nest.Store(part);
            CapturePartStatuses(structure, partConnections);
            CaptureGraph();
            return NestOperationResult.Ok($"Stored {GetBranchName(structure, branchRootNodeId)}", part.State.ToString());
        }
        catch (Exception exception)
        {
            return NestOperationResult.Fail($"Store failed for {structure.Name}", exception.Message);
        }
    }

    public NestOperationResult Query(WorkspaceStructure structure, Guid? rootNodeId = null)
    {
        try
        {
            var branchRootNodeId = rootNodeId ?? structure.RootNodeId;
            var validation = ValidateForQuery(structure, branchRootNodeId);
            if (validation is not null)
            {
                return validation;
            }

            var simpleConnections = new Dictionary<Guid, Simple<string>>();
            var partConnections = new Dictionary<Guid, Part>();
            var part = BuildPartTree(
                structure,
                branchRootNodeId,
                allowEmptySimple: true,
                simpleConnections: simpleConnections,
                partConnections: partConnections);
            _nest.Query(part);
            CapturePartStatuses(structure, partConnections);
            CaptureSimpleMatches(structure, simpleConnections);
            CaptureGraph();
            return NestOperationResult.Ok($"Queried {GetBranchName(structure, branchRootNodeId)}", part.State.ToString());
        }
        catch (Exception exception)
        {
            return NestOperationResult.Fail($"Query failed for {structure.Name}", exception.Message);
        }
    }

    public NestOperationResult Delete(WorkspaceStructure structure, Guid? rootNodeId = null)
    {
        try
        {
            var branchRootNodeId = rootNodeId ?? structure.RootNodeId;
            var part = BuildPartTree(structure, branchRootNodeId, allowEmptySimple: true);
            _nest.Delete(part);
            CaptureGraph();
            return NestOperationResult.Ok($"Deleted {GetBranchName(structure, branchRootNodeId)}");
        }
        catch (Exception exception)
        {
            return NestOperationResult.Fail($"Delete failed for {structure.Name}", exception.Message);
        }
    }

    public NestOperationResult SaveToFile(string path)
    {
        try
        {
            _nest.SaveToFile(path);
            return NestOperationResult.Ok("NestGen store saved", path);
        }
        catch (Exception exception)
        {
            return NestOperationResult.Fail("SaveToFile failed", exception.Message);
        }
    }

    public NestOperationResult LoadFromFile(string path)
    {
        try
        {
            _nest.LoadFromFile(path);
            CaptureGraph();
            return NestOperationResult.Ok("NestGen store loaded", path);
        }
        catch (Exception exception)
        {
            return NestOperationResult.Fail("LoadFromFile failed", exception.Message);
        }
    }

    private Part BuildPartTree(
        WorkspaceStructure structure,
        Guid rootNodeId,
        bool allowEmptySimple,
        Dictionary<Guid, Simple<string>>? simpleConnections = null,
        Dictionary<Guid, Part>? partConnections = null)
    {
        var nodes = structure.Nodes.ToDictionary(node => node.Id);
        var childrenByParent = structure.Edges
            .GroupBy(edge => edge.ParentNodeId)
            .ToDictionary(group => group.Key, group => group.Select(edge => edge.ChildNodeId).ToArray());
        var simplesByParent = structure.Simples
            .GroupBy(simple => simple.ParentNodeId)
            .ToDictionary(group => group.Key, group => group.ToArray());

        Part Build(Guid nodeId)
        {
            var part = new Part(nodes[nodeId].Name);
            partConnections?.Add(nodeId, part);

            if (childrenByParent.TryGetValue(nodeId, out var childIds))
            {
                foreach (var childId in childIds)
                {
                    part.Add(Build(childId));
                }
            }

            if (simplesByParent.TryGetValue(nodeId, out var simples))
            {
                foreach (var simple in simples)
                {
                    var connection = BuildSimple(simple, allowEmptySimple);
                    simpleConnections?.Add(simple.Id, connection);
                    part.Add(connection);
                }
            }

            return part;
        }

        return Build(rootNodeId);
    }

    private static Simple<string> BuildSimple(StructureSimple simple, bool allowEmptySimple)
    {
        if (simple.HasValue)
        {
            return new Simple<string>(simple.Value, MapComparison(simple.Comparison));
        }

        if (allowEmptySimple)
        {
            return new Simple<string>();
        }

        throw new InvalidOperationException("A Simple must have a value before Store.");
    }

    private static ComparisonType MapComparison(SimpleComparison comparison) =>
        comparison switch
        {
            SimpleComparison.NotEquals => ComparisonType.NotEquals,
            SimpleComparison.GreaterThan => ComparisonType.GreaterThan,
            SimpleComparison.GreaterThanOrEquals => ComparisonType.GreaterThanOrEquals,
            SimpleComparison.LessThan => ComparisonType.LessThan,
            SimpleComparison.LessThanOrEquals => ComparisonType.LessThanOrEquals,
            _ => ComparisonType.Equals
        };

    private static void CaptureSimpleMatches(
        WorkspaceStructure structure,
        IReadOnlyDictionary<Guid, Simple<string>> simpleConnections)
    {
        foreach (var simple in structure.Simples.Where(simple => simpleConnections.ContainsKey(simple.Id)))
        {
            simple.Matches.Clear();

            try
            {
                simple.Matches.AddRange(simpleConnections[simple.Id].GetMatches().Select(match => match?.ToString() ?? string.Empty));
            }
            catch
            {
                // NestGen may not expose matches for all query states; the query result state is still shown.
            }
        }
    }

    private static void CapturePartStatuses(
        WorkspaceStructure structure,
        IReadOnlyDictionary<Guid, Part> partConnections)
    {
        foreach (var (nodeId, part) in partConnections)
        {
            structure.SetNodeStatusLabel(nodeId, part.State.ToString());
        }
    }

    private static NestOperationResult? ValidateForQuery(WorkspaceStructure structure, Guid rootNodeId)
    {
        var branchNodeIds = GetBranchNodeIds(structure, rootNodeId);
        var branchSimples = structure.Simples
            .Where(simple => branchNodeIds.Contains(simple.ParentNodeId))
            .ToArray();

        if (branchSimples.Length == 0)
        {
            return NestOperationResult.Fail("Add a Simple terminal before Query");
        }

        var missingSimpleLeaf = GetLeafParts(structure, branchNodeIds)
            .FirstOrDefault(node => branchSimples.All(simple => simple.ParentNodeId != node.Id));

        return missingSimpleLeaf is null
            ? null
            : NestOperationResult.Fail($"Leaf Part needs a Simple before Query: {missingSimpleLeaf.Name}");
    }

    private static NestOperationResult? ValidateForStore(WorkspaceStructure structure, Guid rootNodeId)
    {
        var queryValidation = ValidateForQuery(structure, rootNodeId);
        if (queryValidation is not null)
        {
            return queryValidation with { Message = queryValidation.Message.Replace("Query", "Save") };
        }

        var branchNodeIds = GetBranchNodeIds(structure, rootNodeId);
        var branchSimples = structure.Simples
            .Where(simple => branchNodeIds.Contains(simple.ParentNodeId))
            .ToArray();
        var emptySimple = branchSimples.FirstOrDefault(simple => !simple.HasValue);
        if (emptySimple is not null)
        {
            var parent = structure.Nodes.FirstOrDefault(node => node.Id == emptySimple.ParentNodeId);
            return NestOperationResult.Fail($"Save requires a Simple value at {parent?.Name ?? "selected Part"}");
        }

        var multilineSimple = branchSimples.FirstOrDefault(simple => HasMultipleLines(simple.Value));
        if (multilineSimple is not null)
        {
            var parent = structure.Nodes.FirstOrDefault(node => node.Id == multilineSimple.ParentNodeId);
            return NestOperationResult.Fail($"Save requires one value per Simple at {parent?.Name ?? "selected Part"}");
        }

        return null;
    }

    private static bool HasMultipleLines(string value) =>
        value.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length > 1;

    private static IEnumerable<StructureNode> GetLeafParts(WorkspaceStructure structure, IReadOnlyCollection<Guid> branchNodeIds)
    {
        var parentIds = structure.Edges
            .Where(edge => branchNodeIds.Contains(edge.ParentNodeId) && branchNodeIds.Contains(edge.ChildNodeId))
            .Select(edge => edge.ParentNodeId)
            .ToHashSet();
        return structure.Nodes.Where(node => branchNodeIds.Contains(node.Id) && !parentIds.Contains(node.Id));
    }

    private static IReadOnlyList<Guid> GetBranchNodeIds(WorkspaceStructure structure, Guid rootNodeId)
    {
        if (structure.Nodes.All(node => node.Id != rootNodeId))
        {
            return [];
        }

        var childrenByParent = structure.Edges
            .GroupBy(edge => edge.ParentNodeId)
            .ToDictionary(group => group.Key, group => group.Select(edge => edge.ChildNodeId).ToArray());
        var nodeIds = new List<Guid>();
        var stack = new Stack<Guid>();
        stack.Push(rootNodeId);

        while (stack.Count > 0)
        {
            var nodeId = stack.Pop();
            if (nodeIds.Contains(nodeId))
            {
                continue;
            }

            nodeIds.Add(nodeId);

            if (!childrenByParent.TryGetValue(nodeId, out var children))
            {
                continue;
            }

            foreach (var child in children)
            {
                stack.Push(child);
            }
        }

        return nodeIds;
    }

    private static string GetBranchName(WorkspaceStructure structure, Guid rootNodeId) =>
        structure.Nodes.FirstOrDefault(node => node.Id == rootNodeId)?.Name ?? structure.Name;

    private void CaptureGraph()
    {
        try
        {
            LastGraphSnapshot = _nest.GetGraph(false);
        }
        catch
        {
            LastGraphSnapshot = string.Empty;
        }
    }
}
