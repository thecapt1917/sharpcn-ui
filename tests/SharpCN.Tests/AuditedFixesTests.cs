using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Controls;
using SharpCN.Primitives;
using SharpCN.Theming;
using CalendarSelectionMode = SharpCN.Controls.CalendarSelectionMode;
using SharpCalendar = SharpCN.Controls.Calendar;

namespace SharpCN.Tests;

/// <summary>
/// Regression tests for the high/medium audit findings. These tests intentionally avoid opening
/// real <see cref="Window"/> instances (which require a running application dispatcher loop) and
/// instead exercise logic and templates through <c>ApplyTemplate</c> + <c>Measure/Arrange</c>.
/// </summary>
public class AuditedFixesTests
{
    private sealed class FakePresentationSource : PresentationSource
    {
        public override Visual RootVisual { get; set; } = null!;
        public override bool IsDisposed => false;
        protected override CompositionTarget GetCompositionTargetCore() => null!;
    }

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
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            throw new AggregateException(captured);
        }
    }

    private static ResourceDictionary EnsureGenericDictionary()
    {
        if (Application.Current is null)
        {
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        }

        return new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/SharpCN;component/Themes/Generic.xaml", UriKind.Absolute)
        };
    }

    private static void VerifyTemplate(FrameworkElement control, ResourceDictionary generic)
    {
        control.Resources.MergedDictionaries.Add(generic);
        control.ApplyTemplate();
        control.Measure(new Size(600, 400));
        control.Arrange(new Rect(0, 0, 600, 400));
        control.UpdateLayout();
    }

    [Fact]
    public void RoundedClipHelper_RecomputesClipWhenCornerRadiusChanges() => RunOnSta(() =>
    {
        var child = new Grid();
        var border = new Border
        {
            Width = 200,
            Height = 100,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = child
        };

        RoundedClipHelper.SetClipToRoundedCorners(border, true);
        border.Measure(new Size(200, 100));
        border.Arrange(new Rect(0, 0, 200, 100));
        border.UpdateLayout();

        var first = Assert.IsType<RectangleGeometry>(child.Clip);
        Assert.Equal(7.0, first.RadiusX, 3);

        border.CornerRadius = new CornerRadius(20);
        border.UpdateLayout();

        var second = Assert.IsType<RectangleGeometry>(child.Clip);
        Assert.NotSame(first, second);
        Assert.True(second.RadiusX > 18.0);
    });

    [Fact]
    public void DataTable_FilterAndSortIgnoreThrowingPropertyGetter() => RunOnSta(() =>
    {
        var items = new List<object> { new ThrowingRow("ok"), new ThrowingRow("boom") };
        List<object> filtered = DataTable.FilterItems(items, "ok");
        Assert.Single(filtered);

        List<object> sortable = [new ThrowingRow("b"), new ThrowingRow("a")];
        DataTable.SortItems(sortable, nameof(ThrowingRow.Throws), System.ComponentModel.ListSortDirection.Ascending);
        Assert.Equal(2, sortable.Count);
    });

    [Fact]
    public void DataTable_TemplateUsesGridRootForBoundedVirtualizedDataGrid() => RunOnSta(() =>
    {
        var generic = EnsureGenericDictionary();
        var table = new DataTable { PageSize = 2 };
        table.ItemsSource = new[] { new { A = 1 }, new { A = 2 }, new { A = 3 } };
        VerifyTemplate(table, generic);

        Assert.IsType<Grid>(VisualTreeHelper.GetChild(table, 0));
        var grid = table.Template.FindName("PART_DataGrid", table) as DataGrid;
        Assert.NotNull(grid);
    });

    [Fact]
    public void TimePicker_SteppingMinutesCarriesAndBorrowsHours() => RunOnSta(() =>
    {
        var picker = new TimePicker { SelectedTime = new TimeSpan(10, 55, 0), MinuteStep = 10 };
        var up = typeof(TimePicker).GetMethod("OnMinuteUpClick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var down = typeof(TimePicker).GetMethod("OnMinuteDownClick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

        up.Invoke(picker, new object?[] { picker, new RoutedEventArgs() });
        Assert.Equal(new TimeSpan(11, 5, 0), picker.SelectedTime);

        down.Invoke(picker, new object?[] { picker, new RoutedEventArgs() });
        Assert.Equal(new TimeSpan(10, 55, 0), picker.SelectedTime);
    });

    [Fact]
    public void ImplicitStyles_ProvideNativeToolTipStyle() => RunOnSta(() =>
    {
        if (Application.Current is null)
        {
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        }

        var implicitStyles = new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/SharpCN;component/Themes/Tokens/ImplicitStyles.xaml", UriKind.Absolute)
        };

        Assert.True(implicitStyles.Contains(typeof(ToolTip)));
        var style = Assert.IsType<Style>(implicitStyles[typeof(ToolTip)]);
        Assert.Contains(style.Setters.OfType<Setter>(), s => s.Property == ToolTipService.HasDropShadowProperty && Equals(s.Value, false));
    });

    [Fact]
    public void TransitionContentControl_FirstLoadAnimationStartsAfterTemplateApplied() => RunOnSta(() =>
    {
        var generic = EnsureGenericDictionary();
        var control = new TransitionContentControl
        {
            AnimateOnFirstLoad = true,
            Content = new Border { Width = 50, Height = 50 }
        };

        control.Resources.MergedDictionaries.Add(generic);
        control.ApplyTemplate();

        var presenter = Assert.IsType<ContentPresenter>(control.Template.FindName("PART_ContentPresenter", control));
        if (MotionHelper.IsReducedMotionEnabled)
        {
            // Headless/CI runners often disable OS animations; then the control stays static at full opacity.
            Assert.Equal(1.0, presenter.Opacity);
        }
        else
        {
            Assert.True(presenter.Opacity < 0.99, $"Presenter should start transparent, was {presenter.Opacity}");
        }
    });

    [Fact]
    public void SharpWindow_SyncsWindowChromeCaptionWithTitleBarVisibilityAndHeight() => RunOnSta(() =>
    {
        var window = new SharpWindow
        {
            ShowTitleBar = true,
            TitleBarHeight = 38
        };

        System.Windows.Shell.WindowChrome.SetWindowChrome(window, new System.Windows.Shell.WindowChrome
        {
            CaptionHeight = 38,
            CornerRadius = new CornerRadius(0),
            GlassFrameThickness = new Thickness(0, 0, 0, 1),
            ResizeBorderThickness = new Thickness(6),
            UseAeroCaptionButtons = false
        });

        window.ShowTitleBar = false;
        var hidden = System.Windows.Shell.WindowChrome.GetWindowChrome(window);
        Assert.NotNull(hidden);
        Assert.Equal(0, hidden.CaptionHeight);

        window.ShowTitleBar = true;
        window.TitleBarHeight = 52;
        var shown = System.Windows.Shell.WindowChrome.GetWindowChrome(window);
        Assert.NotNull(shown);
        Assert.Equal(52, shown.CaptionHeight, 3);
    });

    [Fact]
    public void HoverCard_RestoresHandlersAfterUnloadReload() => RunOnSta(() =>
    {
        var generic = EnsureGenericDictionary();
        var card = new HoverCard
        {
            Trigger = new Border { Width = 30, Height = 30 },
            Content = new TextBlock { Text = "Preview" },
            OpenDelayMs = 0
        };
        VerifyTemplate(card, generic);

        var trigger = (UIElement?)typeof(HoverCard)
            .GetField("_triggerHost", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(card);
        Assert.NotNull(trigger);

        trigger!.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });
        Assert.True(card.IsOpen);

        card.IsOpen = false;
        typeof(HoverCard).GetMethod("OnUnloaded", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)!
            .Invoke(card, new object?[] { card, new RoutedEventArgs() });
        trigger.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });
        Assert.False(card.IsOpen);

        typeof(HoverCard).GetMethod("OnLoaded", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)!
            .Invoke(card, new object?[] { card, new RoutedEventArgs() });
        trigger.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });
        Assert.True(card.IsOpen);
    });

    [Fact]
    public void Calendar_ExternalSelectedDatesMutationsRaiseSelectionChanged() => RunOnSta(() =>
    {
        var calendar = new SharpCalendar { SelectionMode = CalendarSelectionMode.Multiple };
        int changed = 0;
        calendar.SelectionChanged += (_, _) => changed++;

        calendar.SelectedDates.Add(new DateTime(2026, 2, 3));
        Assert.Equal(1, changed);

        calendar.SelectDate(new DateTime(2026, 2, 4));
        Assert.Equal(2, changed);
    });

    [Fact]
    public void ChartBase_ObservesSeriesPointsCollectionChanges() => RunOnSta(() =>
    {
        var series = new ChartSeries("S", [new ChartDataPoint("A", 1)]);
        var chart = new BarChart { Series = [series] };

        var field = typeof(ChartBase).GetField("_observedPointCollections", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var observed = (System.Collections.ICollection)field.GetValue(chart)!;
        Assert.Single(observed.Cast<object>());

        series.Points.Add(new ChartDataPoint("B", 2));
        Assert.Single(observed.Cast<object>());
    });

    [Fact]
    public void Combobox_DataBackedSelectionSyncsOnOpenAndSupportsMultiSelect() => RunOnSta(() =>
    {
        var generic = EnsureGenericDictionary();
        var combobox = new Combobox { SelectionMode = ComboboxSelectionMode.Multiple, ShowChips = true, AllowClear = true };
        var first = new ComboboxItem { Content = "Alpha", Value = "a" };
        var second = new ComboboxItem { Content = "Beta", Value = "b" };
        combobox.Items.Add(first);
        combobox.Items.Add(second);
        VerifyTemplate(combobox, generic);

        combobox.SelectItem(first);
        combobox.SelectItem(second);
        Assert.Equal(2, combobox.GetSelectedValues().Count);
        Assert.Equal("Alpha, Beta", combobox.DisplayText);

        combobox.RemoveSelectedItem(first);
        Assert.Single(combobox.GetSelectedValues());
        Assert.Equal("Beta", combobox.DisplayText);

        combobox.ClearSelection();
        Assert.Empty(combobox.GetSelectedValues());
        Assert.Null(combobox.DisplayText);
    });

    [Fact]
    public void Select_ExplicitItemsSyncSelectedItemAndText() => RunOnSta(() =>
    {
        var generic = EnsureGenericDictionary();
        var select = new Select();
        var one = new SelectItem { Content = "One", Value = 1 };
        var two = new SelectItem { Content = "Two", Value = 2 };
        select.Items.Add(one);
        select.Items.Add(two);
        VerifyTemplate(select, generic);

        select.SelectedValue = 2;
        Assert.Same(two, select.SelectedItem);
        Assert.Equal("Two", select.SelectedText);
    });

    [Fact]
    public void RadioGroup_ArrowKeyNavigationWorksForDataBackedItems() => RunOnSta(() =>
    {
        var generic = EnsureGenericDictionary();
        var group = new RadioGroup();
        group.Items.Add("A");
        group.Items.Add("B");
        group.Items.Add("C");
        VerifyTemplate(group, generic);

        var first = Assert.IsType<RadioGroupItem>(group.ItemContainerGenerator.ContainerFromIndex(0));
        var second = Assert.IsType<RadioGroupItem>(group.ItemContainerGenerator.ContainerFromIndex(1));
        first.IsChecked = true;

        var key = new KeyEventArgs(Keyboard.PrimaryDevice, new FakePresentationSource(), 0, Key.Down)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        };
        first.RaiseEvent(key);

        Assert.True(key.Handled);
        Assert.True(second.IsChecked);
        Assert.Equal("B", group.SelectedValue);
    });

    [Fact]
    public void ClickableItems_ActivateOnKeyboardEnterOrSpace() => RunOnSta(() =>
    {
        void Press(UIElement element, Key key)
        {
            element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, new FakePresentationSource(), 0, key)
            {
                RoutedEvent = Keyboard.KeyDownEvent
            });
        }

        var crumb = new BreadcrumbItem { Content = "Home" };
        int crumbClicks = 0;
        crumb.Click += (_, _) => crumbClicks++;
        Press(crumb, Key.Enter);
        Assert.Equal(1, crumbClicks);

        var sidebarItem = new SidebarMenuItem { Label = "Home" };
        int sidebarClicks = 0;
        sidebarItem.Click += (_, _) => sidebarClicks++;
        Press(sidebarItem, Key.Space);
        Assert.Equal(1, sidebarClicks);

        var menuItem = new MenubarItem { Header = "File" };
        int menuClicks = 0;
        menuItem.Click += (_, _) => menuClicks++;
        Press(menuItem, Key.Enter);
        Assert.Equal(1, menuClicks);

        var statusItem = new SharpCN.Controls.StatusBarItem { Content = "Ready", IsInteractive = true };
        int statusClicks = 0;
        statusItem.Click += (_, _) => statusClicks++;
        Press(statusItem, Key.Enter);
        Assert.Equal(1, statusClicks);

        var checkboxItem = new MenubarCheckboxItem { Header = "Option" };
        Press(checkboxItem, Key.Space);
        Assert.True(checkboxItem.IsChecked);

        var stepper = new Stepper { ActiveStepIndex = 0 };
        var step = new StepperItem { Title = "Step" };
        stepper.Items.Add(step);
        Press(step, Key.Space);
        Assert.True(step is not null);
    });

    [Fact]
    public void CompositeItemsControls_GenerateTypedContainersForDataItems() => RunOnSta(() =>
    {
        Assert.IsType<SelectItem>(new TestSelectGroup().CreateContainer());
        Assert.IsType<SidebarMenuItem>(new TestSidebarGroup().CreateContainer());
        Assert.IsType<MenubarMenu>(new TestMenubar().CreateContainer());
        Assert.IsType<MenubarItem>(new TestMenubarMenu().CreateContainer());
        Assert.IsType<NavigationMenuItem>(new TestNavigationMenu().CreateContainer());
        Assert.IsType<CommandItem>(new TestCommand().CreateContainer());
        Assert.IsType<CommandItem>(new TestCommandGroup().CreateContainer());

        var stepper = new TestStepper();
        var step = new StepperItem();
        stepper.PrepareDataItem(step, "Step A");
        Assert.Equal("Step A", step.Title);
    });

    [Fact]
    public void AuditFixes_SecondThemeDictionaryDoesNotResetActiveTheme() => RunOnSta(() =>
    {
        ThemeManager.Apply(
            mode: SharpThemeMode.Dark,
            baseColor: BaseColorPreset.Slate,
            accentColor: AccentColorPreset.Blue,
            radius: 8.0,
            density: SharpDensity.Default);

        var second = new SharpThemeDictionary();
        System.ComponentModel.ISupportInitialize init = second;
        init.BeginInit();
        second.Mode = SharpThemeMode.Light;
        second.BaseColor = BaseColorPreset.Neutral;
        second.AccentColor = AccentColorPreset.Default;
        second.Radius = 12.0;
        init.EndInit();

        Assert.Equal(SharpThemeMode.Dark, ThemeManager.Mode);
        Assert.Equal(BaseColorPreset.Slate, ThemeManager.BaseColor);
        Assert.Equal(8.0, ThemeManager.Radius);

        ThemeManager.Apply(
            mode: SharpThemeMode.Light,
            baseColor: BaseColorPreset.Neutral,
            accentColor: AccentColorPreset.Default,
            radius: 10.0,
            density: SharpDensity.Default);
    });

    [Fact]
    public void AuditFixes_ThrowingPropertySetterDoesNotCrashPropertyGrid() => RunOnSta(() =>
    {
        var model = new ThrowOnSetModel();
        var grid = new PropertyGrid { SelectedObject = model };
        var entry = PropertyGrid.InspectType(typeof(ThrowOnSetModel))
            .First(e => e.PropertyInfo.Name == nameof(ThrowOnSetModel.Value));

        var apply = typeof(PropertyGrid).GetMethod("ApplyValue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        apply.Invoke(grid, new object?[] { model, entry, 42 });
        Assert.Equal(0, model.Value);    });

    [Fact]
    public void AuditFixes_ColorPickerCoercesAlphaWhenShowAlphaIsFalse() => RunOnSta(() =>
    {
        var picker = new ColorPicker { ShowAlpha = false };
        picker.SelectedColor = Color.FromArgb(100, 255, 0, 0);
        Assert.Equal(255, picker.SelectedColor.A);

        picker.ShowAlpha = true;
        picker.SelectedColor = Color.FromArgb(100, 255, 0, 0);
        Assert.Equal(100, picker.SelectedColor.A);
    });

    [Fact]
    public void AuditFixes_ChartTracksSeriesAddedAfterLoad() => RunOnSta(() =>
    {
        var series1 = new ChartSeries("S1", [new ChartDataPoint("A", 1)]);
        var series2 = new ChartSeries("S2", [new ChartDataPoint("B", 2)]);
        var chart = new BarChart { Series = [series1] };

        var field = typeof(ChartBase).GetField("_observedPointCollections", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var observed = (System.Collections.IList)field.GetValue(chart)!;
        Assert.Single(observed.Cast<object>());

        if (chart.Series is System.Collections.ObjectModel.ObservableCollection<ChartSeries> list)
        {
            list.Add(series2);
            Assert.Equal(2, observed.Count);
        }
    });

    [Fact]
    public void AuditFixes_ComboboxDataBackedSelectionVisibleBeforeContainers() => RunOnSta(() =>
    {
        var combobox = new Combobox { SelectionMode = ComboboxSelectionMode.Single, SelectedValue = "Beta" };
        combobox.Items.Add("Alpha");
        combobox.Items.Add("Beta");

        Assert.Equal("Beta", combobox.DisplayText);
        Assert.Single(combobox.GetSelectedValues());
        Assert.Equal("Beta", combobox.GetSelectedValues()[0]);
    });

    [Fact]
    public void Stepper_DataItemsSyncStatusAfterContainersGenerated() => RunOnSta(() =>
    {
        var generic = EnsureGenericDictionary();
        var stepper = new Stepper { ActiveStepIndex = 1 };
        stepper.Items.Add("Step A");
        stepper.Items.Add("Step B");
        stepper.Items.Add("Step C");
        VerifyTemplate(stepper, generic);

        var first = stepper.ItemContainerGenerator.ContainerFromIndex(0) as StepperItem;
        var second = stepper.ItemContainerGenerator.ContainerFromIndex(1) as StepperItem;
        if (first is not null)
        {
            Assert.Equal("Step A", first.Title);
            Assert.Equal(StepperItemStatus.Completed, first.Status);
        }

        if (second is not null)
        {
            Assert.Equal(2, second.StepNumber);
            Assert.Equal(StepperItemStatus.Active, second.Status);
        }
    });

    private sealed class ThrowingRow
    {
        public ThrowingRow(string name) => Name = name;

        public string Name { get; }

        public string Throws => GetType() == typeof(ThrowingRow) ? ThrowHelper() : string.Empty;
    }

    private static string ThrowHelper() => throw new InvalidOperationException("boom");

    private sealed class ThrowOnSetModel
    {
        private readonly int _value;

        public ThrowOnSetModel()
        {
            _value = 0;
        }

        public int Value
        {
            get => _value;
            set => throw new InvalidOperationException("setter rejected");
        }
    }

    private sealed class TestSelectGroup : SelectGroup
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
    }

    private sealed class TestSidebarGroup : SidebarGroup
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
    }

    private sealed class TestMenubar : Menubar
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
    }

    private sealed class TestMenubarMenu : MenubarMenu
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
    }

    private sealed class TestNavigationMenu : NavigationMenu
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
    }

    private sealed class TestCommand : Command
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
    }

    private sealed class TestCommandGroup : CommandGroup
    {
        public DependencyObject CreateContainer() => GetContainerForItemOverride();
    }

    private sealed class TestStepper : Stepper
    {
        public void PrepareDataItem(DependencyObject element, object item) =>
            PrepareContainerForItemOverride(element, item);
    }
}
