// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Collections;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Avalonia.Controls.DataGridTests.Themes;

public class DataGridFluent2ThemeTests
{
    private sealed record RowItem(string Group, string Name, int Value);

    [AvaloniaTheory]
    [InlineData(DataGridTheme.Fluent2, false)]
    [InlineData(DataGridTheme.Fluent2, true)]
    [InlineData(DataGridTheme.Fluent2V2, false)]
    [InlineData(DataGridTheme.Fluent2V2, true)]
    [InlineData(DataGridTheme.Fluent2Flat, false)]
    [InlineData(DataGridTheme.Fluent2Flat, true)]
    public void Fluent2_Themes_Render_And_Resolve_Brushes_In_Light_And_Dark_Variants(
        DataGridTheme theme,
        bool isDark)
    {
        var items = new ObservableCollection<RowItem>
        {
            new("A", "Alpha", 10),
            new("A", "Beta", 20),
            new("B", "Gamma", 30)
        };
        var view = new DataGridCollectionView(items);
        view.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(RowItem.Group)));

        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            ItemsSource = view,
            RowDetailsVisibilityMode = DataGridRowDetailsVisibilityMode.VisibleWhenSelected,
            RowDetailsTemplate = new FuncDataTemplate<RowItem>((item, _) => new TextBlock { Text = item?.Name ?? string.Empty })
        };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding(nameof(RowItem.Name)) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Value", Binding = new Binding(nameof(RowItem.Value)) });

        var window = new Window
        {
            Width = 500,
            Height = 320,
            RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light
        };
        window.SetThemeStyles(theme);
        window.Content = grid;
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            grid.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var rows = grid.GetVisualDescendants().OfType<DataGridRow>().Where(r => r.IsVisible).ToList();
            Assert.Equal(3, rows.Count);

            var groupHeaders = grid.GetVisualDescendants().OfType<DataGridRowGroupHeader>().Where(g => g.IsVisible).ToList();
            Assert.Equal(2, groupHeaders.Count);

            var columnHeaders = grid.GetVisualDescendants()
                .OfType<DataGridColumnHeader>()
                .Where(h => h.OwningColumn != null && h.OwningColumn is not DataGridFillerColumn && h.IsVisible)
                .ToList();
            Assert.Equal(2, columnHeaders.Count);

            Assert.True(grid.TryFindResource("DataGridColumnHeaderBackgroundBrush", grid.ActualThemeVariant, out var headerBg));
            var headerBrush = Assert.IsAssignableFrom<ISolidColorBrush>(headerBg);
            Assert.True(headerBrush.Color.A > 0);

            Assert.True(grid.TryFindResource("DataGridGridLinesBrush", grid.ActualThemeVariant, out var gridLines));
            Assert.IsAssignableFrom<IBrush>(gridLines);

            Assert.True(grid.TryFindResource("DataGridDisabledVisualElementBackground", grid.ActualThemeVariant, out var disabledBg));
            Assert.IsAssignableFrom<IBrush>(disabledBg);

            if (theme == DataGridTheme.Fluent2V2 || theme == DataGridTheme.Fluent2Flat)
            {
                Assert.True(grid.UseLogicalScrollable);
            }

            if (theme == DataGridTheme.Fluent2Flat)
            {
                Assert.True(grid.TryFindResource("DataGridFlatTheme", grid.ActualThemeVariant, out var flatTheme));
                Assert.IsType<ControlTheme>(flatTheme);
            }
        }
        finally
        {
            window.Close();
        }
    }
}
