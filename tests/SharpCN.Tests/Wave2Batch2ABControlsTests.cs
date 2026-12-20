using System.Windows;
using SharpCN.Controls;
using SharpCN.Icons;
using SharpCN.Primitives;

namespace SharpCN.Tests;

public class Wave2Batch2ABControlsTests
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

    [Fact]
    public void AlertDialog_DefaultsToBackdropLockedAndNoCloseButton()
    {
        RunOnSta(() =>
        {
            var alert = new AlertDialog();
            Assert.False(alert.CloseOnBackdropClick);
            Assert.False(alert.ShowCloseButton);
            Assert.Equal("Cancel", alert.CancelText);
            Assert.Equal("Continue", alert.ConfirmText);

            var dialog = new Dialog();
            Assert.True(dialog.CloseOnBackdropClick);
            Assert.True(dialog.ShowCloseButton);
        });
    }

    [Fact]
    public void Sheet_ResolveAnimationMatchesSide()
    {
        Assert.Equal(OverlayAnimationStyle.SlideTop, Sheet.ResolveAnimation(SheetSide.Top));
        Assert.Equal(OverlayAnimationStyle.SlideRight, Sheet.ResolveAnimation(SheetSide.Right));
        Assert.Equal(OverlayAnimationStyle.SlideBottom, Sheet.ResolveAnimation(SheetSide.Bottom));
        Assert.Equal(OverlayAnimationStyle.SlideLeft, Sheet.ResolveAnimation(SheetSide.Left));
    }

    [Fact]
    public void Drawer_ShouldDismissOnDragRespectsDirectionAndThreshold()
    {
        Assert.True(Drawer.ShouldDismissOnDrag(DrawerDirection.Bottom, new Vector(0, 80), 80));
        Assert.False(Drawer.ShouldDismissOnDrag(DrawerDirection.Bottom, new Vector(0, 40), 80));
        Assert.False(Drawer.ShouldDismissOnDrag(DrawerDirection.Bottom, new Vector(0, -100), 80));

        Assert.True(Drawer.ShouldDismissOnDrag(DrawerDirection.Top, new Vector(0, -90), 80));
        Assert.True(Drawer.ShouldDismissOnDrag(DrawerDirection.Right, new Vector(100, 0), 80));
        Assert.True(Drawer.ShouldDismissOnDrag(DrawerDirection.Left, new Vector(-85, 0), 80));
    }

    [Fact]
    public void ToastService_RespectsMaxVisibleAndDismiss()
    {
        RunOnSta(() =>
        {
            ToastService.DismissAll();
            int prevMax = ToastService.MaxVisible;
            ToastService.MaxVisible = 3;

            try
            {
                Guid id1 = ToastService.Show("Toast 1");
                Guid id2 = ToastService.Success("Toast 2", "Saved");
                Guid id3 = ToastService.Warning("Toast 3");
                Guid id4 = ToastService.Error("Toast 4", "Failed");

                Assert.Equal(3, ToastService.ActiveToasts.Count);
                Assert.DoesNotContain(ToastService.ActiveToasts, t => t.Id == id1);
                Assert.Equal(SharpIconKind.CheckCircle2, ToastService.ActiveToasts[0].IconKind);
                Assert.Equal(SharpIconKind.AlertCircle, ToastService.ActiveToasts[2].IconKind);

                Assert.True(ToastService.Dismiss(id2));
                Assert.Equal(2, ToastService.ActiveToasts.Count);

                ToastService.DismissAll();
                Assert.Empty(ToastService.ActiveToasts);
            }
            finally
            {
                ToastService.MaxVisible = prevMax;
                ToastService.DismissAll();
            }
        });
    }

    [Fact]
    public void DropdownMenuRadioGroup_EnforcesSingleSelection()
    {
        RunOnSta(() =>
        {
            var group = new DropdownMenuRadioGroup();
            var itemTop = new DropdownMenuRadioItem { Header = "Top", Value = "top" };
            var itemBottom = new DropdownMenuRadioItem { Header = "Bottom", Value = "bottom" };
            var itemRight = new DropdownMenuRadioItem { Header = "Right", Value = "right" };
            group.Items.Add(itemTop);
            group.Items.Add(itemBottom);
            group.Items.Add(itemRight);

            group.SelectedValue = "bottom";
            Assert.False(itemTop.IsChecked);
            Assert.True(itemBottom.IsChecked);
            Assert.False(itemRight.IsChecked);

            group.SelectedValue = "right";
            Assert.False(itemBottom.IsChecked);
            Assert.True(itemRight.IsChecked);
        });
    }

    [Fact]
    public void ContextMenuItem_SyncsShortcutToInputGestureText()
    {
        RunOnSta(() =>
        {
            var item = new ContextMenuItem { Header = "Copy", Shortcut = "Ctrl+C", IconKind = SharpIconKind.Copy };
            Assert.Equal("Ctrl+C", item.InputGestureText);
            Assert.Equal(SharpIconKind.Copy, item.IconKind);
        });
    }

    [Fact]
    public void FloatingControls_HaveSensibleDefaults()
    {
        RunOnSta(() =>
        {
            var popover = new Popover();
            Assert.Equal(SharpPopupPlacement.BottomCenter, popover.Placement);
            Assert.False(popover.IsOpen);

            var tooltip = new Tooltip();
            Assert.Equal(SharpPopupPlacement.TopCenter, tooltip.Placement);
            Assert.Equal(250, tooltip.DelayMs);

            var hoverCard = new HoverCard();
            Assert.Equal(SharpPopupPlacement.BottomStart, hoverCard.Placement);
            Assert.Equal(350, hoverCard.OpenDelayMs);
            Assert.Equal(200, hoverCard.CloseDelayMs);
        });
    }

    [Fact]
    public void Tooltip_ClosesWhenDisabledOrHidden()
    {
        RunOnSta(() =>
        {
            var tooltip = new Tooltip { Text = "Tip", IsOpen = true };
            Assert.True(tooltip.IsOpen);

            tooltip.IsEnabled = false;
            Assert.False(tooltip.IsOpen);

            tooltip.IsEnabled = true;
            tooltip.IsOpen = true;
            Assert.True(tooltip.IsOpen);

            tooltip.Visibility = Visibility.Collapsed;
            Assert.False(tooltip.IsOpen);
        });
    }

    [Fact]
    public void Batch2AB_AllControlTemplatesInstantiateWithoutError()
    {
        RunOnSta(() =>
        {
            if (Application.Current is null)
            {
                _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            }
            var generic = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/SharpCN;component/Themes/Generic.xaml", UriKind.Absolute)
            };

            void VerifyControl(FrameworkElement control)
            {
                control.Resources.MergedDictionaries.Add(generic);
                control.ApplyTemplate();
                control.Measure(new Size(800, 600));
                control.Arrange(new Rect(0, 0, 800, 600));
            }

            var dialog = new Dialog { Title = "T", Description = "D", Content = "Body", Footer = "Footer" };
            VerifyControl(dialog);
            VerifyControl(new DialogSurface(dialog));

            var alert = new AlertDialog { Title = "Delete?", Description = "Sure?" };
            VerifyControl(alert);
            VerifyControl(new DialogSurface(alert));

            var sheet = new Sheet { Title = "S", Description = "D", Side = SheetSide.Right, Content = "Body" };
            VerifyControl(sheet);
            VerifyControl(new SheetSurface(sheet));

            var drawer = new Drawer { Title = "Dr", Description = "D", Content = "Body" };
            VerifyControl(drawer);
            VerifyControl(new DrawerSurface(drawer));

            VerifyControl(new ToastCard { Item = new ToastItem("Hello", "Desc", ToastVariant.Success, "Undo") });
            VerifyControl(new Toaster());

            VerifyControl(new Popover { Trigger = new Button { Content = "Open" }, Content = "Pop" });
            VerifyControl(new Tooltip { Text = "Tip", Content = new Button { Content = "Hover" } });
            VerifyControl(new System.Windows.Controls.ToolTip { Content = "Native Tip" });
            VerifyControl(new HoverCard { Trigger = new Button { Content = "@user" }, Content = "Preview" });

            var menu = new DropdownMenu { Trigger = new Button { Content = "Menu" } };
            menu.Items.Add(new DropdownMenuLabel { Content = "Label" });
            menu.Items.Add(new DropdownMenuSeparator());
            menu.Items.Add(new DropdownMenuItem { Header = "Copy", IconKind = SharpIconKind.Copy, Shortcut = "Ctrl+C" });
            menu.Items.Add(new DropdownMenuCheckboxItem { Header = "Check", IsChecked = true });
            var radioGroup = new DropdownMenuRadioGroup { SelectedValue = "a" };
            radioGroup.Items.Add(new DropdownMenuRadioItem { Header = "A", Value = "a" });
            menu.Items.Add(radioGroup);
            VerifyControl(menu);

            var ctx = new SharpCN.Controls.ContextMenu();
            ctx.Items.Add(new ContextMenuLabel { Content = "Ctx" });
            ctx.Items.Add(new ContextMenuSeparator());
            ctx.Items.Add(new ContextMenuItem { Header = "Delete", IconKind = SharpIconKind.Trash2, IsDestructive = true, Shortcut = "Del" });
            VerifyControl(ctx);
        });
    }

    [Fact]
    public void Batch2AB_LiveOpenPopupsAndOverlaysDoNotCrash()
    {
        RunOnSta(() =>
        {
            if (Application.Current is null)
            {
                _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            }

            var generic = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/SharpCN;component/Themes/Generic.xaml", UriKind.Absolute)
            };
            Application.Current!.Resources.MergedDictionaries.Add(generic);

            var panel = new System.Windows.Controls.StackPanel();
            var tooltip = new Tooltip { Text = "Tip text", Content = new Button { Content = "Hover" }, DelayMs = 0 };
            var hoverCard = new HoverCard { Trigger = new Button { Content = "@user" }, Content = new System.Windows.Controls.TextBlock { Text = "Preview" }, OpenDelayMs = 0 };
            var popover = new Popover { Trigger = new Button { Content = "Pop" }, Content = new System.Windows.Controls.TextBlock { Text = "PopBody" } };
            var menu = new DropdownMenu { Trigger = new Button { Content = "Menu" } };
            menu.Items.Add(new DropdownMenuItem { Header = "Item 1", IconKind = SharpIconKind.Copy, Shortcut = "Ctrl+C" });
            var declDialog = new Dialog { Title = "Decl", Description = "Desc", Content = new System.Windows.Controls.TextBlock { Text = "Body" } };

            panel.Children.Add(tooltip);
            panel.Children.Add(hoverCard);
            panel.Children.Add(popover);
            panel.Children.Add(menu);
            panel.Children.Add(declDialog);

            var host = new OverlayHost { Content = panel };
            var win = new Window
            {
                Content = host,
                Width = 500,
                Height = 400,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                Left = -10000,
                Top = -10000
            };

            void Pump()
            {
                var frame = new System.Windows.Threading.DispatcherFrame();
                System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(() => frame.Continue = false));
                System.Windows.Threading.Dispatcher.PushFrame(frame);
            }

            try
            {
                win.Show();
                Pump();

                // Open Tooltip, HoverCard, Popover, DropdownMenu
                tooltip.IsOpen = true;
                Pump();
                tooltip.IsOpen = false;

                hoverCard.IsOpen = true;
                Pump();
                hoverCard.IsOpen = false;

                popover.IsOpen = true;
                Pump();
                popover.IsOpen = false;

                menu.IsOpen = true;
                Pump();
                menu.IsOpen = false;

                // Open declarative Dialog twice (re-open test!)
                declDialog.IsOpen = true;
                Pump();
                declDialog.Close("ok");
                Pump();
                declDialog.IsOpen = true;
                Pump();
                declDialog.Close("ok2");
                Pump();

                // Open AlertDialog
                var alertTask = AlertDialog.ConfirmAsync("Delete?", "Cannot undo", isDestructive: true, owner: host);
                Pump();
                host.CloseTop(true);
                Pump();
                Assert.True(alertTask.Wait(TimeSpan.FromSeconds(2)));
                Assert.True(alertTask.Result);

                // Open Sheet & Drawer
                var sheet = new Sheet { Title = "S", Side = SheetSide.Right, Content = new System.Windows.Controls.TextBlock { Text = "SheetBody" } };
                var sheetTask = sheet.ShowAsync(host);
                Pump();
                sheet.Close();
                Pump();
                Assert.True(sheetTask.Wait(TimeSpan.FromSeconds(2)));

                var drawer = new Drawer { Title = "Dr", Content = new System.Windows.Controls.TextBlock { Text = "DrawerBody" } };
                var drawerTask = drawer.ShowAsync(host);
                Pump();
                drawer.Close();
                Pump();
                Assert.True(drawerTask.Wait(TimeSpan.FromSeconds(2)));

                // Open Toast (all variants)
                ToastService.Show("Default", "Desc", owner: host);
                ToastService.Success("Success", "Desc", owner: host);
                ToastService.Error("Error", "Desc", actionLabel: "Undo", onAction: () => { }, owner: host);
                Pump();
                ToastService.DismissAll();
                Pump();
            }
            finally
            {
                if (host.ToastLayerContent is Toaster t)
                {
                    t.ItemsSource = null;
                }
                host.ToastLayerContent = null;
                win.Close();
            }
        });
    }
}
