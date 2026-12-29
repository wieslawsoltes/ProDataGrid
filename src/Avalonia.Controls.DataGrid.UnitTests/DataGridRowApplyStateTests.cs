// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Xunit;

namespace Avalonia.Controls.DataGridTests;

public class DataGridRowApplyStateTests
{
    [AvaloniaFact]
    public void ApplyState_Does_Not_Change_Grid_Selection()
    {
        var (grid, root, row) = CreateGridWithStaleRow();
        try
        {
            var selectionChanges = 0;
            grid.SelectionChanged += (_, _) => selectionChanges++;

            row.ApplyState();

            Assert.False(row.IsSelected);
            Assert.Equal(0, selectionChanges);
        }
        finally
        {
            root.Close();
        }
    }

    [AvaloniaFact]
    public void RefreshPointerOverRowStates_Does_Not_Throw_When_Rows_Are_Added()
    {
        var (grid, root, row) = CreateGridWithStaleRow();
        try
        {
            var presenter = grid.GetVisualDescendants().OfType<Primitives.DataGridRowsPresenter>().Single();
            var added = false;
            row.PropertyChanged += (_, e) =>
            {
                if (e.Property == DataGridRow.IsSelectedProperty)
                {
                    presenter.Children.Add(new DataGridRow());
                    added = true;
                }
            };

            var method = typeof(DataGrid).GetMethod("RefreshPointerOverRowStates", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("DataGrid.RefreshPointerOverRowStates was not found.");
            var exception = Record.Exception(() => method.Invoke(grid, null));

            Assert.True(added);
            Assert.Null(exception);
        }
        finally
        {
            root.Close();
        }
    }

    [AvaloniaFact]
    public void IsSelected_Set_By_Handler_During_ApplyState_Updates_Grid()
    {
        var (grid, root, row) = CreateGrid();
        try
        {
            row.SetSelectedStateFromGrid(true);
            row.PropertyChanged += (_, e) =>
            {
                if (e.Property == DataGridRow.IsSelectedProperty && !row.IsSelected)
                {
                    row.IsSelected = true;
                }
            };

            row.ApplyState();

            Assert.True(row.IsSelected);
            Assert.True(grid.GetRowSelection(row.Slot));
        }
        finally
        {
            root.Close();
        }
    }

    // While the grid synchronizes its selection model (e.g. on a source reset) the model
    // is updated before the selected slots, so a displayed row can be out of date.
    private static (DataGrid Grid, Window Root, DataGridRow Row) CreateGridWithStaleRow()
    {
        var (grid, root, row) = CreateGrid();
        grid.SelectedIndex = 0;
        Assert.True(row.IsSelected);

        var previous = grid.PushSelectionSync();
        grid.Selection.Deselect(0);
        grid.PopSelectionSync(previous);

        Assert.True(row.IsSelected);
        Assert.False(grid.GetRowSelection(row.Slot));
        return (grid, root, row);
    }

    private static (DataGrid Grid, Window Root, DataGridRow Row) CreateGrid()
    {
        var root = new Window { Width = 300, Height = 200 };
        root.SetThemeStyles();

        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            SelectionMode = DataGridSelectionMode.Extended,
            ItemsSource = new ObservableCollection<string> { "A", "B", "C" }
        };
        grid.ColumnsInternal.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding(".") });

        root.Content = grid;
        root.Show();
        grid.UpdateLayout();

        var row = grid.GetVisualDescendants().OfType<DataGridRow>().Single(x => x.Index == 0);
        return (grid, root, row);
    }
}
