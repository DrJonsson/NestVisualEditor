# NestVisualEditor

## Goal

Build a Blazor WebAssembly visual editor on top of the local NestGen/Nest assembly.

The app is a graphical composition tool for small NestGen parent-child structures. It must not become a traditional CRUD form editor.

## Domain Rules

- A `Part` has only a name.
- A graph node must not carry extra domain information beyond the represented `Part`.
- `Simple` is a terminal connection under a `Part`.
- Every branch must end in a `Simple`.
- `Query` may use an empty `Simple`; after query, `Simple.GetMatches()` results should be visualized.
- `Save`/Store requires every terminal `Simple` to have a value.
- Parent-child structure and `Simple` terminals are editor-side visual/workspace data, then translated to real NestGen objects by `NestGenService`.
- NestGen remains the source for actual storage and logic. Do not replace it with a separate graph database model.

## Current Runtime Shape

- Project path: `C:\Users\dr_jo\source\repos\NestVisualEditor`
- Blazor project: `C:\Users\dr_jo\source\repos\NestVisualEditor\NestVisualEditor`
- Solution: `NestVisualEditor.slnx`
- Local Nest reference points to:
  - `..\..\AppUsingNest\AppUsingNest\bin\Debug\net8.0\Nest.dll`
  - `..\..\AppUsingNest\AppUsingNest\bin\Debug\net8.0\Diagnostics.dll`

## Important Services

- `NestGenService`
  - Wraps NestGen.
  - Builds `Part` trees and `Simple<string>` terminals.
  - Runs `Store`, `Query`, `Delete`, `SaveToFile`, `LoadFromFile`.
  - Validates Store vs Query rules.

- `StructureWorkspaceService`
  - Owns structures currently in the editor.
  - Tracks state: `Unsaved`, `Saved`, `Queried`.
  - Tracks selected `Part` or selected `Simple`.

- `DiagramAdapterService`
  - Maps editor structures to neutral diagram view models.
  - Rendering is currently plain Blazor/HTML/SVG, not Blazor.Diagrams.

- `DragDropStoreService`
  - Handles visual Add/Store composition when one structure is dropped onto another.

## UI Rules

- Dark theme.
- First screen is the editor workspace.
- Left panel lists available structures.
- Center panel shows structures as grouped Part/Simple diagrams.
- Right panel is `Properties`.
- Clicking a `Part` updates the `Properties` panel with its `Name`.
- Clicking a `Simple` updates the `Properties` panel with its `Value`, `Comparison`, and query matches.
- `Properties` must keep that title; do not rename it to `Part` or `Simple`.

## Start Commands

From PowerShell:

```powershell
cd C:\Users\dr_jo\source\repos\NestVisualEditor\NestVisualEditor
dotnet run --urls http://localhost:5177
```

Open:

```text
http://localhost:5177
```

If the browser shows old behavior, hard-refresh with `Ctrl+F5`.

## Verification

Run:

```powershell
dotnet build NestVisualEditor.csproj
```

Current expected result: build succeeds with `0` warnings and `0` errors.

## Notes For Future Work

- Consider initializing git in `C:\Users\dr_jo\source\repos\NestVisualEditor`.
- Query-match visualization exists but should be improved.
- Drag/drop composition should remain graphical and primary.
- Avoid reintroducing Blazor.Diagrams unless there is a clear reason and the runtime issue is understood.
