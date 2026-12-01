// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Collections;
using Avalonia.Controls.DataGridHierarchical;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Avalonia.Controls.DataGridTests.Slots;

public class DataGridPublicSlotAndDragApiTests
{
    private sealed class SampleItem
    {
        public SampleItem(int id, string group, string subGroup, string name)
        {
            Id = id;
            Group = group;
            SubGroup = subGroup;
            Name = name;
        }

        public int Id { get; }
        public string Group { get; }
        public string SubGroup { get; }
        public string Name { get; }
    }

    private sealed class TreeItem
    {
        public TreeItem(string name, params TreeItem[] children)
        {
            Name = name;
            Children = new ObservableCollection<TreeItem>(children);
        }

        public string Name { get; }
        public ObservableCollection<TreeItem> Children { get; }
    }

    private static (Window Window, DataGrid Grid, ObservableCollection<SampleItem> Items) CreateGrid(
        int count = 40,
        bool grouped = false,
        bool nestedGroups = false,
        Func<object, bool>? filter = null)
    {
        var items = new ObservableCollection<SampleItem>();
        for (int i = 0; i < count; i++)
        {
            items.Add(new SampleItem(i, $"G{i / 10}", $"S{(i / 5) % 2}", $"Item {i}"));
        }

        System.Collections.IEnumerable source;
        if (grouped || filter != null)
        {
            var view = new DataGridCollectionView(items);
            if (grouped)
            {
                view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(SampleItem.Group)));
                if (nestedGroups)
                {
                    view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(SampleItem.SubGroup)));
                }
            }

            if (filter != null)
            {
                view.Filter = filter;
                view.Refresh();
            }

            source = view;
        }
        else
        {
            source = items;
        }

        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            RowHeight = 24,
            SelectionMode = DataGridSelectionMode.Extended,
            CanUserResizeColumns = true,
            CanUserReorderColumns = true
        };

        if (filter != null)
        {
            grid.FilteringModel.OwnsViewFilter = false;
        }

        grid.ItemsSource = source;

        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Id",
            Binding = new Binding(nameof(SampleItem.Id)),
            Width = new DataGridLength(80)
        });
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Name",
            Binding = new Binding(nameof(SampleItem.Name)),
            Width = new DataGridLength(140)
        });
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Group",
            Binding = new Binding(nameof(SampleItem.Group)),
            Width = new DataGridLength(120)
        });

        var window = new Window
        {
            Width = 500,
            Height = 260
        };
        window.SetThemeStyles();
        window.Content = grid;
        window.Show();
        Pump(window);

        return (window, grid, items);
    }

    private static void Pump(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void ReadOnlySlotApi_Handles_Flat_Filtered_And_Invalid_Indices()
    {
        var (window, grid, _) = CreateGrid(count: 30, filter: obj => ((SampleItem)obj).Id % 2 == 0);
        try
        {
            Assert.Equal(15, grid.SlotCount);
            Assert.Equal(15, grid.VisibleSlotCount);
            Assert.Equal(0, grid.GetFirstVisibleSlot());
            Assert.Equal(14, grid.GetLastVisibleSlot());
            Assert.True(grid.FirstDisplayedSlot >= 0);
            Assert.True(grid.LastDisplayedSlot >= grid.FirstDisplayedSlot);
            Assert.Equal(0, grid.RowGroupSpacerWidth);
            Assert.Empty(grid.GetRowGroupSlotInfos());

            Assert.Equal(0, grid.GetSlotFromRowIndex(0));
            Assert.Equal(14, grid.GetSlotFromRowIndex(14));
            Assert.Equal(-1, grid.GetSlotFromRowIndex(-1));
            Assert.Equal(-1, grid.GetSlotFromRowIndex(15));

            Assert.Equal(0, grid.GetRowIndexFromSlot(0));
            Assert.Equal(14, grid.GetRowIndexFromSlot(14));
            Assert.Equal(-1, grid.GetRowIndexFromSlot(-1));
            Assert.Equal(-1, grid.GetRowIndexFromSlot(15));

            var item0 = Assert.IsType<SampleItem>(grid.GetItemForSlot(0));
            var item1 = Assert.IsType<SampleItem>(grid.GetItemForSlot(1));
            Assert.Equal(0, item0.Id);
            Assert.Equal(2, item1.Id);
            Assert.Null(grid.GetItemForSlot(-1));
            Assert.Null(grid.GetItemForSlot(999));

            Assert.False(grid.IsSlotCollapsed(-1));
            Assert.False(grid.IsSlotCollapsed(0));
            Assert.False(grid.IsSlotCollapsed(999));
            Assert.False(grid.IsRowGroupSlot(0));
            Assert.False(grid.IsRowGroupHeaderSlot(0));
            Assert.False(grid.IsRowGroupFooterSlot(0));
            Assert.False(grid.TryGetGroupInfoForSlot(0, out _));
            Assert.False(grid.TryGetEnclosingGroupInfo(0, out _));

            Assert.True(grid.TryGetNextVisibleSlot(-1, out int first));
            Assert.Equal(0, first);
            Assert.True(grid.TryGetNextVisibleSlot(0, out int second));
            Assert.Equal(1, second);
            Assert.False(grid.TryGetNextVisibleSlot(14, out int afterLast));
            Assert.Equal(-1, afterLast);

            Assert.True(grid.TryGetPreviousVisibleSlot(15, out int last));
            Assert.Equal(14, last);
            Assert.False(grid.TryGetPreviousVisibleSlot(0, out int beforeFirst));
            Assert.Equal(-1, beforeFirst);

            Assert.True(grid.TryGetRealizedElementForSlot(grid.FirstDisplayedSlot, out Control? realized));
            var row = Assert.IsType<DataGridRow>(realized);
            Assert.Equal(grid.FirstDisplayedSlot, row.Slot);

            // Off-screen slot is not realized
            Assert.False(grid.TryGetRealizedElementForSlot(14, out _));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ReadOnlySlotApi_Works_With_Hierarchical_Views()
    {
        var roots = new ObservableCollection<TreeItem>
        {
            new("Root A", new TreeItem("Child A1"), new TreeItem("Child A2")),
            new("Root B", new TreeItem("Child B1"))
        };

        var model = new HierarchicalModel(new HierarchicalOptions
        {
            ChildrenSelector = item => ((TreeItem)item).Children,
            IsLeafSelector = item => ((TreeItem)item).Children.Count == 0
        });
        model.SetRoots(roots);

        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            RowHeight = 24,
            HierarchicalModel = model,
            HierarchicalRowsEnabled = true,
            ItemsSource = model.ObservableFlattened
        };
        grid.Columns.Add(new DataGridHierarchicalColumn
        {
            Header = "Name",
            Binding = new Binding("Item.Name"),
            Width = new DataGridLength(200)
        });

        var window = new Window { Width = 400, Height = 240 };
        window.SetThemeStyles();
        window.Content = grid;
        window.Show();
        Pump(window);

        try
        {
            Assert.Equal(2, grid.SlotCount);
            var rootNode = Assert.IsType<HierarchicalNode>(grid.GetItemForSlot(0));
            Assert.Equal("Root A", ((TreeItem)rootNode.Item).Name);

            model.Expand(rootNode);
            Pump(window);

            Assert.Equal(4, grid.SlotCount);
            var childNode = Assert.IsType<HierarchicalNode>(grid.GetItemForSlot(1));
            Assert.Equal("Child A1", ((TreeItem)childNode.Item).Name);
            Assert.Equal(1, grid.GetSlotFromRowIndex(1));
            Assert.Equal(1, grid.GetRowIndexFromSlot(1));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void GroupSlotApi_Snapshots_CollapseNavigation_And_HeaderProperties()
    {
        var (window, grid, _) = CreateGrid(count: 30, grouped: true, nestedGroups: true);
        try
        {
            var groups = grid.GetRowGroupSlotInfos();
            // 3 top-level groups + 6 sub-groups = 9 group headers; 30 items => 39 total slots
            Assert.Equal(9, groups.Count);
            Assert.Equal(39, grid.SlotCount);
            Assert.Equal(39, grid.VisibleSlotCount);

            var firstTopGroup = groups[0];
            Assert.True(firstTopGroup.IsValid);
            Assert.Equal(0, firstTopGroup.Slot);
            Assert.Equal(0, firstTopGroup.Level);
            Assert.True(firstTopGroup.IsExpanded);
            Assert.False(firstTopGroup.IsFooter);
            Assert.Equal("G0", firstTopGroup.Group?.Key);

            // Realized group header exposes public Group, Slot, Level, IsExpanded, GroupInfo
            Assert.True(grid.TryGetRealizedElementForSlot(0, out Control? headerControl));
            var header = Assert.IsType<DataGridRowGroupHeader>(headerControl);
            Assert.Same(firstTopGroup.Group, header.Group);
            Assert.Equal(0, header.Slot);
            Assert.Equal(0, header.Level);
            Assert.True(header.IsExpanded);
            Assert.Equal(firstTopGroup, header.GroupInfo);

            // First data row is at slot 2 (slot 0 = G0, slot 1 = S0)
            Assert.True(grid.IsRowGroupHeaderSlot(0));
            Assert.True(grid.IsRowGroupSlot(1));
            Assert.False(grid.IsRowGroupSlot(2));
            Assert.Equal(2, grid.GetSlotFromRowIndex(0));
            Assert.Equal(0, grid.GetRowIndexFromSlot(2));
            Assert.Equal(-1, grid.GetRowIndexFromSlot(0));
            Assert.Null(grid.GetItemForSlot(0));

            // Enclosing group for data slot 2 is subgroup S0 at slot 1
            Assert.True(grid.TryGetEnclosingGroupInfo(2, out var enclosing));
            Assert.Equal(1, enclosing.Slot);
            Assert.Equal(1, enclosing.Level);
            Assert.Equal("S0", enclosing.Group?.Key);

            // Collapse top-level group G0; verify snapshot immutability and visible slot skipping
            grid.CollapseRowGroup(firstTopGroup.Group!, collapseAllSubgroups: false);
            Pump(window);

            // Previous snapshot remains immutable
            Assert.True(firstTopGroup.IsExpanded);

            // New query reflects collapsed state
            Assert.True(grid.TryGetGroupInfoForSlot(0, out var updatedTopGroup));
            Assert.False(updatedTopGroup.IsExpanded);
            Assert.False(header.IsExpanded);
            Assert.True(grid.IsSlotCollapsed(1));
            Assert.True(grid.IsSlotCollapsed(2));

            int secondTopGroupSlot = groups[3].Slot; // G1 header
            Assert.True(grid.TryGetNextVisibleSlot(0, out int nextVisible));
            Assert.Equal(secondTopGroupSlot, nextVisible);
            Assert.True(grid.TryGetPreviousVisibleSlot(secondTopGroupSlot, out int prevVisible));
            Assert.Equal(0, prevVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SlotScrolling_ScrollToSlot_SubSlotOffset_CollapsedGuard_And_DeltaScroll()
    {
        var (window, grid, _) = CreateGrid(count: 60, grouped: true);
        try
        {
            Assert.Equal(0, grid.VerticalOffset);
            Assert.Equal(0, grid.HorizontalOffset);

            // Invalid inputs safely return false
            Assert.False(grid.ScrollToSlot(-1));
            Assert.False(grid.ScrollToSlot(grid.SlotCount));
            Assert.False(grid.ScrollToSlot(5, double.NaN));
            Assert.False(grid.ScrollByVerticalOffset(double.PositiveInfinity));

            // Scroll to slot 20 with a 10px sub-slot offset
            Assert.True(grid.ScrollToSlot(20, offsetWithinSlot: 10));
            Pump(window);

            Assert.Equal(20, grid.FirstDisplayedSlot);
            Assert.True(grid.VerticalOffset > 0);
            double offsetAfterSlot20 = grid.VerticalOffset;

            // Relative pixel scroll moves smoothly without re-anchoring back to whole slot
            Assert.True(grid.ScrollByVerticalOffset(7));
            Pump(window);
            Assert.True(grid.VerticalOffset > offsetAfterSlot20);

            // Collapsed slot guard
            var groups = grid.GetRowGroupSlotInfos();
            var group0 = groups[0];
            grid.CollapseRowGroup(group0.Group!, collapseAllSubgroups: false);
            Pump(window);

            int collapsedSlot = group0.Slot + 1;
            Assert.True(grid.IsSlotCollapsed(collapsedSlot));
            Assert.False(grid.ScrollToSlot(collapsedSlot, expandCollapsedGroups: false));
            Assert.False(grid.TryScrollSlotIntoView(collapsedSlot, expandCollapsedGroups: false));

            // Explicit expandCollapsedGroups: true expands and scrolls
            Assert.True(grid.ScrollToSlot(collapsedSlot, expandCollapsedGroups: true));
            Pump(window);
            Assert.False(grid.IsSlotCollapsed(collapsedSlot));
            Assert.Equal(collapsedSlot, grid.FirstDisplayedSlot);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RowGroupSpacerCellTheme_And_StyleClass_And_SpacerWidth()
    {
        var (window, grid, _) = CreateGrid(count: 15, grouped: true);
        try
        {
            Assert.True(grid.RowGroupSpacerWidth > 0);
            Assert.Equal(grid.RowGroupSublevelIndent, grid.RowGroupSpacerWidth, precision: 3);

            int firstDataSlot = grid.GetSlotFromRowIndex(0);
            Assert.True(grid.TryGetRealizedElementForSlot(firstDataSlot, out var element));
            var row = Assert.IsType<DataGridRow>(element);
            var spacerCell = row.Cells[0];
            Assert.Contains("row-group-spacer", spacerCell.Classes);

            var customSpacerTheme = new ControlTheme(typeof(DataGridCell));
            customSpacerTheme.Setters.Add(new Setter(TemplatedControl.BackgroundProperty, Brushes.LightCoral));

            grid.RowGroupSpacerCellTheme = customSpacerTheme;
            Pump(window);

            Assert.Same(customSpacerTheme, spacerCell.Theme);

            // Updating RowGroupSublevelIndent updates RowGroupSpacerWidth
            grid.RowGroupSublevelIndent = 32;
            Pump(window);
            Assert.Equal(32, grid.RowGroupSpacerWidth, precision: 3);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SetCurrentCell_And_SetCurrentSlot_RespectSelectionFlag_Grouping_And_Cancellation()
    {
        var (window, grid, items) = CreateGrid(count: 20, grouped: true);
        try
        {
            grid.SelectedItems.Add(items[0]);
            Pump(window);

            // Move current cell to row 3, user column 1 (Name) WITHOUT changing selection
            Assert.True(grid.SetCurrentCell(3, 1, updateSelection: false, scrollIntoView: false));
            Pump(window);

            Assert.Equal(grid.GetSlotFromRowIndex(3), grid.CurrentSlot);
            Assert.Same(grid.Columns[1], grid.CurrentColumn);
            Assert.Single(grid.SelectedItems);
            Assert.Same(items[0], grid.SelectedItems[0]);

            // Focus a row group header slot directly via SetCurrentSlot without altering selection
            var groupSlot = grid.GetRowGroupSlotInfos()[0].Slot;
            Assert.True(grid.SetCurrentSlot(groupSlot, columnIndex: 0, updateSelection: false, scrollIntoView: false));
            Pump(window);
            Assert.Equal(groupSlot, grid.CurrentSlot);
            Assert.Single(grid.SelectedItems);

            // SelectionChanging cancellation prevents SetCurrentCell(..., updateSelection: true)
            bool cancelSelection = true;
            grid.SelectionChanging += (_, e) =>
            {
                if (cancelSelection)
                {
                    e.Cancel = true;
                }
            };

            Assert.False(grid.SetCurrentCell(5, 0, updateSelection: true, scrollIntoView: false));
            Assert.Equal(groupSlot, grid.CurrentSlot);
            Assert.Single(grid.SelectedItems);

            cancelSelection = false;
            Assert.True(grid.SetCurrentCell(5, 0, updateSelection: true, scrollIntoView: false));
            Pump(window);
            Assert.Equal(grid.GetSlotFromRowIndex(5), grid.CurrentSlot);
            Assert.Single(grid.SelectedItems);
            Assert.Same(items[5], grid.SelectedItems[0]);

            // Clearing via (-1, -1)
            Assert.True(grid.SetCurrentCell(-1, -1, updateSelection: false));
            Assert.Equal(-1, grid.CurrentSlot);
            Assert.Single(grid.SelectedItems);

            // Out-of-bounds returns false safely
            Assert.False(grid.SetCurrentCell(999, 0));
            Assert.False(grid.SetCurrentCell(0, 99));
            Assert.False(grid.SetCurrentSlot(999));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void BeginSelectionUpdate_Coalesces_SupportsNesting_DoubleDispose_And_Reentrancy()
    {
        var (window, grid, items) = CreateGrid(count: 20);
        try
        {
            int eventCount = 0;
            bool triggerReentrant = false;
            grid.SelectionChanged += (_, _) =>
            {
                eventCount++;
                if (triggerReentrant)
                {
                    triggerReentrant = false;
                    grid.SelectedItems.Add(items[9]);
                }
            };

            using (var outer = grid.BeginSelectionUpdate())
            {
                grid.SelectedItems.Add(items[1]);
                using (var inner = grid.BeginSelectionUpdate())
                {
                    grid.SelectedItems.Add(items[2]);
                    grid.SelectedItems.Add(items[3]);
                    // Double dispose of inner must not prematurely flush outer
                    inner.Dispose();
                }

                Assert.Equal(0, eventCount);
                grid.SelectedItems.Add(items[4]);
                outer.Dispose();
                // Double dispose of outer must be a no-op
            }

            Assert.Equal(1, eventCount);
            Assert.Equal(4, grid.SelectedItems.Count);

            // Reentrant mutation inside SelectionChanged fires cleanly without corrupting state
            eventCount = 0;
            triggerReentrant = true;
            using (grid.BeginSelectionUpdate())
            {
                grid.SelectedItems.Add(items[5]);
            }

            Assert.Equal(2, eventCount);
            Assert.Contains(items[9], grid.SelectedItems.Cast<SampleItem>());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ColumnHeaderDragEvents_Resize_Complete_Cancel_And_CaptureLoss()
    {
        var (window, grid, _) = CreateGrid(count: 10);
        try
        {
            var col0 = grid.Columns[0];
            var header0 = grid.GetVisualDescendants()
                .OfType<DataGridColumnHeader>()
                .First(h => ReferenceEquals(h.OwningColumn, col0));

            var startedEvents = new List<DataGridColumnHeaderDragStartedEventArgs>();
            var completedEvents = new List<DataGridColumnHeaderDragCompletedEventArgs>();
            DataGridColumnHeaderDragMode modeInsideCompleted = DataGridColumnHeaderDragMode.Resize;
            DataGridColumn? draggingColInsideCompleted = col0;

            grid.ColumnHeaderDragStarted += (_, e) => startedEvents.Add(e);
            grid.ColumnHeaderDragCompleted += (_, e) =>
            {
                modeInsideCompleted = grid.ColumnHeaderDragMode;
                draggingColInsideCompleted = grid.DraggingColumn;
                completedEvents.Add(e);
            };

            // 1. Normal resize drag on right edge of header0
            var resizeStart = header0.TranslatePoint(new Point(header0.Bounds.Width - 2, header0.Bounds.Height / 2), window)!.Value;
            window.MouseMove(resizeStart);
            window.MouseDown(resizeStart, MouseButton.Left);
            Pump(window);

            Assert.Single(startedEvents);
            Assert.Equal(DataGridColumnHeaderDragMode.Resize, startedEvents[0].DragMode);
            Assert.Same(col0, startedEvents[0].Column);
            Assert.Equal(DataGridColumnHeaderDragMode.Resize, grid.ColumnHeaderDragMode);
            Assert.Same(col0, grid.DraggingColumn);

            var resizeEnd = resizeStart + new Vector(30, 0);
            window.MouseMove(resizeEnd, RawInputModifiers.LeftMouseButton);
            window.MouseUp(resizeEnd, MouseButton.Left);
            Pump(window);

            Assert.Single(completedEvents);
            Assert.False(completedEvents[0].Canceled);
            Assert.Equal(DataGridColumnHeaderDragMode.Resize, completedEvents[0].DragMode);
            Assert.True(completedEvents[0].FinalWidth > completedEvents[0].OriginalWidth);
            // Drag state was already reset before ColumnHeaderDragCompleted ran (reentrancy safe)
            Assert.Equal(DataGridColumnHeaderDragMode.None, modeInsideCompleted);
            Assert.Null(draggingColInsideCompleted);
            Assert.Equal(DataGridColumnHeaderDragMode.None, grid.ColumnHeaderDragMode);
            Assert.Null(grid.DraggingColumn);

            // 2. Cancelable resize via ColumnHeaderDragStarted
            startedEvents.Clear();
            completedEvents.Clear();
            double widthBeforeCancel = col0.ActualWidth;
            bool cancelNext = true;
            EventHandler<DataGridColumnHeaderDragStartedEventArgs> cancelHandler = (_, e) =>
            {
                if (cancelNext)
                {
                    e.Cancel = true;
                }
            };
            grid.ColumnHeaderDragStarted += cancelHandler;

            var resizeStart2 = header0.TranslatePoint(new Point(header0.Bounds.Width - 2, header0.Bounds.Height / 2), window)!.Value;
            window.MouseDown(resizeStart2, MouseButton.Left);
            window.MouseMove(resizeStart2 + new Vector(25, 0), RawInputModifiers.LeftMouseButton);
            window.MouseUp(resizeStart2 + new Vector(25, 0), MouseButton.Left);
            Pump(window);

            grid.ColumnHeaderDragStarted -= cancelHandler;
            cancelNext = false;

            Assert.Single(startedEvents);
            Assert.Empty(completedEvents);
            Assert.Equal(widthBeforeCancel, col0.ActualWidth, precision: 3);
            Assert.Equal(DataGridColumnHeaderDragMode.None, grid.ColumnHeaderDragMode);
            Assert.Null(grid.DraggingColumn);

            // 3. Reorder drag + capture loss reports Canceled == true
            startedEvents.Clear();
            completedEvents.Clear();

            var reorderStart = header0.TranslatePoint(new Point(header0.Bounds.Width / 2, header0.Bounds.Height / 2), window)!.Value;
            window.MouseMove(reorderStart);
            window.MouseDown(reorderStart, MouseButton.Left);
            window.MouseMove(reorderStart + new Vector(40, 0), RawInputModifiers.LeftMouseButton);
            Pump(window);

            Assert.Single(startedEvents);
            Assert.Equal(DataGridColumnHeaderDragMode.Reorder, startedEvents[0].DragMode);
            Assert.Equal(DataGridColumnHeaderDragMode.Reorder, grid.ColumnHeaderDragMode);
            Assert.Same(col0, grid.DraggingColumn);

            // Simulate capture loss mid-drag
            header0.RaiseEvent(new PointerCaptureLostEventArgs(header0, new Pointer(1, PointerType.Mouse, true)));
            Pump(window);

            Assert.Single(completedEvents);
            Assert.True(completedEvents[0].Canceled);
            Assert.Equal(DataGridColumnHeaderDragMode.Reorder, completedEvents[0].DragMode);
            Assert.Equal(DataGridColumnHeaderDragMode.None, grid.ColumnHeaderDragMode);
            Assert.Null(grid.DraggingColumn);
        }
        finally
        {
            window.Close();
        }
    }
}
