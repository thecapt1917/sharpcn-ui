using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Controls;
using SharpCN.Icons;
using SharpCN.Theming;
using StatusBar = SharpCN.Controls.StatusBar;
using StatusBarItem = SharpCN.Controls.StatusBarItem;
using ToolBar = SharpCN.Controls.ToolBar;
using TreeView = SharpCN.Controls.TreeView;
using TreeViewItem = SharpCN.Controls.TreeViewItem;

namespace SharpCN.Tests;

public class Wave4Batch4ABControlsTests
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
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            throw new AggregateException(captured);
        }
    }

    private static ResourceDictionary LoadGenericDictionary()
    {
        _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
        return new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/SharpCN;component/Themes/Generic.xaml", UriKind.Absolute)
        };
    }

    [Fact]
    public void Wave4Batch4AB_AllControlTemplatesInstantiateWithoutError()
    {
        RunOnSta(() =>
        {
            ResourceDictionary generic = LoadGenericDictionary();

            FrameworkElement[] controls =
            [
                new TreeView { Items = { new TreeViewItem { Header = "Root", IconKind = SharpIconKind.Folder } } },
                new TreeViewItem { Header = "Node", BadgeText = "3" },
                new DocumentTabs { ShowAddButton = true, Items = { new DocumentTabItem { Header = "Doc.cs", IsDirty = true } } },
                new DocumentTabItem { Header = "File.cs", IconKind = SharpIconKind.Code },
                new StatusBar { Items = { new StatusBarItem { Content = "Ready" }, new StatusBarSeparator() } },
                new StatusBarItem { IconKind = SharpIconKind.Code, Content = "main", IsInteractive = true },
                new StatusBarSeparator(),
                new ToolBar { Items = { new ToolBarSeparator() } },
                new ToolBarSeparator(),
                new SplitButton { Content = "Save", IconKind = SharpIconKind.Check },
                new NumberBox { Value = 10, Prefix = "$", Suffix = "USD" },
                new TimePicker { SelectedTime = new TimeSpan(14, 30, 0), ShowSeconds = true },
                new FileDropZone { AcceptExtensions = ".png,.pdf" },
                new TagInput { Placeholder = "Add..." },
                new ShortcutInput { Modifiers = ModifierKeys.Control, Key = Key.K },
                new ColorPicker { SelectedColor = Color.FromRgb(59, 130, 246) },
                new Input { IsPassword = true, ShowCapsLockIndicator = true }
            ];

            foreach (FrameworkElement ctrl in controls)
            {
                ctrl.Resources.MergedDictionaries.Add(generic);
                if (generic[ctrl.GetType()] is Style style)
                {
                    ctrl.Style = style;
                }

                ctrl.ApplyTemplate();
                ctrl.Measure(new Size(400, 300));
                ctrl.Arrange(new Rect(0, 0, 400, 300));
            }
        });
    }

    [Fact]
    public void DocumentTabs_MoveTab_ReordersAndPreservesSelection()
    {
        RunOnSta(() =>
        {
            var tabs = new DocumentTabs();
            var t1 = new DocumentTabItem { Header = "A" };
            var t2 = new DocumentTabItem { Header = "B" };
            var t3 = new DocumentTabItem { Header = "C" };
            tabs.Items.Add(t1);
            tabs.Items.Add(t2);
            tabs.Items.Add(t3);
            tabs.SelectedIndex = 0;

            bool moved = tabs.MoveTab(0, 2);
            Assert.True(moved);
            Assert.Same(t2, tabs.Items[0]);
            Assert.Same(t3, tabs.Items[1]);
            Assert.Same(t1, tabs.Items[2]);
            Assert.Equal(2, tabs.SelectedIndex);

            Assert.False(tabs.MoveTab(-1, 1));
            Assert.False(tabs.MoveTab(1, 1));
        });
    }

    [Fact]
    public void NumberBox_ClampAndRound_AndStepOperationsWorkAccurately()
    {
        Assert.Equal(10.0, NumberBox.ClampAndRound(25.0, 0.0, 10.0, 0));
        Assert.Equal(0.0, NumberBox.ClampAndRound(-5.0, 0.0, 10.0, 0));
        Assert.Equal(3.14, NumberBox.ClampAndRound(3.14159, 0.0, 10.0, 2));
        Assert.Equal(0.0, NumberBox.ClampAndRound(double.NaN, 0.0, 10.0, 2));

        RunOnSta(() =>
        {
            var box = new NumberBox { Minimum = 0, Maximum = 100, Step = 2.5, LargeStep = 10, DecimalPlaces = 1, Value = 5 };
            box.Increment();
            Assert.Equal(7.5, box.Value);
            box.Increment(large: true);
            Assert.Equal(17.5, box.Value);
            box.Decrement(large: true);
            Assert.Equal(7.5, box.Value);
            box.Value = 500;
            Assert.Equal(100.0, box.Value);
        });
    }

    [Fact]
    public void TimePicker_FormatTime_AndNormalizeTime_Handle12hAnd24h()
    {
        Assert.Equal("Pick a time", TimePicker.FormatTime(null, true, false));
        Assert.Equal("09:05", TimePicker.FormatTime(new TimeSpan(9, 5, 0), true, false));
        Assert.Equal("14:30:45", TimePicker.FormatTime(new TimeSpan(14, 30, 45), true, true));
        Assert.Equal("02:30 PM", TimePicker.FormatTime(new TimeSpan(14, 30, 0), false, false));
        Assert.Equal("12:00 AM", TimePicker.FormatTime(TimeSpan.Zero, false, false));
        Assert.Equal(new TimeSpan(23, 0, 0), TimePicker.NormalizeTime(TimeSpan.FromHours(-1)));
    }

    [Fact]
    public void FileDropZone_FilterAcceptedFiles_AndBuildDialogFilter_EnforceRules()
    {
        string[] candidates = ["a.png", "b.exe", "c.PDF", "a.png", "d.jpg"];
        IReadOnlyList<string> accepted = FileDropZone.FilterAcceptedFiles(
            candidates,
            acceptExtensions: ".png, .pdf, jpg",
            allowMultiple: true,
            maxFileCount: 2,
            existing: null);

        Assert.Equal(2, accepted.Count);
        Assert.Equal("a.png", accepted[0]);
        Assert.Equal("c.PDF", accepted[1]);

        string filter = FileDropZone.BuildDialogFilter(".png,.pdf");
        Assert.Contains("*.png", filter);
        Assert.Contains("*.pdf", filter);
        Assert.Equal("All Files (*.*)|*.*", FileDropZone.BuildDialogFilter(null));
    }

    [Fact]
    public void TagInput_TryAddTag_AndRemoveTag_RespectDuplicatesAndMaxTags()
    {
        RunOnSta(() =>
        {
            var tagInput = new TagInput { AllowDuplicates = false, MaxTags = 2 };
            Assert.True(tagInput.TryAddTag("  WPF "));
            Assert.False(tagInput.TryAddTag("wpf")); // case-insensitive duplicate blocked
            Assert.False(tagInput.TryAddTag("   "));
            Assert.True(tagInput.TryAddTag("SharpCN"));
            Assert.False(tagInput.TryAddTag("Overflow")); // MaxTags = 2 reached
            Assert.Equal(["WPF", "SharpCN"], tagInput.Tags);

            Assert.True(tagInput.RemoveTag("WPF"));
            Assert.Single(tagInput.Tags);
        });
    }

    [Fact]
    public void ShortcutInput_FormatShortcut_AndModifierDetection_WorkCorrectly()
    {
        Assert.Equal("Ctrl+Shift+K", ShortcutInput.FormatShortcut(Key.K, ModifierKeys.Control | ModifierKeys.Shift));
        Assert.Equal("Alt+5", ShortcutInput.FormatShortcut(Key.D5, ModifierKeys.Alt));
        Assert.Equal(string.Empty, ShortcutInput.FormatShortcut(Key.None, ModifierKeys.Control));
        Assert.True(ShortcutInput.IsModifierOnlyKey(Key.LeftCtrl));
        Assert.True(ShortcutInput.IsModifierOnlyKey(Key.RightShift));
        Assert.False(ShortcutInput.IsModifierOnlyKey(Key.K));
    }

    [Fact]
    public void ColorPicker_HsvRoundTrip_IsAccurate()
    {
        Color[] samples =
        [
            Color.FromRgb(239, 68, 68),
            Color.FromRgb(34, 197, 94),
            Color.FromRgb(59, 130, 246),
            Color.FromRgb(24, 24, 27),
            Color.FromRgb(255, 255, 255)
        ];

        foreach (Color original in samples)
        {
            var (h, s, v) = ColorPicker.ColorToHsv(original);
            Color roundTripped = ColorPicker.HsvToColor(h, s, v, 1.0);
            Assert.InRange(Math.Abs(original.R - roundTripped.R), 0, 1);
            Assert.InRange(Math.Abs(original.G - roundTripped.G), 0, 1);
            Assert.InRange(Math.Abs(original.B - roundTripped.B), 0, 1);
        }
    }
}
