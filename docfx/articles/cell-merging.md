# Cell Merging and Spanning

ProDataGrid supports merging cells vertically, horizontally, or across 2D rectangular spans while preserving virtualization, sorting, filtering, grouping, keyboard navigation, cell selection, editing, clipboard export, and accessibility.

## Modes

Cell merging is controlled by `DataGrid.CellMergeMode` (default: `DataGridCellMergeMode.None`, incurring zero runtime overhead when disabled):

- `None`: Cell merging is disabled.
- `Explicit`: Only spans returned by `DataGrid.CellMergeProvider` (such as `DataGridCellMergeModel`) are applied.
- `AdjacentEqualValues`: Automatically merges adjacent equal values according to `DataGrid.CellMergeDirection` (`Vertical`, `Horizontal`, or `Both`), in addition to any explicit spans from `CellMergeProvider`.

## Explicit Spans (`DataGridCellMergeModel`)

```csharp
var mergeModel = new DataGridCellMergeModel();
mergeModel.AddSpan(startRowIndex: 0, startColumnIndex: 0, rowSpan: 3, columnSpan: 1);
mergeModel.AddSpan(startRowIndex: 1, startColumnIndex: 1, rowSpan: 2, columnSpan: 2);

grid.CellMergeMode = DataGridCellMergeMode.Explicit;
grid.CellMergeProvider = mergeModel;
```

`DataGridCellMergeModel` enforces disjoint spans (replacing overlapping spans on `AddSpan`) and implements `INotifyCellMergeChanged` via weak event subscriptions so shared models never leak closed grids. For large virtualized datasets, implement `IDataGridCellMergeProvider` directly to compute spans on demand in O(1).

## Automatic Adjacent Merging

```csharp
grid.CellMergeMode = DataGridCellMergeMode.AdjacentEqualValues;
grid.CellMergeDirection = DataGridCellMergeDirection.Vertical;
```

- Set `DataGridColumn.CanMergeCells = false` to opt specific columns out of automatic merging.
- Supply `DataGrid.CellMergeComparer` for custom equality semantics.
- In NativeAOT / reflection-disabled apps, attach a `DataGridColumnValueAccessor<TItem, TValue>` via `DataGridColumnMetadata.SetValueAccessor` for zero-reflection value evaluation.

## Behavioral Contracts

- **Sorting, filtering, and grouping**: Spans are evaluated in current view coordinates and automatically invalidated when sorting, filtering, grouping, data items, or column order/visibility change. Spans never cross row group headers/footers, collapsed slots, or frozen column boundaries.
- **Virtualization across viewport boundaries**: When a tall vertical span scrolls partially past the top of the viewport, the first displayed row within the span takes over as the viewport host cell and displays the anchor item's content. Scrolling back up restores the original anchor row cleanly. Recycled rows always clear merged state.
- **Selection and navigation**: Clicking any merged cell normalizes currency to the anchor cell and selects all cells covered by the span in cell-selection modes. Shift-range selection expands to include intersecting merged spans. Arrow keys step cleanly across merged spans without landing on hidden covered cells.
- **Editing**: `BeginEdit()` targets the anchor cell (scrolling it into view if clipped above the viewport). Committing an edit in `AdjacentEqualValues` mode automatically recalculates merges.
- **Clipboard export**: Tabular formats (TSV, CSV, Markdown, JSON, XML, YAML) emit the anchor value once and empty strings for covered cells; HTML export emits `<td rowspan="..." colspan="...">` attributes and omits covered cells.
- **Accessibility**: `DataGridCellAutomationPeer` exposes `RowSpan`, `ColumnSpan`, `RowIndex`, `ColumnIndex`, and `GetItemStatus()` on merged anchor cells while hiding covered cells from content/control trees.
- **Styling**: Merged cells receive the `:merged` pseudo-class (using the `DataGridMergedCellBackgroundBrush` theme token across Fluent, Fluent2, and Simple themes) and covered cells receive `:merged-covered`.
