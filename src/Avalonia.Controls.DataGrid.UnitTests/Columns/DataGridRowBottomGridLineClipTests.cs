// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using System.Linq;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Avalonia.Controls.DataGridTests.Columns;

/// <summary>
/// The bottom grid line of a row is clipped to the part right of the horizontal offset. A visual is not
/// re-rendered when the geometry it is clipped by changes in place, so the row must give the line a new
/// geometry for every new clip: a geometry once rendered is never mutated. Otherwise the line keeps the
/// clip of its last repaint (for example a column auto-sized while the grid was scrolled) and loses its
/// left part after the grid is scrolled back.
/// </summary>
public class DataGridRowBottomGridLineClipTests
{
    private sealed record RowItem(string A, string B, string C, string D);

    [AvaloniaTheory]
    [InlineData(DataGridTheme.Fluent)]
    [InlineData(DataGridTheme.FluentV2)]
    [InlineData(DataGridTheme.Simple)]
    public void Scrolling_Back_Gives_Bottom_Grid_Line_A_New_Clip_And_Keeps_The_Rendered_One(DataGridTheme theme)
    {
        var items = Enumerable.Range(0, 5)
            .Select(i => new RowItem($"A{i}", $"B{i}", $"C{i}", $"D{i}"))
            .ToList();

        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            GridLinesVisibility = DataGridGridLinesVisibility.All,
            HorizontalGridLinesBrush = Brushes.Gray,
            ItemsSource = items,
        };
        foreach (var name in new[] { "A", "B", "C", "D" })
        {
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = name,
                Width = new DataGridLength(200),
                Binding = new Binding(name),
            });
        }

        var window = new Window { Width = 400, Height = 280 };
        window.SetThemeStyles(theme);
        window.Content = grid;
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            grid.UpdateLayout();

            var row = grid.GetVisualDescendants().OfType<DataGridRow>().First(r => r.Index == 1);
            var line = row.GetVisualDescendants().OfType<Rectangle>().Single(r => r.Name == "PART_BottomGridLine");

            grid.UpdateHorizontalOffset(300);
            Dispatcher.UIThread.RunJobs();
            grid.UpdateLayout();

            double scrolledOffset = grid.HorizontalOffset;
            Assert.True(scrolledOffset > 0);
            var scrolledClip = Assert.IsType<RectangleGeometry>(line.Clip);
            Assert.Equal(scrolledOffset, scrolledClip.Rect.X);

            grid.UpdateHorizontalOffset(0);
            Dispatcher.UIThread.RunJobs();
            grid.UpdateLayout();

            Assert.Equal(0, grid.HorizontalOffset);
            var backClip = Assert.IsType<RectangleGeometry>(line.Clip);
            Assert.Equal(0, backClip.Rect.X);
            Assert.NotSame(scrolledClip, backClip);
            // The geometry the line was rendered with is left as it was rendered.
            Assert.Equal(scrolledOffset, scrolledClip.Rect.X);
        }
        finally
        {
            window.Close();
        }
    }
}
