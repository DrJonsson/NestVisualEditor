window.nestVisualEditorDragDrop = (() => {
    let dotNetRef = null;
    let dragOverTarget = null;
    let dragPayload = null;

    const findSource = event => event.target.closest("[data-structure-drag='true']");
    const findTarget = event => event.target.closest("[data-structure-drop='true']");
    const findWorkspace = event => event.target.closest("[data-workspace-drop='true']");

    const getTransferredSource = event => {
        let source = dragPayload;
        const transferredText = event.dataTransfer?.getData("text/plain");
        if (transferredText) {
            try {
                const parsed = JSON.parse(transferredText);
                if (parsed?.structureId && parsed?.nodeId) {
                    source = parsed;
                }
            } catch {
                source = { structureId: transferredText, nodeId: dragPayload?.nodeId || "" };
            }
        }

        return source;
    };

    const clearDragOver = () => {
        if (dragOverTarget) {
            dragOverTarget.classList.remove("is-drag-over");
            dragOverTarget = null;
        }
    };

    const onDragStart = event => {
        const source = findSource(event);
        if (!source || !source.dataset.structureId || !event.dataTransfer) {
            return;
        }

        dragPayload = {
            structureId: source.dataset.structureId,
            nodeId: source.dataset.nodeId || "",
            startClientX: event.clientX,
            startClientY: event.clientY
        };

        event.dataTransfer.effectAllowed = "copyMove";
        event.dataTransfer.setData("text/plain", JSON.stringify(dragPayload));
        dotNetRef?.invokeMethodAsync("BeginStructureDrag", dragPayload.structureId, dragPayload.nodeId || null);
    };

    const onDragOver = event => {
        const target = findTarget(event);
        const workspace = findWorkspace(event);
        if (!target && !workspace) {
            clearDragOver();
            return;
        }

        event.preventDefault();
        event.dataTransfer.dropEffect = target ? "copy" : "move";

        if (target && dragOverTarget !== target) {
            clearDragOver();
            dragOverTarget = target;
            dragOverTarget.classList.add("is-drag-over");
        } else if (!target) {
            clearDragOver();
        }
    };

    const onDrop = event => {
        const target = findTarget(event);
        const workspace = findWorkspace(event);
        if ((!target && !workspace) || !event.dataTransfer) {
            clearDragOver();
            return;
        }

        event.preventDefault();
        const source = getTransferredSource(event);
        clearDragOver();

        if (!source?.structureId || !source.nodeId) {
            return;
        }

        if (target) {
            const targetStructureId = target.dataset.structureId;
            const targetNodeId = target.dataset.nodeId || null;
            if (!targetStructureId || !targetNodeId) {
                return;
            }

            if (targetStructureId === source.structureId && targetNodeId === source.nodeId) {
                const deltaX = event.clientX - (dragPayload?.startClientX ?? event.clientX);
                const deltaY = event.clientY - (dragPayload?.startClientY ?? event.clientY);
                dotNetRef?.invokeMethodAsync("MoveStructure", source.structureId, deltaX, deltaY);
                dragPayload = null;
                return;
            }

            dotNetRef?.invokeMethodAsync("DropStructure", source.structureId, source.nodeId, targetStructureId, targetNodeId);
            dragPayload = null;
            return;
        }

        const deltaX = event.clientX - (dragPayload?.startClientX ?? event.clientX);
        const deltaY = event.clientY - (dragPayload?.startClientY ?? event.clientY);
        dotNetRef?.invokeMethodAsync("MoveStructure", source.structureId, deltaX, deltaY);
        dragPayload = null;
    };

    const onDragEnd = () => {
        dragPayload = null;
        clearDragOver();
    };

    const removeListeners = () => {
        document.removeEventListener("dragstart", onDragStart);
        document.removeEventListener("dragover", onDragOver);
        document.removeEventListener("drop", onDrop);
        document.removeEventListener("dragend", onDragEnd);
    };

    return {
        initialize(reference) {
            removeListeners();
            dotNetRef = reference;
            document.addEventListener("dragstart", onDragStart);
            document.addEventListener("dragover", onDragOver);
            document.addEventListener("drop", onDrop);
            document.addEventListener("dragend", onDragEnd);
        },
        dispose() {
            removeListeners();
            clearDragOver();
            dotNetRef = null;
        }
    };
})();
