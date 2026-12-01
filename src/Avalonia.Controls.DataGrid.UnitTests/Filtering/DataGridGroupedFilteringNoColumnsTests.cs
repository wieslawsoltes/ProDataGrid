// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using System.Collections.ObjectModel;
using Avalonia.Collections;
using Avalonia.Controls.DataGridFiltering;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Xunit;

namespace Avalonia.Controls.DataGridTests.Filtering;

public class DataGridGroupedFilteringNoColumnsTests
{
    private sealed record Row(string Group, string Name);

    [AvaloniaFact]
    public void Setting_FilteringModel_On_Grouped_Grid_Before_Columns_Does_Not_Throw()
    {
        var rows = new ObservableCollection<Row>
        {
            new("A", "a1"),
            new("A", "a2"),
            new("B", "b1")
        };
        var view = new DataGridCollectionView(rows);
        view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(Row.Group)));

        var filtering = new FilteringModel();
        filtering.SetOrUpdate(new FilteringDescriptor(
            columnId: "search",
            @operator: FilteringOperator.Custom,
            value: "a",
            predicate: static o => ((Row)o!).Name.StartsWith('a')));

        var grid = new DataGrid { AutoGenerateColumns = false };
        grid.ItemsSource = view;

        var exception = Record.Exception(() => grid.FilteringModel = filtering);
        Assert.Null(exception);
        Assert.Null(grid.CurrentColumn);

        var nameColumn = new DataGridTextColumn
        {
            Header = "Name",
            Binding = new Binding(nameof(Row.Name))
        };
        grid.Columns.Add(nameColumn);

        var window = new Window { Width = 400, Height = 300, Content = grid };
        window.SetThemeStyles();
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Equal(2, view.Count);
            Assert.Same(nameColumn, grid.CurrentColumn);
            Assert.True(grid.ColumnsInternal.RowGroupSpacerColumn.IsRepresented);
        }
        finally
        {
            window.Close();
        }
    }
}
