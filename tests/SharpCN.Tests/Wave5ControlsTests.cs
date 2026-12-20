using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Media;
using SharpCN.Controls;
using Xunit;

namespace SharpCN.Tests;

public class Wave5ControlsTests
{
    private static void RunOnSta(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(
                    new System.Windows.Threading.DispatcherSynchronizationContext(
                        System.Windows.Threading.Dispatcher.CurrentDispatcher));
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
            finally
            {
                System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(captured).Throw();
        }
    }

    [Fact]
    public void Kbd_SplitsShortcutTokensAndHandlesEmpty() => RunOnSta(() =>
    {
        var kbd = new Kbd { Keys = "Ctrl + Shift + P" };
        Assert.Equal(["Ctrl", "Shift", "P"], kbd.KeyTokens);

        kbd.Keys = string.Empty;
        Assert.Empty(kbd.KeyTokens);
    });

    [Fact]
    public void LoadingOverlay_TracksIsLoadingAndMessage() => RunOnSta(() =>
    {
        var overlay = new LoadingOverlay { Message = "Loading..." };
        Assert.False(overlay.IsLoading);

        overlay.IsLoading = true;
        Assert.True(overlay.IsLoading);
        Assert.Equal("Loading...", overlay.Message);
    });

    [Fact]
    public void Combobox_ChipModeCapsVisibleChipsAndSupportsRemoveAndClear() => RunOnSta(() =>
    {
        var cb = new Combobox
        {
            SelectionMode = ComboboxSelectionMode.Multiple,
            ShowChips = true,
            MaxVisibleChips = 2,
            AllowClear = true
        };

        var i1 = new ComboboxItem { Content = "Alpha", Value = "a" };
        var i2 = new ComboboxItem { Content = "Beta", Value = "b" };
        var i3 = new ComboboxItem { Content = "Gamma", Value = "c" };
        cb.Items.Add(i1);
        cb.Items.Add(i2);
        cb.Items.Add(i3);

        cb.SelectItem(i1);
        cb.SelectItem(i2);
        cb.SelectItem(i3);

        Assert.True(cb.ShowChipStrip);
        Assert.False(cb.ShowPlainDisplayText);
        Assert.True(cb.ShowClearButton);
        Assert.Equal(2, cb.VisibleSelectedItems.Count);
        Assert.Equal("Alpha", cb.VisibleSelectedItems[0].Label);
        Assert.Same(i1, cb.VisibleSelectedItems[0].Item);
        Assert.Equal(3, cb.Items.Count);
        Assert.Equal(1, cb.OverflowChipCount);
        Assert.True(cb.HasOverflowChips);

        cb.RemoveChipCommand.Execute(cb.VisibleSelectedItems[0]);
        Assert.False(i1.IsSelected);
        Assert.Equal(2, cb.VisibleSelectedItems.Count);
        Assert.Equal("Beta", cb.VisibleSelectedItems[0].Label);
        Assert.Equal(0, cb.OverflowChipCount);
        Assert.False(cb.HasOverflowChips);

        cb.ClearSelection();
        Assert.Empty(cb.VisibleSelectedItems);
        Assert.False(cb.ShowChipStrip);
        Assert.False(cb.ShowClearButton);
    });

    [Fact]
    public void Combobox_AutoResponsiveChipsAdaptsToControlWidth() => RunOnSta(() =>
    {
        var cb = new Combobox
        {
            SelectionMode = ComboboxSelectionMode.Multiple,
            ShowChips = true,
            AllowClear = true
        };

        Assert.Equal(0, cb.MaxVisibleChips);

        var items = new[]
        {
            new ComboboxItem { Content = "High DPI", Value = "dpi" },
            new ComboboxItem { Content = "GPU Motion", Value = "gpu" },
            new ComboboxItem { Content = "Zero Deps", Value = "zero" },
            new ComboboxItem { Content = "Live Themes", Value = "themes" }
        };
        foreach (var item in items)
        {
            cb.Items.Add(item);
            cb.SelectItem(item);
        }

        // Headless/unmeasured fallback shows all selected items when MaxVisibleChips == 0.
        Assert.Equal(4, cb.VisibleSelectedItems.Count);
        Assert.Equal(0, cb.OverflowChipCount);

        // Narrow width collapses trailing chips into +N.
        cb.Measure(new Size(220, 40));
        cb.Arrange(new Rect(0, 0, 220, 40));
        cb.UpdateLayout();
        Assert.InRange(cb.VisibleSelectedItems.Count, 1, 2);
        Assert.Equal(4 - cb.VisibleSelectedItems.Count, cb.OverflowChipCount);

        // Wider width reveals more/all chips automatically.
        cb.Measure(new Size(600, 40));
        cb.Arrange(new Rect(0, 0, 600, 40));
        cb.UpdateLayout();
        Assert.Equal(4, cb.VisibleSelectedItems.Count);
        Assert.Equal(0, cb.OverflowChipCount);
    });

    [Fact]
    public void PathPicker_ValidatesExistenceForFoldersAndFiles() => RunOnSta(() =>
    {
        var picker = new PathPicker
        {
            Mode = PathPickerMode.OpenFolder,
            ValidateExistence = true
        };

        picker.Path = Path.GetTempPath();
        Assert.True(picker.IsPathValid);
        Assert.False(picker.HasValidationError);
        Assert.True(picker.ShowClearButton);

        picker.Path = Path.Combine(Path.GetTempPath(), "nonexistent_sharpcn_dir_99999");
        Assert.False(picker.IsPathValid);
        Assert.True(picker.HasValidationError);

        picker.Path = string.Empty;
        Assert.True(picker.IsPathValid);
        Assert.False(picker.HasValidationError);
        Assert.False(picker.ShowClearButton);
    });

    [Fact]
    public void LogViewer_FiltersIncrementallyByLevelAndSearchText() => RunOnSta(() =>
    {
        var logs = new ObservableCollection<LogEntry>
        {
            new(LogLevel.Info, "Server started", "Net"),
            new(LogLevel.Warning, "Slow query detected", "DB"),
            new(LogLevel.Error, "Connection refused", "Net")
        };

        var viewer = new LogViewer { ItemsSource = logs };
        Assert.Equal(3, viewer.TotalCount);
        Assert.Equal(3, viewer.FilteredCount);
        Assert.Equal(1, viewer.WarningCount);
        Assert.Equal(1, viewer.ErrorCount);

        viewer.MinimumLevel = LogLevel.Warning;
        Assert.Equal(2, viewer.FilteredCount);

        viewer.SearchText = "refused";
        Assert.Equal(1, viewer.FilteredCount);

        // Incremental add while filtered
        logs.Add(new LogEntry(LogLevel.Error, "Socket refused again", "Net"));
        Assert.Equal(4, viewer.TotalCount);
        Assert.Equal(2, viewer.ErrorCount);
        Assert.Equal(2, viewer.FilteredCount);
    });

    private sealed class TestBarChart : BarChart
    {
        public void Render(DrawingContext dc, Size size) => RenderChart(dc, size);
    }

    private sealed class TestLineChart : LineChart
    {
        public void Render(DrawingContext dc, Size size) => RenderChart(dc, size);
    }

    private sealed class TestDonutChart : DonutChart
    {
        public void Render(DrawingContext dc, Size size) => RenderChart(dc, size);
    }

    [Fact]
    public void Charts_BuildLegendsAndRenderWithoutErrors() => RunOnSta(() =>
    {
        var bar = new TestBarChart
        {
            Points =
            [
                new ChartDataPoint("Q1", 100),
                new ChartDataPoint("Q2", 250)
            ]
        };

        var line = new TestLineChart
        {
            Series =
            [
                new ChartSeries("Latency",
                [
                    new ChartDataPoint("00:00", 12),
                    new ChartDataPoint("01:00", 18)
                ])
            ]
        };

        var donut = new TestDonutChart
        {
            Points =
            [
                new ChartDataPoint("Passed", 96),
                new ChartDataPoint("Skipped", 4)
            ]
        };

        var visual = new DrawingVisual();
        using (DrawingContext dc = visual.RenderOpen())
        {
            bar.Render(dc, new Size(320, 200));
            line.Render(dc, new Size(320, 200));
            donut.Render(dc, new Size(240, 200));
        }

        Assert.Equal(2, bar.LegendItems.Count);
        Assert.Single(line.LegendItems);
        Assert.Equal(2, donut.LegendItems.Count);
    });

    [Fact]
    public void OverlayHost_KeyTogglesDuplicateOverlayAndPreventsSameContentStacking() => RunOnSta(() =>
    {
        var host = new SharpCN.Primitives.OverlayHost();
        var e1 = new SharpCN.Primitives.OverlayEntry("Panel A") { Key = "theme-drawer", AnimationStyle = SharpCN.Primitives.OverlayAnimationStyle.None };
        _ = host.ShowAsync(e1);
        Assert.Equal(1, host.ActiveOverlayCount);

        // Opening another entry with the same Key toggles (closes) the active entry instead of stacking.
        var e2 = new SharpCN.Primitives.OverlayEntry("Panel B") { Key = "theme-drawer", AnimationStyle = SharpCN.Primitives.OverlayAnimationStyle.None };
        _ = host.ShowAsync(e2);
        Assert.Equal(0, host.ActiveOverlayCount);
        Assert.True(e1.ClosedTask.IsCompleted);
        Assert.True(e2.ClosedTask.IsCompleted);

        // Opening the exact same content reference twice does not stack duplicates.
        var sharedContent = new object();
        var e3 = new SharpCN.Primitives.OverlayEntry(sharedContent) { AnimationStyle = SharpCN.Primitives.OverlayAnimationStyle.None };
        var e4 = new SharpCN.Primitives.OverlayEntry(sharedContent) { AnimationStyle = SharpCN.Primitives.OverlayAnimationStyle.None };
        _ = host.ShowAsync(e3);
        _ = host.ShowAsync(e4);
        Assert.Equal(1, host.ActiveOverlayCount);
    });

    [Fact]
    public void ItemsControls_GenerateTypedContainersForDataItems() => RunOnSta(() =>
    {
        var select = new TestSelect();
        Assert.IsType<SelectItem>(select.CreateContainer());
        Assert.False(select.CheckOwnContainer("Default"));
        Assert.True(select.CheckOwnContainer(new SelectItem { Content = "Default" }));

        var combobox = new TestCombobox();
        Assert.IsType<ComboboxItem>(combobox.CreateContainer());
        Assert.False(combobox.CheckOwnContainer("Alpha"));

        var radioGroup = new TestRadioGroup();
        Assert.IsType<RadioGroupItem>(radioGroup.CreateContainer());
        Assert.False(radioGroup.CheckOwnContainer("Opt1"));

        var toggleGroup = new TestToggleGroup();
        Assert.IsType<ToggleGroupItem>(toggleGroup.CreateContainer());
        Assert.False(toggleGroup.CheckOwnContainer("Bold"));

        var accordion = new TestAccordion();
        Assert.IsType<AccordionItem>(accordion.CreateContainer());
        Assert.False(accordion.CheckOwnContainer("Section 1"));

        var breadcrumb = new TestBreadcrumb();
        Assert.IsType<BreadcrumbItem>(breadcrumb.CreateContainer());
        Assert.False(breadcrumb.CheckOwnContainer("Home"));

        var sidebar = new TestSidebar();
        Assert.IsType<SidebarMenuItem>(sidebar.CreateContainer());
        Assert.False(sidebar.CheckOwnContainer("Dashboard"));
    });

    [Fact]
    public void TransitionContentControl_DefaultsAndRapidContentSwitchingAreSafe() => RunOnSta(() =>
    {
        var host = new TransitionContentControl();
        Assert.Equal(ContentTransitionKind.SlideUp, host.Transition);
        Assert.Equal(12.0, host.SlideDistance);
        Assert.True(host.ResetScrollOnTransition);
        Assert.False(host.AnimateOnFirstLoad);

        host.Content = new System.Windows.Controls.TextBlock { Text = "Page 1" };
        host.Content = new System.Windows.Controls.TextBlock { Text = "Page 2" };
        host.Transition = ContentTransitionKind.None;
        host.Content = new System.Windows.Controls.TextBlock { Text = "Page 3" };
        host.Content = null;

        Assert.Null(host.Content);
    });

    [Fact]
    public void TransitionContentControl_AppliesAllTransitionKindsWithoutError() => RunOnSta(() =>
    {
        var host = new TransitionContentControl { AnimateOnFirstLoad = true };
        foreach (ContentTransitionKind kind in Enum.GetValues<ContentTransitionKind>())
        {
            host.Transition = kind;
            host.Content = new System.Windows.Controls.Border { Tag = kind };
        }

        Assert.IsType<System.Windows.Controls.Border>(host.Content);
    });

    [Fact]
    public void SidebarMenuItem_PreservesOneWayBindingAndSupportsCustomIconAndBadgeVariant() => RunOnSta(() =>
    {
        var vm = new ActiveVm { IsFirstActive = true };
        var sidebar = new Sidebar();
        var item1 = new SidebarMenuItem { Label = "First", BadgeText = "3", BadgeVariant = BadgeVariant.Destructive };
        var item2 = new SidebarMenuItem { Label = "Second", Icon = new System.Windows.Controls.TextBlock { Text = "*" } };

        item1.SetBinding(SidebarMenuItem.IsActiveProperty, new System.Windows.Data.Binding(nameof(ActiveVm.IsFirstActive))
        {
            Source = vm,
            Mode = System.Windows.Data.BindingMode.OneWay
        });

        sidebar.Items.Add(item1);
        sidebar.Items.Add(item2);

        sidebar.SetActiveItem(item2);
        Assert.False(item1.IsActive);
        Assert.True(item2.IsActive);

        // OneWay binding must still be intact after SetActiveItem used SetCurrentValue.
        Assert.NotNull(System.Windows.Data.BindingOperations.GetBindingExpression(item1, SidebarMenuItem.IsActiveProperty));
        Assert.NotNull(item2.Icon);
        Assert.Equal(BadgeVariant.Destructive, item1.BadgeVariant);
    });

    [Fact]
    public void Icons_IncludeLockAndLockOpenInCoreAndLucide() => RunOnSta(() =>
    {
        Geometry? coreLock = SharpCN.Icons.SharpIconData.GetGeometry(SharpCN.Icons.SharpIconKind.Lock);
        Geometry? coreLockOpen = SharpCN.Icons.SharpIconData.GetGeometry(SharpCN.Icons.SharpIconKind.LockOpen);
        Assert.NotNull(coreLock);
        Assert.False(coreLock!.IsEmpty());
        Assert.NotNull(coreLockOpen);
        Assert.False(coreLockOpen!.IsEmpty());

        Geometry? lucideLock = SharpCN.Icons.LucideIconData.GetGeometry(SharpCN.Icons.LucideIconKind.Lock);
        Geometry? lucideLockOpen = SharpCN.Icons.LucideIconData.GetGeometry(SharpCN.Icons.LucideIconKind.LockOpen);
        Assert.NotNull(lucideLock);
        Assert.False(lucideLock!.IsEmpty());
        Assert.NotNull(lucideLockOpen);
        Assert.False(lucideLockOpen!.IsEmpty());
    });

    [Fact]
    public void ThemeManager_ApplyBatchesMultipleChangesIntoSingleEvent() => RunOnSta(() =>
    {
        int raised = 0;
        void Handler(object? s, SharpCN.Theming.ThemeChangedEventArgs e) => raised++;

        SharpCN.Theming.ThemeManager.ThemeChanged += Handler;
        try
        {
            SharpCN.Theming.ThemeManager.Apply(
                mode: SharpCN.Theming.SharpThemeMode.Dark,
                baseColor: SharpCN.Theming.BaseColorPreset.Slate,
                accentColor: SharpCN.Theming.AccentColorPreset.Blue,
                radius: 8.0,
                density: SharpCN.Theming.SharpDensity.Compact);

            Assert.Equal(1, raised);
            Assert.Equal(SharpCN.Theming.SharpThemeMode.Dark, SharpCN.Theming.ThemeManager.Mode);
            Assert.Equal(SharpCN.Theming.BaseColorPreset.Slate, SharpCN.Theming.ThemeManager.BaseColor);
            Assert.Equal(SharpCN.Theming.AccentColorPreset.Blue, SharpCN.Theming.ThemeManager.AccentColor);
            Assert.Equal(8.0, SharpCN.Theming.ThemeManager.Radius);
            Assert.Equal(SharpCN.Theming.SharpDensity.Compact, SharpCN.Theming.ThemeManager.Density);
        }
        finally
        {
            SharpCN.Theming.ThemeManager.ThemeChanged -= Handler;
            SharpCN.Theming.ThemeManager.Apply(
                mode: SharpCN.Theming.SharpThemeMode.Light,
                baseColor: SharpCN.Theming.BaseColorPreset.Neutral,
                accentColor: SharpCN.Theming.AccentColorPreset.Default,
                radius: 10.0,
                density: SharpCN.Theming.SharpDensity.Default);
        }
    });

    private sealed class ActiveVm
    {
        public bool IsFirstActive { get; set; }
    }

    private sealed class TestSelect : Select
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
        public bool CheckOwnContainer(object item) => IsItemItsOwnContainerOverride(item);
    }

    private sealed class TestCombobox : Combobox
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
        public bool CheckOwnContainer(object item) => IsItemItsOwnContainerOverride(item);
    }

    private sealed class TestRadioGroup : RadioGroup
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
        public bool CheckOwnContainer(object item) => IsItemItsOwnContainerOverride(item);
    }

    private sealed class TestToggleGroup : ToggleGroup
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
        public bool CheckOwnContainer(object item) => IsItemItsOwnContainerOverride(item);
    }

    private sealed class TestAccordion : Accordion
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
        public bool CheckOwnContainer(object item) => IsItemItsOwnContainerOverride(item);
    }

    private sealed class TestBreadcrumb : Breadcrumb
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
        public bool CheckOwnContainer(object item) => IsItemItsOwnContainerOverride(item);
    }

    private sealed class TestSidebar : Sidebar
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
        public bool CheckOwnContainer(object item) => IsItemItsOwnContainerOverride(item);
    }
}
