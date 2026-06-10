namespace NestVisualEditor.Models;

public sealed class WorkspaceStructure
{
    public WorkspaceStructure(Guid id, string name, Guid rootNodeId)
    {
        Id = id;
        Name = name;
        RootNodeId = rootNodeId;
    }

    public Guid Id { get; }

    public string Name { get; set; }

    public Guid RootNodeId { get; }

    public StructureState State { get; set; } = StructureState.Unsaved;

    public double X { get; set; }

    public double Y { get; set; }

    public Dictionary<Guid, StructureState> NodeStates { get; } = [];

    public Dictionary<Guid, string> NodeStatusLabels { get; } = [];

    public List<StructureNode> Nodes { get; } = [];

    public List<StructureEdge> Edges { get; } = [];

    public List<StructureSimple> Simples { get; } = [];

    public StructureNode? Root => Nodes.FirstOrDefault(node => node.Id == RootNodeId);

    public StructureState GetNodeState(Guid nodeId) =>
        NodeStates.TryGetValue(nodeId, out var state) ? state : StructureState.Unsaved;

    public string GetNodeStatusLabel(Guid nodeId) =>
        NodeStatusLabels.TryGetValue(nodeId, out var status) ? status : GetNodeState(nodeId).ToString();

    public void EnsureNodeState(Guid nodeId)
    {
        NodeStates.TryAdd(nodeId, StructureState.Unsaved);
        NodeStatusLabels.TryAdd(nodeId, StructureState.Unsaved.ToString());
        RefreshState();
    }

    public void SetNodeState(Guid nodeId, StructureState state, bool updateStatusLabel = true)
    {
        NodeStates[nodeId] = state;
        if (updateStatusLabel)
        {
            NodeStatusLabels[nodeId] = state.ToString();
        }

        RefreshState();
    }

    public void SetNodeStatusLabel(Guid nodeId, string status)
    {
        NodeStatusLabels[nodeId] = string.IsNullOrWhiteSpace(status) ? GetNodeState(nodeId).ToString() : status.Trim();
    }

    public void SetBranchState(IEnumerable<Guid> nodeIds, StructureState state, bool updateStatusLabel = true)
    {
        foreach (var nodeId in nodeIds)
        {
            SetNodeState(nodeId, state, updateStatusLabel);
        }

        RefreshState();
    }

    public void RemoveNodeStates(IEnumerable<Guid> nodeIds)
    {
        foreach (var nodeId in nodeIds)
        {
            NodeStates.Remove(nodeId);
            NodeStatusLabels.Remove(nodeId);
        }

        RefreshState();
    }

    public void RefreshState()
    {
        if (Nodes.Count == 0)
        {
            State = StructureState.Unsaved;
            return;
        }

        foreach (var node in Nodes)
        {
            NodeStates.TryAdd(node.Id, StructureState.Unsaved);
            NodeStatusLabels.TryAdd(node.Id, GetNodeState(node.Id).ToString());
        }

        var states = Nodes.Select(node => GetNodeState(node.Id)).Distinct().ToArray();
        State = states.Length == 1 ? states[0] : StructureState.Mixed;
    }
}
