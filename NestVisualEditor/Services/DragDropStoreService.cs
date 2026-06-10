using NestVisualEditor.Models;

namespace NestVisualEditor.Services;

public sealed class DragDropStoreService
{
    private readonly StructureWorkspaceService _workspaceService;
    private Guid? _draggedStructureId;
    private Guid? _draggedNodeId;

    public event Action<NestOperationResult>? Completed;

    public DragDropStoreService(StructureWorkspaceService workspaceService)
    {
        _workspaceService = workspaceService;
    }

    public void BeginDrag(Guid structureId, Guid nodeId)
    {
        _draggedStructureId = structureId;
        _draggedNodeId = nodeId;
    }

    public NestOperationResult DropOnPart(Guid targetStructureId, Guid targetNodeId)
    {
        if (_draggedStructureId is not { } sourceStructureId ||
            _draggedNodeId is not { } sourceNodeId)
        {
            return Complete(NestOperationResult.Fail("No structure is being dragged"));
        }

        _draggedStructureId = null;
        _draggedNodeId = null;
        var target = _workspaceService.AttachBranch(sourceStructureId, sourceNodeId, targetStructureId, targetNodeId);
        if (target is null)
        {
            return Complete(NestOperationResult.Fail("Attach skipped"));
        }

        return Complete(NestOperationResult.Ok($"Attached branch to {target.Name}", "Select a Part and Save when ready"));
    }

    private NestOperationResult Complete(NestOperationResult result)
    {
        Completed?.Invoke(result);
        return result;
    }
}
