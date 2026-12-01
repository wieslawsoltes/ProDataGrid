// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Avalonia.Controls.DataGridTests.Columns;

public class DataGridUnfrozenRowHorizontalScrollTests
{
    private sealed record RowItem(string A, string B, string C, string D, string E, string F);

    [AvaloniaTheory]
    [InlineData("DataGridOptimizedFeatureUnfrozenRowTheme", DataGridTheme.FluentV2, true)]
    [InlineData("DataGridOptimizedFeatureUnfrozenRowTheme", DataGridTheme.FluentV2, false)]
    [InlineData("DataGridOptimizedFeatureUnfrozenRowTheme", DataGridTheme.SimpleV2, true)]
    [InlineData("DataGridOptimizedUnfrozenRowTheme", DataGridTheme.FluentV2, true)]
    [InlineData("DataGridOptimizedFeatureRowTheme", DataGridTheme.FluentV2, true)]
    public void Horizontal_Scroll_Keeps_Cells_Aligned_With_Headers(
        string rowThemeKey,
        DataGridTheme theme,
        bool useLightweightFiller)
    {
        var items = Enumerable.Range(0, 10)
            .Select(i => new RowItem($"A{i}", $"B{i}", $"C{i}", $"D{i}", $"E{i}", $"F{i}"))
            .ToList();

        var grid = new DataGrid
        {
            Width = 360,
            Height = 240,
            AutoGenerateColumns = false,
            UseLogicalScrollable = true,
            UseLightweightFiller = useLightweightFiller,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            ItemsSource = items,
        };

        var columns = new[]
        {
            new DataGridTextColumn { Header = "A", Width = new DataGridLength(160), Binding = new Binding(nameof(RowItem.A)) },
            new DataGridTextColumn { Header = "B", Width = new DataGridLength(160), Binding = new Binding(nameof(RowItem.B)) },
            new DataGridTextColumn { Header = "C", Width = new DataGridLength(160), Binding = new Binding(nameof(RowItem.C)) },
            new DataGridTextColumn { Header = "D", Width = new DataGridLength(160), Binding = new Binding(nameof(RowItem.D)) },
            new DataGridTextColumn { Header = "E", Width = new DataGridLength(160), Binding = new Binding(nameof(RowItem.E)) },
            new DataGridTextColumn { Header = "F", Width = new DataGridLength(160), Binding = new Binding(nameof(RowItem.F)) },
        };

        foreach (var col in columns)
        {
            grid.Columns.Add(col);
        }

        var window = new Window { Width = 400, Height = 280 };
        window.SetThemeStyles(theme);
        window.Content = grid;
        try
        {
            Assert.True(grid.TryFindResource(rowThemeKey, out object? rowTheme));
            grid.RowTheme = Assert.IsType<ControlTheme>(rowTheme);

            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            grid.UpdateLayout();

            var scrollViewer = grid.GetVisualDescendants().OfType<ScrollViewer>().First();
            scrollViewer.Offset = new Vector(270, 0);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            grid.UpdateLayout();

            Assert.True(grid.HorizontalOffset >= 269, $"Expected HorizontalOffset near 270, got {grid.HorizontalOffset}.");

            var row = Assert.IsType<DataGridRow>(grid.GetRowFromItem(items[0]));
            var headersByColumn = grid.GetVisualDescendants()
                .OfType<DataGridColumnHeader>()
                .Where(h => h.OwningColumn != null && h.IsVisible)
                .ToDictionary(h => h.OwningColumn!);

            int verified = 0;
            foreach (var col in columns)
            {
                var cell = row.Cells[col.Index];
                if (!cell.IsVisible || !headersByColumn.TryGetValue(col, out var header))
                {
                    continue;
                }

                var headerOrigin = header.TranslatePoint(default, grid);
                var cellOrigin = cell.TranslatePoint(default, grid);
                Assert.NotNull(headerOrigin);
                Assert.NotNull(cellOrigin);
                Assert.True(
                    Math.Abs(headerOrigin!.Value.X - cellOrigin!.Value.X) <= 1.0,
                    $"Column {col.Header} misaligned for {rowThemeKey}: header X={headerOrigin.Value.X}, cell X={cellOrigin.Value.X}, HorizontalOffset={grid.HorizontalOffset}");
                verified++;
            }

            Assert.True(verified >= 2, $"Expected at least 2 visible aligned columns, verified {verified}.");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Horizontal_Scroll_With_Frozen_Column_Still_Aligns_And_Clips_Standard_Theme()
    {
        var items = Enumerable.Range(0, 10)
            .Select(i => new RowItem($"A{i}", $"B{i}", $"C{i}", $"D{i}", $"E{i}", $"F{i}"))
            .ToList();

        var grid = new DataGrid
        {
            Width = 360,
            Height = 240,
            AutoGenerateColumns = false,
            UseLogicalScrollable = true,
            FrozenColumnCount = 1,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            ItemsSource = items,
        };

        var columns = new[]
        {
            new DataGridTextColumn { Header = "A", Width = new DataGridLength(120), Binding = new Binding(nameof(RowItem.A)) },
            new DataGridTextColumn { Header = "B", Width = new DataGridLength(160), Binding = new Binding(nameof(RowItem.B)) },
            new DataGridTextColumn { Header = "C", Width = new DataGridLength(160), Binding = new Binding(nameof(RowItem.C)) },
            new DataGridTextColumn { Header = "D", Width = new DataGridLength(160), Binding = new Binding(nameof(RowItem.D)) },
        };

        foreach (var col in columns)
        {
            grid.Columns.Add(col);
        }

        var window = new Window { Width = 400, Height = 280 };
        window.SetThemeStyles(DataGridTheme.FluentV2);
        window.Content = grid;
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var scrollViewer = grid.GetVisualDescendants().OfType<ScrollViewer>().First();
            scrollViewer.Offset = new Vector(150, 0);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            grid.UpdateLayout();

            Assert.True(grid.HorizontalOffset >= 149, $"Expected HorizontalOffset near 150, got {grid.HorizontalOffset}.");

            var row = Assert.IsType<DataGridRow>(grid.GetRowFromItem(items[0]));
            var headersByColumn = grid.GetVisualDescendants()
                .OfType<DataGridColumnHeader>()
                .Where(h => h.OwningColumn != null && h.IsVisible)
                .ToDictionary(h => h.OwningColumn!);

            foreach (var col in columns)
            {
                var cell = row.Cells[col.Index];
                if (!cell.IsVisible || !headersByColumn.TryGetValue(col, out var header))
                {
                    continue;
                }

                var headerOrigin = header.TranslatePoint(default, grid);
                var cellOrigin = cell.TranslatePoint(default, grid);
                Assert.NotNull(headerOrigin);
                Assert.NotNull(cellOrigin);
                Assert.True(
                    Math.Abs(headerOrigin!.Value.X - cellOrigin!.Value.X) <= 1.0,
                    $"Column {col.Header} misaligned with frozen column: header X={headerOrigin.Value.X}, cell X={cellOrigin.Value.X}");
            }
        }
        finally
        {
            window.Close();
        }
    }
}
