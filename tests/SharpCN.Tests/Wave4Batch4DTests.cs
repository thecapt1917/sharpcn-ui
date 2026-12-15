using System.Windows;
using SharpCN.Icons;
using SharpCN.Theming;

namespace SharpCN.Tests;

public class Wave4Batch4DTests
{
    private static void RunInSta(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            throw new AggregateException(captured);
        }
    }

    [Fact]
    public void ComputeDensity_ReturnsExpectedMetricsForDefaultAndCompact()
    {
        DensityMetrics def = ThemeManager.ComputeDensity(SharpDensity.Default);
        DensityMetrics compact = ThemeManager.ComputeDensity(SharpDensity.Compact);

        Assert.Equal(36.0, def.ControlHeight);
        Assert.Equal(32.0, def.ControlHeightSm);
        Assert.Equal(40.0, def.ControlHeightLg);
        Assert.Equal(40.0, def.RowHeight);

        Assert.Equal(28.0, compact.ControlHeight);
        Assert.Equal(24.0, compact.ControlHeightSm);
        Assert.Equal(32.0, compact.ControlHeightLg);
        Assert.Equal(30.0, compact.RowHeight);
        Assert.True(compact.ControlHeight < def.ControlHeight);
        Assert.True(compact.ItemPadding.Top < def.ItemPadding.Top);
        Assert.True(compact.CardPadding.Left < def.CardPadding.Left);
    }

    [Fact]
    public void ThemeManager_SetDensity_UpdatesRegisteredDictionaryAndRaisesEvent()
    {
        RunInSta(() =>
        {
            SharpDensity? observed = null;
            void Handler(object? sender, ThemeChangedEventArgs e) => observed = e.Density;
            ThemeManager.ThemeChanged += Handler;
            try
            {
                ThemeManager.SetDensity(SharpDensity.Default);
                Assert.Equal(SharpDensity.Default, ThemeManager.Density);
                Assert.Equal(SharpDensity.Default, observed);

                ThemeManager.SetDensity(SharpDensity.Compact);
                Assert.Equal(SharpDensity.Compact, ThemeManager.Density);
                Assert.Equal(SharpDensity.Compact, observed);

                ThemeManager.SetDensity(SharpDensity.Default);
                Assert.Equal(SharpDensity.Default, ThemeManager.Density);
                Assert.Equal(SharpDensity.Default, observed);
            }
            finally
            {
                ThemeManager.ThemeChanged -= Handler;
            }
        });
    }

    [Fact]
    public void LucideIconData_AllKindsParseToFrozenNonEmptyGeometries()
    {
        Assert.True(LucideIconData.AllKinds.Count >= 100);
        Assert.Null(LucideIconData.GetGeometry(LucideIconKind.None));

        foreach (LucideIconKind kind in LucideIconData.AllKinds)
        {
            var geo = LucideIconData.GetGeometry(kind);
            Assert.NotNull(geo);
            Assert.True(geo!.IsFrozen, $"Geometry for {kind} should be frozen.");
            Assert.False(geo.IsEmpty(), $"Geometry for {kind} should not be empty.");
        }
    }

    [Fact]
    public void LucideIcon_UpdatesGeometryDataWhenKindChanges()
    {
        RunInSta(() =>
        {
            _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
            var generic = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/SharpCN.Icons;component/Themes/Generic.xaml", UriKind.Absolute)
            };

            var icon = new LucideIcon { Kind = LucideIconKind.GitBranch, Size = 20 };
            icon.Style = (Style)generic[typeof(LucideIcon)];
            icon.ApplyTemplate();

            Assert.NotNull(icon.GeometryData);
            Assert.True(icon.GeometryData!.IsFrozen);
            Assert.Equal(20.0, icon.Size);

            icon.Kind = LucideIconKind.Database;
            Assert.Same(LucideIconData.GetGeometry(LucideIconKind.Database), icon.GeometryData);

            icon.Kind = LucideIconKind.None;
            Assert.Null(icon.GeometryData);
        });
    }
}
