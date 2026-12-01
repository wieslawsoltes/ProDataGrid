// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Avalonia.Automation.Peers;
using Avalonia.Collections;
using Avalonia.Controls.Automation.Peers;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Xunit;

namespace Avalonia.Controls.DataGridTests.CellMerging;

public class DataGridCellMergingTests
{
    private sealed class MergeRowItem : INotifyPropertyChanged
    {
        private string _category;
        private string _region;
        private string _value;

        public MergeRowItem(int id, string category, string region, string value)
        {
            Id = id;
            _category = category;
            _region = region;
            _value = value;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public int Id { get; }

        public string Category
        {
            get => _category;
            set
            {
                if (_category != value)
                {
                    _category = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Category)));
                }
            }
        }

        public string Region
        {
            get => _region;
            set
            {
                if (_region != value)
                {
                    _region = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Region)));
                }
            }
        }

        public string Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
                }
            }
        }
    }

    private static (Window Window, DataGrid Grid) CreateGrid(
        System.Collections.IEnumerable source,
        DataGridCellMergeMode mode,
        IDataGridCellMergeProvider? provider = null,
        DataGridCellMergeDirection direction = DataGridCellMergeDirection.Vertical,
        DataGridSelectionUnit selectionUnit = DataGridSelectionUnit.Cell,
        double width = 520,
        double height = 240,
        bool ownsViewFilter = true)
    {
        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            RowHeight = 24,
            SelectionMode = DataGridSelectionMode.Extended,
            SelectionUnit = selectionUnit,
            CellMergeMode = mode,
            CellMergeDirection = direction,
            CellMergeProvider = provider
        };

        if (!ownsViewFilter)
        {
            grid.FilteringModel.OwnsViewFilter = false;
        }

        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Category",
            Binding = new Binding(nameof(MergeRowItem.Category)),
            Width = new DataGridLength(120)
        });
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Region",
            Binding = new Binding(nameof(MergeRowItem.Region)),
            Width = new DataGridLength(120)
        });
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Value",
            Binding = new Binding(nameof(MergeRowItem.Value)),
            Width = new DataGridLength(120)
        });
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Id",
            Binding = new Binding(nameof(MergeRowItem.Id)),
            Width = new DataGridLength(80)
        });

        grid.ItemsSource = source;

        var window = new Window { Width = width, Height = height };
        window.SetThemeStyles();
        window.Content = grid;
        window.Show();
        Pump(window);

        return (window, grid);
    }

    private static void Pump(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static DataGridRow GetRealizedRow(DataGrid grid, int rowIndex)
    {
        int slot = grid.GetSlotFromRowIndex(rowIndex);
        Assert.True(grid.TryGetRealizedElementForSlot(slot, out var element), $"Expected row {rowIndex} (slot {slot}) to be realized.");
        return Assert.IsType<DataGridRow>(element);
    }

    [AvaloniaFact]
    public void ExplicitModel_Vertical_Horizontal_2DSpans_And_DynamicClear()
    {
        var items = new ObservableCollection<MergeRowItem>();
        for (int i = 0; i < 10; i++)
        {
            items.Add(new MergeRowItem(i, $"Cat {i}", $"Reg {i}", $"Val {i}"));
        }

        var model = new DataGridCellMergeModel();
        // 3x2 merged block at rows 1..3, columns 0..1
        model.AddSpan(1, 0, rowSpan: 3, columnSpan: 2);
        // 1x2 horizontal span at row 0, columns 2..3
        model.AddSpan(0, 2, rowSpan: 1, columnSpan: 2);

        var (window, grid) = CreateGrid(items, DataGridCellMergeMode.Explicit, provider: model);
        try
        {
            var row0 = GetRealizedRow(grid, 0);
            var row1 = GetRealizedRow(grid, 1);
            var row2 = GetRealizedRow(grid, 2);
            var row3 = GetRealizedRow(grid, 3);

            // Descending ZIndex so earlier rows paint downward spans over later rows
            Assert.True(row1.ZIndex > row2.ZIndex);
            Assert.True(row2.ZIndex > row3.ZIndex);

            // Row 0 horizontal span (col 2..3)
            var hAnchor = row0.Cells[2];
            var hCovered = row0.Cells[3];
            Assert.True(hAnchor.IsMergedCell);
            Assert.Equal(1, hAnchor.RowSpan);
            Assert.Equal(2, hAnchor.ColumnSpan);
            Assert.Equal(200, hAnchor.Bounds.Width, precision: 1); // 120 + 80
            Assert.Contains(":merged", hAnchor.Classes);
            Assert.True(hCovered.IsMergedCoveredCell);
            Assert.False(hCovered.IsVisible);
            Assert.False(hCovered.IsHitTestVisible);

            // 3x2 block anchor at (1,0)
            var anchor = row1.Cells[0];
            Assert.True(anchor.IsMergedCell);
            Assert.Equal(3, anchor.RowSpan);
            Assert.Equal(2, anchor.ColumnSpan);
            Assert.Equal(240, anchor.Bounds.Width, precision: 1); // 120 + 120
            Assert.True(anchor.Bounds.Height >= 71, $"Expected 3-row height (~72), got {anchor.Bounds.Height}.");
            Assert.True(anchor.IsVisible);

            // All 5 covered cells in 3x2 block are hidden
            Assert.True(row1.Cells[1].IsMergedCoveredCell);
            Assert.False(row1.Cells[1].IsVisible);
            Assert.True(row2.Cells[0].IsMergedCoveredCell);
            Assert.False(row2.Cells[0].IsVisible);
            Assert.True(row2.Cells[1].IsMergedCoveredCell);
            Assert.False(row2.Cells[1].IsVisible);
            Assert.True(row3.Cells[0].IsMergedCoveredCell);
            Assert.False(row3.Cells[0].IsVisible);
            Assert.True(row3.Cells[1].IsMergedCoveredCell);
            Assert.False(row3.Cells[1].IsVisible);

            // Clearing model restores all cells cleanly
            model.Clear();
            Pump(window);

            Assert.False(anchor.IsMergedCell);
            Assert.Equal(1, anchor.RowSpan);
            Assert.Equal(1, anchor.ColumnSpan);
            Assert.False(row2.Cells[0].IsMergedCoveredCell);
            Assert.True(row2.Cells[0].IsVisible);
            Assert.True(row2.Cells[0].IsHitTestVisible);
            Assert.Equal(120, anchor.Bounds.Width, precision: 1);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AdjacentEqualValues_Respects_Sorting_Filtering_Grouping_And_ColumnOptOut()
    {
        var items = new ObservableCollection<MergeRowItem>
        {
            new(0, "Alpha", "North", "10"),
            new(1, "Alpha", "North", "20"),
            new(2, "Beta",  "North", "30"),
            new(3, "Alpha", "South", "40"),
            new(4, "Beta",  "South", "50")
        };

        var view = new DataGridCollectionView(items);
        var (window, grid) = CreateGrid(view, DataGridCellMergeMode.AdjacentEqualValues, ownsViewFilter: false);
        try
        {
            // Initial order: rows 0..1 share Category="Alpha"; rows 0..2 share Region="North"
            Assert.True(grid.TryGetMergedCellSpan(0, 0, out var catSpan));
            Assert.Equal(new DataGridCellSpan(0, 0, 2, 1), catSpan);

            Assert.True(grid.TryGetMergedCellSpan(0, 1, out var regSpan));
            Assert.Equal(new DataGridCellSpan(0, 1, 3, 1), regSpan);

            // Opt out column 1 (Region)
            grid.Columns[1].CanMergeCells = false;
            Pump(window);
            Assert.False(grid.TryGetMergedCellSpan(0, 1, out _));

            // Sort by Category -> all 3 "Alpha" rows become adjacent (rows 0..2), 2 "Beta" rows (rows 3..4)
            view.SortDescriptions.Add(DataGridSortDescription.FromPath(nameof(MergeRowItem.Category)));
            view.Refresh();
            Pump(window);

            Assert.True(grid.TryGetMergedCellSpan(0, 0, out var sortedAlphaSpan));
            Assert.Equal(new DataGridCellSpan(0, 0, 3, 1), sortedAlphaSpan);
            Assert.True(grid.TryGetMergedCellSpan(3, 0, out var sortedBetaSpan));
            Assert.Equal(new DataGridCellSpan(3, 0, 2, 1), sortedBetaSpan);

            // Filter out Id == 1 -> only 2 "Alpha" rows remain
            view.Filter = obj => ((MergeRowItem)obj).Id != 1;
            view.Refresh();
            Pump(window);

            Assert.True(grid.TryGetMergedCellSpan(0, 0, out var filteredAlphaSpan));
            Assert.Equal(new DataGridCellSpan(0, 0, 2, 1), filteredAlphaSpan);

            // Grouping by Region: even if Category="Alpha" appears in both North and South groups,
            // it MUST NOT merge across the group header boundary!
            view.Filter = null;
            view.SortDescriptions.Clear();
            view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(MergeRowItem.Region)));
            view.Refresh();
            Pump(window);

            // North group has rows: Alpha(0), Alpha(1), Beta(2). South group has Alpha(3), Beta(4).
            // Verify row 0..1 merge, and row 3 (South Alpha) is NOT merged with North!
            Assert.True(grid.TryGetMergedCellSpan(0, 0, out var groupedNorthSpan));
            Assert.Equal(2, groupedNorthSpan.RowSpan);
            Assert.False(grid.TryGetMergedCellSpan(3, 0, out _));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Virtualization_SpansCrossingTopBottomAndHorizontalViewportBoundaries_And_Recycling()
    {
        var items = new ObservableCollection<MergeRowItem>();
        for (int i = 0; i < 60; i++)
        {
            items.Add(new MergeRowItem(i, $"AnchorCat {i}", $"Reg {i}", $"Val {i}"));
        }

        var model = new DataGridCellMergeModel();
        // Tall 15-row vertical span from row 0..14 in col 0 (exceeds 200px viewport height!)
        model.AddSpan(0, 0, rowSpan: 15, columnSpan: 1);
        // Wide horizontal span across cols 1..3 in row 2
        model.AddSpan(2, 1, rowSpan: 1, columnSpan: 3);

        var (window, grid) = CreateGrid(
            items,
            DataGridCellMergeMode.Explicit,
            provider: model,
            width: 300,
            height: 200);
        try
        {
            // 1. Bottom viewport boundary: row 0 hosts the 15-row span extending past the bottom
            var row0 = GetRealizedRow(grid, 0);
            var cell0 = row0.Cells[0];
            Assert.True(cell0.IsMergedCell);
            Assert.Equal(15, cell0.RowSpan);
            Assert.True(cell0.Bounds.Height > 300, $"Expected 15-row span height (~360), got {cell0.Bounds.Height}.");

            // 2. Top viewport boundary: scroll down to row 5 (rows 0..4 are off-screen above viewport!)
            Assert.True(grid.ScrollToSlot(5));
            Pump(window);

            Assert.Equal(5, grid.FirstDisplayedSlot);
            var row5 = GetRealizedRow(grid, 5);
            var hostCell5 = row5.Cells[0];
            Assert.True(hostCell5.IsMergedCell);
            Assert.False(hostCell5.IsMergedCoveredCell);
            Assert.True(hostCell5.IsVisible);
            Assert.Equal(15, hostCell5.RowSpan);
            Assert.Equal(0, hostCell5.MergedAnchorRowIndex);
            // Viewport host carries the anchor row's DataContext so anchor content stays visible!
            Assert.Same(items[0], hostCell5.DataContext);
            // Subsequent rows inside the span remain covered
            var row6 = GetRealizedRow(grid, 6);
            Assert.True(row6.Cells[0].IsMergedCoveredCell);
            Assert.False(row6.Cells[0].IsVisible);

            // 3. Scroll far away (row 40) so merged rows are recycled into normal unmerged rows
            Assert.True(grid.ScrollToSlot(40));
            Pump(window);

            var row40 = GetRealizedRow(grid, 40);
            Assert.False(row40.Cells[0].IsMergedCell);
            Assert.False(row40.Cells[0].IsMergedCoveredCell);
            Assert.True(row40.Cells[0].IsVisible);
            Assert.Same(items[40], row40.Cells[0].DataContext);

            // 4. Scroll back up to row 0 -> row 0 resumes hosting, row 5 switches back to covered
            Assert.True(grid.ScrollToSlot(0));
            Pump(window);

            var row0Again = GetRealizedRow(grid, 0);
            var row5Again = GetRealizedRow(grid, 5);
            Assert.True(row0Again.Cells[0].IsMergedCell);
            Assert.True(row0Again.Cells[0].IsVisible);
            Assert.True(row5Again.Cells[0].IsMergedCoveredCell);
            Assert.False(row5Again.Cells[0].IsVisible);

            // 5. Horizontal viewport boundary: scroll right past col 0 (120px) and partway into col 1 (160px)
            // Row 2's horizontal span (cols 1..3 = 320px wide) must remain visible!
            grid.UpdateHorizontalOffset(160);
            Pump(window);

            var row2 = GetRealizedRow(grid, 2);
            var wideCell = row2.Cells[1];
            Assert.True(wideCell.IsMergedCell);
            Assert.True(wideCell.IsVisible);
            Assert.Equal(320, wideCell.Bounds.Width, precision: 1); // 120 + 120 + 80
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void FrozenColumnBoundary_ClampsHorizontalSpan()
    {
        var items = new ObservableCollection<MergeRowItem>
        {
            new(0, "Same", "Same", "Same"),
            new(1, "Other", "Other", "Other")
        };

        var model = new DataGridCellMergeModel();
        model.AddSpan(0, 0, rowSpan: 1, columnSpan: 3);

        var (window, grid) = CreateGrid(items, DataGridCellMergeMode.Explicit, provider: model);
        try
        {
            grid.FrozenColumnCount = 1; // col 0 is frozen, cols 1..3 are scrolling
            grid.InvalidateCellMerges();
            Pump(window);

            // Cannot span across frozen-left into scrolling zone -> clamped to 1x1 (not merged)
            Assert.False(grid.TryGetMergedCellSpan(0, 0, out _));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Selection_KeyboardNavigation_And_Editing_AcrossMergedCells()
    {
        var items = new ObservableCollection<MergeRowItem>
        {
            new(0, "GroupA", "R0", "V0"),
            new(1, "GroupA", "R1", "V1"),
            new(2, "GroupA", "R2", "V2"),
            new(3, "GroupB", "R3", "V3"),
            new(4, "GroupC", "R4", "V4")
        };

        var model = new DataGridCellMergeModel();
        // Horizontal span on row 0 across cols 1..2
        model.AddSpan(0, 1, rowSpan: 1, columnSpan: 2);

        var (window, grid) = CreateGrid(
            items,
            DataGridCellMergeMode.AdjacentEqualValues,
            provider: model,
            selectionUnit: DataGridSelectionUnit.Cell);
        try
        {
            // Col 0 rows 0..2 are auto-merged (GroupA); Row 0 cols 1..2 are explicitly merged.
            var row0 = GetRealizedRow(grid, 0);
            var mergedCell = row0.Cells[0];

            // 1. Clicking merged cell selects all 3 cells in the vertical span and anchors CurrentCell at (0,0)
            var clickPoint = mergedCell.TranslatePoint(new Point(20, 30), window)!.Value;
            window.MouseMove(clickPoint);
            window.MouseDown(clickPoint, MouseButton.Left);
            window.MouseUp(clickPoint, MouseButton.Left);
            Pump(window);

            Assert.Equal(0, grid.CurrentCell.RowIndex);
            Assert.Equal(0, grid.CurrentCell.ColumnIndex);
            Assert.Equal(3, grid.SelectedCells.Count);
            Assert.Contains(grid.SelectedCells, c => c.RowIndex == 0 && c.ColumnIndex == 0);
            Assert.Contains(grid.SelectedCells, c => c.RowIndex == 1 && c.ColumnIndex == 0);
            Assert.Contains(grid.SelectedCells, c => c.RowIndex == 2 && c.ColumnIndex == 0);

            // 2. Pressing Down skips rows 1 and 2 and lands directly on row 3!
            window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
            Pump(window);
            Assert.Equal(3, grid.CurrentCell.RowIndex);
            Assert.Equal(0, grid.CurrentCell.ColumnIndex);

            // 3. Pressing Up from row 3 lands on anchor row 0!
            window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.None);
            Pump(window);
            Assert.Equal(0, grid.CurrentCell.RowIndex);
            Assert.Equal(0, grid.CurrentCell.ColumnIndex);

            // 4. Pressing Right moves to horizontal span anchor (0,1); pressing Right again skips col 2 to (0,3)!
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            Pump(window);
            Assert.Equal(0, grid.CurrentCell.RowIndex);
            Assert.Equal(1, grid.CurrentCell.ColumnIndex);

            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            Pump(window);
            Assert.Equal(0, grid.CurrentCell.RowIndex);
            Assert.Equal(3, grid.CurrentCell.ColumnIndex);

            // 5. Pressing Left from (0,3) lands on horizontal span anchor (0,1)!
            window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
            Pump(window);
            Assert.Equal(0, grid.CurrentCell.RowIndex);
            Assert.Equal(1, grid.CurrentCell.ColumnIndex);

            // 6. Editing a merged cell edits the anchor and splits AdjacentEqualValues on commit
            grid.SetCurrentCell(0, 0, updateSelection: false);
            Pump(window);
            Assert.True(grid.BeginEdit());
            Pump(window);
            items[0].Category = "ChangedA";
            Assert.True(grid.CommitEdit());
            Pump(window);

            // Row 0 is no longer merged; rows 1..2 remain merged (RowSpan == 2)
            Assert.False(grid.TryGetMergedCellSpan(0, 0, out _));
            Assert.True(grid.TryGetMergedCellSpan(1, 0, out var splitSpan));
            Assert.Equal(new DataGridCellSpan(1, 0, 2, 1), splitSpan);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ClipboardExport_DeduplicatesText_And_EmitsHtmlRowSpanAndColSpan()
    {
        var items = new ObservableCollection<MergeRowItem>
        {
            new(0, "GroupA", "R0", "V0"),
            new(1, "GroupA", "R1", "V1"),
            new(2, "GroupB", "R2", "V2")
        };

        var model = new DataGridCellMergeModel();
        model.AddSpan(0, 0, rowSpan: 2, columnSpan: 1);
        model.AddSpan(2, 1, rowSpan: 1, columnSpan: 2);

        var (window, grid) = CreateGrid(
            items,
            DataGridCellMergeMode.Explicit,
            provider: model,
            selectionUnit: DataGridSelectionUnit.FullRow);
        try
        {
            grid.ClipboardCopyMode = DataGridClipboardCopyMode.ExcludeHeader;
            grid.SelectAll();
            Pump(window);

            var rows = new List<DataGridRowClipboardEventArgs>();
            grid.CopyingRowClipboardContent += (_, e) => rows.Add(e);

            // Capture exported payloads via custom IDataGridClipboardExporter wrapper
            string? exportedText = null;
            string? exportedHtml = null;

            var textExporter = new TextClipboardFormatExporter();
            var htmlExporter = new HtmlClipboardFormatExporter();

            grid.CopySelectionToClipboard(DataGridClipboardExportFormat.Text);
            Assert.Equal(3, rows.Count);

            // Row 0 col 0 has "GroupA"; Row 1 col 0 is covered so it exports ""
            Assert.Equal("GroupA", rows[0].ClipboardRowContent[0].Content?.ToString());
            Assert.Equal(string.Empty, rows[1].ClipboardRowContent[0].Content?.ToString());
            // Row 2 col 1 has "R2"; Row 2 col 2 is covered so it exports ""
            Assert.Equal("R2", rows[2].ClipboardRowContent[1].Content?.ToString());
            Assert.Equal(string.Empty, rows[2].ClipboardRowContent[2].Content?.ToString());

            var textContext = new DataGridClipboardExportContext(
                grid,
                rows,
                DataGridClipboardCopyMode.ExcludeHeader,
                DataGridClipboardExportFormat.Text,
                DataGridSelectionUnit.FullRow);
            var textItem = new DataTransferItem();
            Assert.True(textExporter.TryExport(textContext, textItem));
            exportedText = textItem.TryGetText();
            Assert.NotNull(exportedText);
            var lines = exportedText!.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal("GroupA\tR0\tV0\t0", lines[0]);
            Assert.Equal("\tR1\tV1\t1", lines[1]);
            Assert.Equal("GroupB\tR2\t\t2", lines[2]);

            var htmlContext = new DataGridClipboardExportContext(
                grid,
                rows,
                DataGridClipboardCopyMode.ExcludeHeader,
                DataGridClipboardExportFormat.Html,
                DataGridSelectionUnit.FullRow);
            var htmlItem = new DataTransferItem();
            Assert.True(htmlExporter.TryExport(htmlContext, htmlItem));
            exportedHtml = htmlItem.TryGetText();
            Assert.NotNull(exportedHtml);
            Assert.Contains("<td rowspan=\"2\">GroupA</td>", exportedHtml);
            Assert.Contains("<td colspan=\"2\">R2</td>", exportedHtml);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Accessibility_PeerExposesSpanMetadata_And_HidesCoveredCells()
    {
        var items = new ObservableCollection<MergeRowItem>
        {
            new(0, "GroupA", "R0", "V0"),
            new(1, "GroupA", "R1", "V1")
        };

        var model = new DataGridCellMergeModel();
        model.AddSpan(0, 0, rowSpan: 2, columnSpan: 2);

        var (window, grid) = CreateGrid(items, DataGridCellMergeMode.Explicit, provider: model);
        try
        {
            var row0 = GetRealizedRow(grid, 0);
            var row1 = GetRealizedRow(grid, 1);

            var anchorPeer = Assert.IsType<DataGridCellAutomationPeer>(ControlAutomationPeer.CreatePeerForElement(row0.Cells[0]));
            Assert.True(anchorPeer.IsContentElement());
            Assert.True(anchorPeer.IsControlElement());
            Assert.Equal(2, anchorPeer.RowSpan);
            Assert.Equal(2, anchorPeer.ColumnSpan);
            Assert.Equal(0, anchorPeer.RowIndex);
            Assert.Equal(0, anchorPeer.ColumnIndex);
            Assert.Equal("RowSpan=2, ColumnSpan=2", anchorPeer.GetItemStatus());

            var coveredPeer = Assert.IsType<DataGridCellAutomationPeer>(ControlAutomationPeer.CreatePeerForElement(row1.Cells[1]));
            Assert.False(coveredPeer.IsContentElement());
            Assert.False(coveredPeer.IsControlElement());
        }
        finally
        {
            window.Close();
        }
    }
}
