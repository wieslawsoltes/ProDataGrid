# Public Slot, Group, Selection Batching, and Header Drag APIs

ProDataGrid exposes a public API for slot-level navigation and scrolling, immutable group slot inspection, row group spacer styling, current-cell/selection batching, and column header drag lifecycle tracking without requiring reflection against internals.

## Read-Only Slot & Group Snapshot API

- **Properties on `DataGrid`**: `SlotCount`, `VisibleSlotCount`, `CurrentSlot`, `VerticalOffset`, `HorizontalOffset`, `FirstDisplayedSlot`, `LastDisplayedSlot`, `RowGroupSpacerWidth`.
- **Properties on `DataGridRow` / `DataGridRowGroupHeader`**: `DataGridRow.Slot`, `DataGridRowGroupHeader.Group`, `Slot`, `Level`, `IsExpanded`, and `GroupInfo`.
- **Slot navigation & mapping**: `GetFirstVisibleSlot()`, `GetLastVisibleSlot()`, `TryGetNextVisibleSlot(int, out int)`, `TryGetPreviousVisibleSlot(int, out int)`, `GetSlotFromRowIndex(int)`, `GetRowIndexFromSlot(int)`, `IsSlotCollapsed(int)`, `IsSlotDisplayed(int)`, `IsRowGroupSlot(int)`, `IsRowGroupHeaderSlot(int)`, `IsRowGroupFooterSlot(int)`, `GetItemForSlot(int)`, `TryGetRealizedElementForSlot(int, out Control)`.
- **Immutable group snapshots (`DataGridRowGroupSlotInfo`)**: `TryGetGroupInfoForSlot(int, out DataGridRowGroupSlotInfo)`, `TryGetEnclosingGroupInfo(int, out DataGridRowGroupSlotInfo)` (for sticky group headers), and `GetRowGroupSlotInfos()`.

## Slot-Level Scrolling

- `ScrollToSlot(int slot, double offsetWithinSlot = 0, bool expandCollapsedGroups = false)` positions a specific slot at the top of the viewport with an optional sub-slot pixel offset.
- `ScrollByVerticalOffset(double deltaY)` scrolls by a relative pixel distance without re-anchoring to whole rows.
- `ScrollSlotIntoView(int slot)` and `TryScrollSlotIntoView(int slot, bool expandCollapsedGroups = true)` scroll a slot into view while honoring collapsed group guards.

## Row Group Spacer Styling

- Style spacer cells using the `.row-group-spacer` style class (`DataGridCell.row-group-spacer`) or assign a dedicated `ControlTheme` via `DataGrid.RowGroupSpacerCellTheme`.
- Read the active spacer width via `DataGrid.RowGroupSpacerWidth` and customize per-level indent with `DataGrid.RowGroupSublevelIndent`.

## Current Cell & Selection Update Batching

- `SetCurrentCell(int rowIndex, int columnIndex, bool updateSelection = false, bool scrollIntoView = false)` and `SetCurrentCell(int rowIndex, DataGridColumn column, ...)` move currency using user `Columns` indices (independent of the row group spacer column) without unintentionally modifying selection.
- `SetCurrentSlot(int slot, int columnIndex = -1, bool updateSelection = false, bool scrollIntoView = false)` supports focusing row group header slots as well as data rows.
- `BeginSelectionUpdate()` returns a nestable, idempotent `IDisposable` scope that coalesces `SelectionChanged` notifications until the outermost scope is disposed.

## Column Header Drag Lifecycle

- Inspect active per-grid drag state via `DataGrid.ColumnHeaderDragMode` (`None`, `Reorder`, `Resize`) and `DataGrid.DraggingColumn`.
- Handle `ColumnHeaderDragStarted` (cancelable via `e.Cancel = true`) and `ColumnHeaderDragCompleted` (with `OriginalWidth`, `FinalWidth`, `OriginalDisplayIndex`, `FinalDisplayIndex`, and `Canceled` for capture-loss cancellation).
