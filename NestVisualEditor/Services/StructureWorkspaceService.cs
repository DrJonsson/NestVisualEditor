using NestVisualEditor.Models;

namespace NestVisualEditor.Services;

public sealed class StructureWorkspaceService
{
    private readonly List<WorkspaceStructure> _structures = [];
    private int _nextStructureNumber = 1;

    public event Action? Changed;
    public event Action? SelectionChanged;

    public IReadOnlyList<WorkspaceStructure> Structures => _structures;

    public Guid? SelectedStructureId { get; private set; }

    public Guid? SelectedNodeId { get; private set; }

    public Guid? SelectedSimpleId { get; private set; }

    public WorkspaceStructure? SelectedStructure =>
        SelectedStructureId is { } id
            ? _structures.FirstOrDefault(structure => structure.Id == id)
            : null;

    public Guid? SelectedBranchRootNodeId
    {
        get
        {
            if (SelectedNodeId is { } nodeId)
            {
                return nodeId;
            }

            if (SelectedStructure is not { } structure || SelectedSimpleId is not { } simpleId)
            {
                return SelectedStructure?.RootNodeId;
            }

            return structure.Simples.FirstOrDefault(simple => simple.Id == simpleId)?.ParentNodeId;
        }
    }

    public StructureNode? SelectedBranchRoot =>
        SelectedStructure is { } structure && SelectedBranchRootNodeId is { } nodeId
            ? structure.Nodes.FirstOrDefault(node => node.Id == nodeId)
            : null;

    public StructureState? SelectedBranchState =>
        SelectedStructure is { } structure && SelectedBranchRootNodeId is { } nodeId
            ? structure.GetNodeState(nodeId)
            : null;

    public StructureNode? SelectedNode
    {
        get
        {
            if (SelectedSimpleId is not null)
            {
                return null;
            }

            if (SelectedStructure is not { } structure)
            {
                return null;
            }

            return SelectedNodeId is { } nodeId
                ? structure.Nodes.FirstOrDefault(node => node.Id == nodeId)
                : structure.Root;
        }
    }

    public StructureSimple? SelectedSimple =>
        SelectedStructure is { } structure && SelectedSimpleId is { } simpleId
            ? structure.Simples.FirstOrDefault(simple => simple.Id == simpleId)
            : null;

    public WorkspaceStructure CreateStructure(string? partName = null)
    {
        var name = string.IsNullOrWhiteSpace(partName)
            ? $"Part {_nextStructureNumber}"
            : partName.Trim();
        _nextStructureNumber++;

        var root = new StructureNode(Guid.NewGuid(), name);
        var structure = new WorkspaceStructure(Guid.NewGuid(), name, root.Id);
        var origin = GetDefaultStructureOrigin(_structures.Count);
        structure.X = origin.X;
        structure.Y = origin.Y;
        structure.Nodes.Add(root);
        structure.EnsureNodeState(root.Id);

        _structures.Add(structure);
        SelectNode(structure.Id, root.Id, notify: false);
        NotifyChanged();
        NotifySelectionChanged();

        return structure;
    }

    public void SelectStructure(Guid structureId)
    {
        var structure = _structures.FirstOrDefault(item => item.Id == structureId);
        if (structure is null)
        {
            return;
        }

        SelectNode(structure.Id, structure.RootNodeId);
    }

    public void SelectNode(Guid structureId, Guid nodeId, bool notify = true)
    {
        SelectedStructureId = structureId;
        SelectedNodeId = nodeId;
        SelectedSimpleId = null;

        if (notify)
        {
            NotifySelectionChanged();
        }
    }

    public void SelectSimple(Guid structureId, Guid simpleId, bool notify = true)
    {
        var structure = _structures.FirstOrDefault(item => item.Id == structureId);
        if (structure is null || structure.Simples.All(simple => simple.Id != simpleId))
        {
            return;
        }

        SelectedStructureId = structureId;
        SelectedNodeId = null;
        SelectedSimpleId = simpleId;

        if (notify)
        {
            NotifySelectionChanged();
        }
    }

    public WorkspaceStructure? AttachBranch(
        Guid sourceStructureId,
        Guid sourceNodeId,
        Guid targetStructureId,
        Guid targetNodeId)
    {
        var source = _structures.FirstOrDefault(structure => structure.Id == sourceStructureId);
        var target = _structures.FirstOrDefault(structure => structure.Id == targetStructureId);

        if (source is null ||
            target is null ||
            source.Nodes.All(node => node.Id != sourceNodeId) ||
            target.Nodes.All(node => node.Id != targetNodeId))
        {
            return null;
        }

        if (sourceStructureId == targetStructureId)
        {
            return MoveBranchWithinStructure(source, sourceNodeId, targetNodeId);
        }

        return MoveBranchIntoStructure(source, sourceNodeId, target, targetNodeId);
    }

    public WorkspaceStructure? ComposeStructure(Guid sourceStructureId, Guid targetStructureId, Guid? targetNodeId = null)
    {
        var source = _structures.FirstOrDefault(structure => structure.Id == sourceStructureId);
        var target = _structures.FirstOrDefault(structure => structure.Id == targetStructureId);

        if (source is null || target is null)
        {
            return null;
        }

        return AttachBranch(source.Id, source.RootNodeId, target.Id, targetNodeId ?? target.RootNodeId);
    }

    public bool MoveStructureBy(Guid structureId, double deltaX, double deltaY)
    {
        var structure = _structures.FirstOrDefault(item => item.Id == structureId);
        if (structure is null)
        {
            return false;
        }

        structure.X = Math.Max(24, structure.X + deltaX);
        structure.Y = Math.Max(24, structure.Y + deltaY);
        NotifyChanged();
        return true;
    }

    public WorkspaceStructure? DetachSelectedBranch()
    {
        if (SelectedStructure is not { } structure || SelectedBranchRootNodeId is not { } rootNodeId)
        {
            return null;
        }

        return DetachBranch(structure.Id, rootNodeId);
    }

    public WorkspaceStructure? DetachBranch(Guid structureId, Guid rootNodeId)
    {
        var structure = _structures.FirstOrDefault(item => item.Id == structureId);
        if (structure is null || rootNodeId == structure.RootNodeId)
        {
            return null;
        }

        var parentEdge = structure.Edges.FirstOrDefault(edge => edge.ChildNodeId == rootNodeId);
        if (parentEdge == default)
        {
            return null;
        }

        var branchNodeIds = GetBranchNodeIds(structure, rootNodeId);
        if (branchNodeIds.Count == 0)
        {
            return null;
        }

        var branchNodeIdSet = branchNodeIds.ToHashSet();
        var branchNodes = structure.Nodes.Where(node => branchNodeIdSet.Contains(node.Id)).ToArray();
        var branchEdges = structure.Edges
            .Where(edge => branchNodeIdSet.Contains(edge.ParentNodeId) && branchNodeIdSet.Contains(edge.ChildNodeId))
            .ToArray();
        var branchSimples = structure.Simples
            .Where(simple => branchNodeIdSet.Contains(simple.ParentNodeId))
            .ToArray();
        var branchRoot = branchNodes.First(node => node.Id == rootNodeId);

        structure.Edges.RemoveAll(edge =>
            edge.ChildNodeId == rootNodeId ||
            branchNodeIdSet.Contains(edge.ParentNodeId) ||
            branchNodeIdSet.Contains(edge.ChildNodeId));
        structure.Simples.RemoveAll(simple => branchNodeIdSet.Contains(simple.ParentNodeId));
        structure.Nodes.RemoveAll(node => branchNodeIdSet.Contains(node.Id));
        structure.RemoveNodeStates(branchNodeIds);
        structure.SetNodeState(parentEdge.ParentNodeId, StructureState.Unsaved);
        ClearMatches(structure, [parentEdge.ParentNodeId]);
        structure.RefreshState();

        var detached = new WorkspaceStructure(Guid.NewGuid(), branchRoot.Name, rootNodeId);
        detached.X = structure.X + 80;
        detached.Y = structure.Y + 80;
        detached.Nodes.AddRange(branchNodes);
        detached.Edges.AddRange(branchEdges);
        detached.Simples.AddRange(branchSimples);
        foreach (var node in branchNodes)
        {
            detached.EnsureNodeState(node.Id);
            detached.SetNodeState(node.Id, StructureState.Unsaved);
        }

        ClearMatches(detached, branchNodeIds);
        _structures.Add(detached);
        SelectNode(detached.Id, rootNodeId, notify: false);
        NotifyChanged();
        NotifySelectionChanged();

        return detached;
    }

    public WorkspaceStructure? RemoveSelectedConnectedStructure()
    {
        if (SelectedStructure is not { } structure)
        {
            return null;
        }

        RemoveStructure(structure.Id);
        return structure;
    }

    private WorkspaceStructure? MoveBranchWithinStructure(
        WorkspaceStructure structure,
        Guid sourceNodeId,
        Guid targetNodeId)
    {
        if (sourceNodeId == targetNodeId || sourceNodeId == structure.RootNodeId)
        {
            return null;
        }

        var sourceBranchNodeIds = GetBranchNodeIds(structure, sourceNodeId);
        if (sourceBranchNodeIds.Contains(targetNodeId))
        {
            return null;
        }

        structure.Edges.RemoveAll(edge => edge.ChildNodeId == sourceNodeId);
        structure.Edges.Add(new StructureEdge(targetNodeId, sourceNodeId));
        structure.SetBranchState(sourceBranchNodeIds, StructureState.Unsaved);
        structure.SetNodeState(targetNodeId, StructureState.Unsaved);
        ClearMatches(structure, sourceBranchNodeIds.Append(targetNodeId));

        SelectNode(structure.Id, sourceNodeId, notify: false);
        NotifyChanged();
        NotifySelectionChanged();

        return structure;
    }

    private WorkspaceStructure MoveBranchIntoStructure(
        WorkspaceStructure source,
        Guid sourceNodeId,
        WorkspaceStructure target,
        Guid targetNodeId)
    {
        var sourceBranchNodeIds = GetBranchNodeIds(source, sourceNodeId);
        var sourceBranchNodeIdSet = sourceBranchNodeIds.ToHashSet();
        var movedNodes = source.Nodes.Where(node => sourceBranchNodeIdSet.Contains(node.Id)).ToArray();
        var movedEdges = source.Edges
            .Where(edge => sourceBranchNodeIdSet.Contains(edge.ParentNodeId) && sourceBranchNodeIdSet.Contains(edge.ChildNodeId))
            .ToArray();
        var movedSimples = source.Simples
            .Where(simple => sourceBranchNodeIdSet.Contains(simple.ParentNodeId))
            .ToArray();
        var sourceParentEdge = source.Edges.FirstOrDefault(edge => edge.ChildNodeId == sourceNodeId);
        var sourceParentNodeId = sourceParentEdge == default ? (Guid?)null : sourceParentEdge.ParentNodeId;

        source.Edges.RemoveAll(edge =>
            sourceBranchNodeIdSet.Contains(edge.ParentNodeId) || sourceBranchNodeIdSet.Contains(edge.ChildNodeId));
        source.Simples.RemoveAll(simple => sourceBranchNodeIdSet.Contains(simple.ParentNodeId));
        source.Nodes.RemoveAll(node => sourceBranchNodeIdSet.Contains(node.Id));
        source.RemoveNodeStates(sourceBranchNodeIds);

        if (sourceParentNodeId is { } parentNodeId && source.Nodes.Any(node => node.Id == parentNodeId))
        {
            source.SetNodeState(parentNodeId, StructureState.Unsaved);
            ClearMatches(source, [parentNodeId]);
        }

        target.Nodes.AddRange(movedNodes);
        target.Edges.Add(new StructureEdge(targetNodeId, sourceNodeId));
        target.Edges.AddRange(movedEdges);
        target.Simples.AddRange(movedSimples);

        foreach (var movedNode in movedNodes)
        {
            target.EnsureNodeState(movedNode.Id);
        }

        target.SetBranchState(sourceBranchNodeIds, StructureState.Unsaved);
        target.SetNodeState(targetNodeId, StructureState.Unsaved);
        ClearMatches(target, sourceBranchNodeIds.Append(targetNodeId));

        if (source.Nodes.Count == 0)
        {
            _structures.Remove(source);
        }
        else
        {
            source.RefreshState();
        }

        SelectNode(target.Id, sourceNodeId, notify: false);
        NotifyChanged();
        NotifySelectionChanged();

        return target;
    }

    public void RenameSelectedNode(string name)
    {
        if (SelectedStructure is not { } structure || SelectedNode is not { } node)
        {
            return;
        }

        var nextName = string.IsNullOrWhiteSpace(name) ? node.Name : name.Trim();
        node.Name = nextName;

        if (node.Id == structure.RootNodeId)
        {
            structure.Name = nextName;
        }

        structure.SetNodeState(node.Id, StructureState.Unsaved);
        NotifyChanged();
    }

    public StructureSimple? AddSimpleToSelectedPart()
    {
        if (SelectedStructure is not { } structure || SelectedNode is not { } node)
        {
            return null;
        }

        var simple = new StructureSimple(Guid.NewGuid(), node.Id);
        structure.Simples.Add(simple);
        structure.SetNodeState(node.Id, StructureState.Unsaved);
        SelectSimple(structure.Id, simple.Id, notify: false);
        NotifyChanged();
        NotifySelectionChanged();

        return simple;
    }

    public void UpdateSelectedSimpleValue(string value)
    {
        if (SelectedStructure is not { } structure || SelectedSimple is not { } simple)
        {
            return;
        }

        simple.Value = value.Trim();
        simple.Matches.Clear();
        structure.SetNodeState(simple.ParentNodeId, StructureState.Unsaved);
        NotifyChanged();
        NotifySelectionChanged();
    }

    public void UpdateSelectedSimpleComparison(SimpleComparison comparison)
    {
        if (SelectedStructure is not { } structure || SelectedSimple is not { } simple)
        {
            return;
        }

        simple.Comparison = comparison;
        simple.Matches.Clear();
        structure.SetNodeState(simple.ParentNodeId, StructureState.Unsaved);
        NotifyChanged();
        NotifySelectionChanged();
    }

    public void MarkSaved(Guid structureId, Guid? rootNodeId = null) =>
        SetBranchState(structureId, StructureState.Saved, rootNodeId, updateStatusLabel: false);

    public void MarkQueried(Guid structureId, Guid? rootNodeId = null) =>
        SetBranchState(structureId, StructureState.Queried, rootNodeId, updateStatusLabel: false);

    public void MarkUnsaved(Guid structureId, bool notify = true, Guid? rootNodeId = null)
    {
        SetBranchState(structureId, StructureState.Unsaved, rootNodeId, notify);
    }

    public void RemoveStructure(Guid structureId)
    {
        _structures.RemoveAll(structure => structure.Id == structureId);

        if (SelectedStructureId == structureId)
        {
            var next = _structures.FirstOrDefault();
            SelectedStructureId = next?.Id;
            SelectedNodeId = next?.RootNodeId;
            SelectedSimpleId = null;
            NotifySelectionChanged();
        }

        NotifyChanged();
    }

    public void RemoveBranch(Guid structureId, Guid rootNodeId)
    {
        var structure = _structures.FirstOrDefault(item => item.Id == structureId);
        if (structure is null)
        {
            return;
        }

        if (rootNodeId == structure.RootNodeId)
        {
            RemoveStructure(structureId);
            return;
        }

        var branchNodeIds = GetBranchNodeIds(structure, rootNodeId);
        if (branchNodeIds.Count == 0)
        {
            return;
        }

        var selectedSimpleParentNodeId = SelectedStructureId == structureId && SelectedSimpleId is { } selectedSimpleId
            ? structure.Simples.FirstOrDefault(simple => simple.Id == selectedSimpleId)?.ParentNodeId
            : null;
        var selectionRemoved = SelectedStructureId == structureId &&
            (SelectedNodeId is { } selectedNodeId && branchNodeIds.Contains(selectedNodeId) ||
             selectedSimpleParentNodeId is { } simpleParentNodeId && branchNodeIds.Contains(simpleParentNodeId));

        structure.Edges.RemoveAll(edge =>
            branchNodeIds.Contains(edge.ParentNodeId) || branchNodeIds.Contains(edge.ChildNodeId));
        structure.Simples.RemoveAll(simple => branchNodeIds.Contains(simple.ParentNodeId));
        structure.Nodes.RemoveAll(node => branchNodeIds.Contains(node.Id));
        structure.RemoveNodeStates(branchNodeIds);

        if (selectionRemoved)
        {
            SelectedNodeId = structure.RootNodeId;
            SelectedSimpleId = null;
            NotifySelectionChanged();
        }

        NotifyChanged();
    }

    public void Clear()
    {
        _structures.Clear();
        SelectedStructureId = null;
        SelectedNodeId = null;
        SelectedSimpleId = null;
        NotifyChanged();
        NotifySelectionChanged();
    }

    public IReadOnlyList<Guid> GetSelectedBranchNodeIds() =>
        SelectedStructure is { } structure && SelectedBranchRootNodeId is { } rootNodeId
            ? GetBranchNodeIds(structure, rootNodeId)
            : [];

    public IReadOnlyList<Guid> GetBranchNodeIds(WorkspaceStructure structure, Guid rootNodeId)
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

    public IReadOnlyList<StructureSimple> GetBranchSimples(WorkspaceStructure structure, Guid rootNodeId)
    {
        var branchNodeIds = GetBranchNodeIds(structure, rootNodeId);
        return structure.Simples.Where(simple => branchNodeIds.Contains(simple.ParentNodeId)).ToArray();
    }

    private static void ClearMatches(WorkspaceStructure structure, IEnumerable<Guid> nodeIds)
    {
        var nodeIdSet = nodeIds.ToHashSet();
        foreach (var simple in structure.Simples.Where(simple => nodeIdSet.Contains(simple.ParentNodeId)))
        {
            simple.Matches.Clear();
        }
    }

    private void SetBranchState(
        Guid structureId,
        StructureState state,
        Guid? rootNodeId = null,
        bool notify = true,
        bool updateStatusLabel = true)
    {
        var structure = _structures.FirstOrDefault(item => item.Id == structureId);
        if (structure is null)
        {
            return;
        }

        var branchNodeIds = rootNodeId.HasValue
            ? GetBranchNodeIds(structure, rootNodeId.Value)
            : structure.Nodes.Select(node => node.Id).ToArray();
        structure.SetBranchState(branchNodeIds, state, updateStatusLabel);

        if (notify)
        {
            NotifyChanged();
        }
    }

    private void NotifyChanged() => Changed?.Invoke();

    private void NotifySelectionChanged() => SelectionChanged?.Invoke();

    private static (double X, double Y) GetDefaultStructureOrigin(int index)
    {
        var column = index % 2;
        var row = index / 2;
        return (90 + column * 640, 110 + row * 360);
    }
}
