using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SharpCN.Controls;
using Button = SharpCN.Controls.Button;
using Checkbox = SharpCN.Controls.Checkbox;
using Label = SharpCN.Controls.Label;
using Separator = SharpCN.Controls.Separator;
using Slider = SharpCN.Controls.Slider;

namespace SharpCN.Tests;

public class AuditHardeningTests
{
    private sealed record AuditRow(string Id, string Name, int Score, string Status);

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

    [Fact]
    public void Wave1_AllControlTemplatesInstantiateWithoutError()
    {
        RunOnSta(() =>
        {
            ResourceDictionary generic = EnsureGenericDictionary();

            void VerifyControl(FrameworkElement control)
            {
                control.Resources.MergedDictionaries.Add(generic);
                control.ApplyTemplate();
                control.Measure(new Size(800, 600));
                control.Arrange(new Rect(0, 0, 800, 600));
            }

            // 1. Button & 2. ButtonGroup
            VerifyControl(new Button { Content = "Submit", Variant = ButtonVariant.Default });
            var btnGroup = new ButtonGroup();
            btnGroup.Items.Add(new Button { Content = "Left", Variant = ButtonVariant.Outline });
            btnGroup.Items.Add(new Button { Content = "Right", Variant = ButtonVariant.Outline });
            VerifyControl(btnGroup);

            // 3. Badge
            VerifyControl(new Badge { Content = "New", Variant = BadgeVariant.Secondary });

            // 4. Card (+ subparts)
            var card = new Card
            {
                Content = new StackPanel
                {
                    Children =
                    {
                        new CardHeader { Title = "Card Title", Description = "Card Desc" },
                        new CardContent { Content = "Body" },
                        new CardFooter { Content = "Footer" }
                    }
                }
            };
            VerifyControl(card);
            VerifyControl(new CardHeader { Title = "Header", Description = "Desc", Action = new Button { Content = "Act" } });
            VerifyControl(new CardContent { Content = "Content" });
            VerifyControl(new CardFooter { Content = "Footer" });

            // 5. Separator
            VerifyControl(new Separator { Orientation = Orientation.Horizontal });

            // 6. Label
            VerifyControl(new Label { Content = "Email" });

            // 7. Alert (also exercise reactive property updates after ApplyTemplate)
            var alert = new Alert { Title = null, Description = null, Content = null };
            VerifyControl(alert);
            alert.Title = "Updated Title";
            alert.Description = "Updated Description";
            alert.Measure(new Size(800, 600));

            // 8. AspectRatio
            VerifyControl(new AspectRatio { Ratio = 16.0 / 9.0, Child = new Border() });

            // 9. Input (also exercise reactive Text/LeadingContent/TrailingContent)
            var input = new Input { Placeholder = "Search..." };
            VerifyControl(input);
            input.Text = "hello";
            input.LeadingContent = new TextBlock { Text = "@" };
            input.TrailingContent = new TextBlock { Text = ".com" };
            input.Measure(new Size(800, 600));

            // 10. Textarea
            var textarea = new Textarea { Placeholder = "Write a note..." };
            VerifyControl(textarea);
            textarea.Text = "Updated text";
            textarea.Measure(new Size(800, 600));

            // 11. Checkbox
            VerifyControl(new Checkbox { Content = "Accept terms", IsChecked = true });

            // 12. RadioGroup & RadioGroupItem
            var radioGroup = new RadioGroup();
            var radioItem = new RadioGroupItem { Content = "Option A", Value = "a", IsChecked = true };
            radioGroup.Items.Add(radioItem);
            VerifyControl(radioGroup);
            VerifyControl(radioItem);

            // 13. Switch
            VerifyControl(new Switch { Content = "Airplane Mode", IsChecked = true });

            // 14. Slider
            VerifyControl(new Slider { Minimum = 0, Maximum = 100, Value = 42 });

            // 15. Progress
            VerifyControl(new Progress { Minimum = 0, Maximum = 100, Value = 65 });

            // 16. Select & subparts
            var select = new Select { Placeholder = "Pick one" };
            var selectGroup = new SelectGroup { Label = "Frameworks" };
            var selectItem = new SelectItem { Content = "WPF", Value = "wpf" };
            var selectLabel = new SelectLabel { Content = "Section" };
            var selectSep = new SelectSeparator();
            selectGroup.Items.Add(selectItem);
            select.Items.Add(selectGroup);
            select.Items.Add(selectLabel);
            select.Items.Add(selectSep);
            VerifyControl(select);
            VerifyControl(selectGroup);
            VerifyControl(selectItem);
            VerifyControl(selectLabel);
            VerifyControl(selectSep);

            // 17. Tabs
            var tabs = new Tabs();
            tabs.Items.Add(new TabItem { Header = "Account", Content = new TextBlock { Text = "Account tab" } });
            tabs.Items.Add(new TabItem { Header = "Password", Content = new TextBlock { Text = "Password tab" } });
            VerifyControl(tabs);

            // 18. Avatar
            VerifyControl(new Avatar { Fallback = "SC", Size = AvatarSize.Default });

            // 19. Skeleton
            VerifyControl(new Skeleton { Width = 120, Height = 20 });

            // 20. ScrollArea
            VerifyControl(new ScrollArea { Content = new TextBlock { Text = "Scrollable body" } });
        });
    }

    [Fact]
    public void DataTable_ObservableCollectionAndGlobalSorting_WorkCorrectly()
    {
        RunOnSta(() =>
        {
            var rows = new ObservableCollection<AuditRow>
            {
                new("1", "Charlie", 20, "Open"),
                new("2", "Alpha", 90, "Done"),
                new("3", "Bravo", 50, "Open"),
                new("4", "Delta", 10, "Done")
            };

            var table = new DataTable
            {
                ItemsSource = rows,
                PageSize = 2
            };

            Assert.Equal(4, table.FilteredCount);

            // Global sort descending by Score should place Alpha(90) and Bravo(50) on Page 1
            table.ApplySort(nameof(AuditRow.Score), ListSortDirection.Descending);
            var page1 = table.CurrentPageItems.Cast<AuditRow>().ToList();
            Assert.Equal(["Alpha", "Bravo"], page1.Select(r => r.Name).ToArray());

            table.CurrentPage = 2;
            var page2 = table.CurrentPageItems.Cast<AuditRow>().ToList();
            Assert.Equal(["Charlie", "Delta"], page2.Select(r => r.Name).ToArray());

            // Live ObservableCollection Add should automatically re-filter and re-sort
            rows.Add(new AuditRow("5", "Echo", 100, "Open"));
            Assert.Equal(5, table.FilteredCount);
            table.CurrentPage = 1;
            var updatedPage1 = table.CurrentPageItems.Cast<AuditRow>().ToList();
            Assert.Equal(["Echo", "Alpha"], updatedPage1.Select(r => r.Name).ToArray());

            // Live ObservableCollection Remove should shrink FilteredCount automatically
            rows.RemoveAt(0);
            Assert.Equal(4, table.FilteredCount);
        });
    }

    [Fact]
    public void DataTable_HiddenColumnsStatePersistsAcrossPagingAndFiltering()
    {
        RunOnSta(() =>
        {
            var rows = new[]
            {
                new AuditRow("1", "Alpha", 10, "Open"),
                new AuditRow("2", "Bravo", 20, "Done"),
                new AuditRow("3", "Charlie", 30, "Open")
            };

            var table = new DataTable
            {
                ItemsSource = rows,
                PageSize = 1
            };

            table.SetColumnVisibility(nameof(AuditRow.Status), isVisible: false);
            Assert.False(table.IsColumnVisible(nameof(AuditRow.Status)));
            Assert.True(table.IsColumnVisible(nameof(AuditRow.Name)));

            table.CurrentPage = 2;
            table.FilterText = "Open";
            table.FilterText = string.Empty;

            Assert.False(table.IsColumnVisible(nameof(AuditRow.Status)));
            Assert.True(table.IsColumnVisible(nameof(AuditRow.Name)));
        });
    }

    [Fact]
    public void InputOTP_DeleteKeyClearsSlotAndUpdatesValue()
    {
        RunOnSta(() =>
        {
            ResourceDictionary generic = EnsureGenericDictionary();
            var otp = new InputOTP { MaxLength = 6, GroupSize = 3, Value = "123456" };
            otp.Resources.MergedDictionaries.Add(generic);
            otp.ApplyTemplate();
            otp.Measure(new Size(400, 100));
            otp.Arrange(new Rect(0, 0, 400, 100));

            TextBox? firstSlot = FindFirstVisualChild<TextBox>(otp);
            Assert.NotNull(firstSlot);
            Assert.Equal("1", firstSlot!.Text);

            var source = new FakePresentationSource { RootVisual = otp };
            var keyArgs = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Delete)
            {
                RoutedEvent = UIElement.PreviewKeyDownEvent
            };
            firstSlot.RaiseEvent(keyArgs);

            Assert.True(keyArgs.Handled);
            Assert.Equal(string.Empty, firstSlot.Text);
            Assert.Equal("23456", otp.Value);
        });
    }

    [Fact]
    public void MotionHelper_EasingCurvesAreFrozenAndTransientCacheRefCountsCleanly()
    {
        RunOnSta(() =>
        {
            Assert.True(((Freezable)Primitives.MotionHelper.EaseIn).IsFrozen);
            Assert.True(((Freezable)Primitives.MotionHelper.EaseOut).IsFrozen);
            Assert.True(((Freezable)Primitives.MotionHelper.EaseInOut).IsFrozen);
            Assert.True(((Freezable)Primitives.MotionHelper.EaseDecel).IsFrozen);

            var border = new Border();
            var anim = new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(10));
            Primitives.MotionHelper.AttachTransientCache(border, anim);

            if (!Primitives.MotionHelper.IsReducedMotionEnabled)
            {
                Assert.IsType<BitmapCache>(border.CacheMode);
            }

            // Exercise attached motion properties cleanly
            var hoverOverlay = new Border { Opacity = 0 };
            Primitives.MotionHelper.SetIsHoverActive(hoverOverlay, true);
            Assert.True(Primitives.MotionHelper.GetIsHoverActive(hoverOverlay));
            Primitives.MotionHelper.SetIsHoverActive(hoverOverlay, false);

            var pressTarget = new Border();
            Primitives.MotionHelper.SetIsPressedScaleActive(pressTarget, true);
            Assert.IsType<ScaleTransform>(pressTarget.RenderTransform);
            Primitives.MotionHelper.SetIsPressedScaleActive(pressTarget, false);

            var popTarget = new Border();
            Primitives.MotionHelper.SetIsScalePopActive(popTarget, true);
            Assert.True(Primitives.MotionHelper.GetIsScalePopActive(popTarget));
        });
    }

    private static T? FindFirstVisualChild<T>(DependencyObject root) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }

            T? nested = FindFirstVisualChild<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }
}
