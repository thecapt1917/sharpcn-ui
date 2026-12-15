using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;
using SharpCN.Icons;
using SharpCN.Primitives;
using Calendar = SharpCN.Controls.Calendar;
using CalendarSelectionMode = SharpCN.Controls.CalendarSelectionMode;
using DatePicker = SharpCN.Controls.DatePicker;

namespace SharpCN.Tests;

public class Wave3ControlsTests
{
    private sealed record SampleTask(string Id, string Title, string Status, string Priority);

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
    public void Command_FiltersGroupsAndNavigatesVisibleItems()
    {
        RunOnSta(() =>
        {
            var cmd = new Command();
            var group1 = new CommandGroup { Header = "Suggestions" };
            var calItem = new CommandItem { Label = "Calendar", Keywords = "date schedule", Value = "cal" };
            var calcItem = new CommandItem { Label = "Calculator", Keywords = "math", Value = "calc" };
            group1.Items.Add(calItem);
            group1.Items.Add(calcItem);

            var group2 = new CommandGroup { Header = "Settings" };
            var profileItem = new CommandItem { Label = "Profile", Keywords = "account user", Value = "prof" };
            group2.Items.Add(profileItem);

            cmd.Items.Add(group1);
            cmd.Items.Add(group2);

            Assert.Equal(3, cmd.ApplyFilter(""));
            Assert.Equal(Visibility.Visible, group1.Visibility);
            Assert.Equal(Visibility.Visible, group2.Visibility);
            Assert.True(calItem.IsActive);

            // Filter by keyword
            Assert.Equal(1, cmd.ApplyFilter("account"));
            Assert.Equal(Visibility.Collapsed, group1.Visibility);
            Assert.Equal(Visibility.Visible, group2.Visibility);
            Assert.True(profileItem.IsActive);

            // Move selection across visible items
            Assert.Equal(2, cmd.ApplyFilter("cal"));
            Assert.True(calItem.IsActive);
            cmd.MoveSelection(1);
            Assert.False(calItem.IsActive);
            Assert.True(calcItem.IsActive);

            CommandItem? invoked = null;
            cmd.ItemSelected += (_, e) => invoked = e.Item;
            Assert.True(cmd.InvokeActiveItem());
            Assert.Same(calcItem, invoked);
        });
    }

    [Fact]
    public void Combobox_SingleAndMultipleSelectionSyncDisplayText()
    {
        RunOnSta(() =>
        {
            var single = new Combobox { SelectionMode = ComboboxSelectionMode.Single };
            var next = new ComboboxItem { Content = "Next.js", Value = "next" };
            var wpf = new ComboboxItem { Content = "WPF .NET 10", Value = "wpf" };
            single.Items.Add(next);
            single.Items.Add(wpf);

            single.SelectedValue = "wpf";
            Assert.False(next.IsSelected);
            Assert.True(wpf.IsSelected);
            Assert.Equal("WPF .NET 10", single.DisplayText);

            var multi = new Combobox { SelectionMode = ComboboxSelectionMode.Multiple };
            var a = new ComboboxItem { Content = "Alpha", Value = "a" };
            var b = new ComboboxItem { Content = "Beta", Value = "b" };
            multi.Items.Add(a);
            multi.Items.Add(b);
            multi.SelectItem(a);
            multi.SelectItem(b);

            var vals = multi.GetSelectedValues();
            Assert.Equal(2, vals.Count);
            Assert.Equal("Alpha, Beta", multi.DisplayText);
        });
    }

    [Fact]
    public void InputOTP_SanitizeAndApplyPaste_HandlesDigitsAlphanumericAndTruncation()
    {
        Assert.Equal("123456", InputOTP.SanitizeInput("12-34 5678", maxLength: 6, digitsOnly: true));
        Assert.Equal("AB12", InputOTP.SanitizeInput("AB-12!@#", maxLength: 4, digitsOnly: false));
        Assert.Equal(string.Empty, InputOTP.SanitizeInput("abc", maxLength: 6, digitsOnly: true));

        RunOnSta(() =>
        {
            var otp = new InputOTP { MaxLength = 6, DigitsOnly = true };
            bool completed = false;
            otp.Completed += (_, _) => completed = true;

            otp.ApplyPaste("987-654");
            Assert.Equal("987654", otp.Value);
            Assert.True(completed);
        });
    }

    [Fact]
    public void Calendar_BuildMonthGrid_Returns42DatesStartingOnFirstDayOfWeek()
    {
        var gridSun = Calendar.BuildMonthGrid(new DateTime(2026, 12, 1), DayOfWeek.Sunday);
        Assert.Equal(42, gridSun.Count);
        Assert.Equal(DayOfWeek.Sunday, gridSun[0].DayOfWeek);
        Assert.Contains(new DateTime(2026, 12, 1), gridSun);
        Assert.Contains(new DateTime(2026, 12, 31), gridSun);

        var gridMon = Calendar.BuildMonthGrid(new DateTime(2026, 12, 1), DayOfWeek.Monday);
        Assert.Equal(42, gridMon.Count);
        Assert.Equal(DayOfWeek.Monday, gridMon[0].DayOfWeek);
    }

    [Fact]
    public void Calendar_SingleMultipleRangeAndDisabledDates_WorkCorrectly()
    {
        RunOnSta(() =>
        {
            var cal = new Calendar
            {
                SelectionMode = CalendarSelectionMode.Single,
                MinDate = new DateTime(2026, 12, 5),
                MaxDate = new DateTime(2026, 12, 25),
                Culture = CultureInfo.InvariantCulture
            };

            Assert.True(cal.IsDateDisabled(new DateTime(2026, 12, 4)));
            Assert.False(cal.IsDateDisabled(new DateTime(2026, 12, 10)));
            Assert.True(cal.IsDateDisabled(new DateTime(2026, 12, 26)));

            // Disabled date is ignored
            cal.SelectDate(new DateTime(2026, 12, 1));
            Assert.Null(cal.SelectedDate);

            // Valid single date
            cal.SelectDate(new DateTime(2026, 12, 10));
            Assert.Equal(new DateTime(2026, 12, 10), cal.SelectedDate);

            // Range mode auto-orders start <= end
            cal.SelectionMode = CalendarSelectionMode.Range;
            cal.SelectDate(new DateTime(2026, 12, 18));
            cal.SelectDate(new DateTime(2026, 12, 12));
            Assert.Equal(new DateTime(2026, 12, 12), cal.SelectedRangeStart);
            Assert.Equal(new DateTime(2026, 12, 18), cal.SelectedRangeEnd);

            // Multiple mode toggles
            cal.SelectionMode = CalendarSelectionMode.Multiple;
            cal.SelectDate(new DateTime(2026, 12, 14));
            cal.SelectDate(new DateTime(2026, 12, 15));
            Assert.Equal(2, cal.SelectedDates.Count);
            cal.SelectDate(new DateTime(2026, 12, 14));
            Assert.Single(cal.SelectedDates);
        });
    }

    [Fact]
    public void DataTable_FilterItems_MatchesAcrossPropertiesCaseInsensitively()
    {
        var rows = new[]
        {
            new SampleTask("TSK-1", "Build Command Palette", "Done", "High"),
            new SampleTask("TSK-2", "Implement Calendar Range", "In Progress", "Medium"),
            new SampleTask("TSK-3", "Add DataTable Virtualization", "Todo", "High")
        };

        Assert.Equal(3, DataTable.FilterItems(rows, "").Count);
        Assert.Equal(2, DataTable.FilterItems(rows, "high").Count);
        Assert.Single(DataTable.FilterItems(rows, "calendar"));
        Assert.Empty(DataTable.FilterItems(rows, "nonexistent"));
    }

    [Fact]
    public void Carousel_NavigationRespectsBoundsAndLoop()
    {
        RunOnSta(() =>
        {
            var carousel = new Carousel { Loop = false };
            carousel.Items.Add(new CarouselItem { Content = "Slide 1" });
            carousel.Items.Add(new CarouselItem { Content = "Slide 2" });
            carousel.Items.Add(new CarouselItem { Content = "Slide 3" });

            Assert.False(carousel.CanGoPrevious);
            Assert.True(carousel.CanGoNext);

            carousel.Next();
            Assert.Equal(1, carousel.SelectedIndex);
            carousel.Next();
            Assert.Equal(2, carousel.SelectedIndex);
            Assert.False(carousel.CanGoNext);

            carousel.Loop = true;
            Assert.True(carousel.CanGoNext);
            carousel.Next();
            Assert.Equal(0, carousel.SelectedIndex);
            carousel.Previous();
            Assert.Equal(2, carousel.SelectedIndex);
        });
    }

    [Fact]
    public void Sidebar_ToggleSwitchesWidthBetweenExpandedAndCollapsed()
    {
        RunOnSta(() =>
        {
            var sb = new Sidebar { ExpandedWidth = 240, CollapsedWidth = 56 };
            sb.Toggle();
            Assert.True(sb.IsCollapsed);
            Assert.Equal(56, sb.Width);

            sb.Toggle();
            Assert.False(sb.IsCollapsed);
            Assert.Equal(240, sb.Width);
        });
    }

    [Fact]
    public void Wave3_AllControlTemplatesInstantiateWithoutError()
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

            // Command
            var cmd = new Command();
            var cmdGroup = new CommandGroup { Header = "Actions" };
            var cmdItem = new CommandItem { Label = "Open", IconKind = SharpIconKind.Search, Shortcut = "Ctrl+K" };
            var cmdSep = new CommandSeparator();
            cmdGroup.Items.Add(cmdItem);
            cmd.Items.Add(cmdGroup);
            cmd.Items.Add(cmdSep);
            VerifyControl(cmd);
            VerifyControl(cmdGroup);
            VerifyControl(cmdItem);
            VerifyControl(cmdSep);

            // Combobox
            var cb = new Combobox();
            var cbItem = new ComboboxItem { Content = "WPF", Value = "wpf", IsSelected = true };
            cb.Items.Add(cbItem);
            VerifyControl(cb);
            VerifyControl(cbItem);

            // InputOTP
            VerifyControl(new InputOTP { MaxLength = 6, GroupSize = 3, Value = "123456" });

            // Calendar & DatePicker
            VerifyControl(new Calendar { SelectedDate = DateTime.Today });
            VerifyControl(new DatePicker { SelectedDate = DateTime.Today, ShowPresets = true });

            // Table
            var table = new Table { Caption = "Invoices", ColumnWidths = "100,*" };
            var hdr = new TableRow();
            hdr.Items.Add(new TableHead { Content = "ID" });
            hdr.Items.Add(new TableHead { Content = "Name" });
            table.HeaderRow = hdr;
            var bodyRow = new TableRow();
            bodyRow.Items.Add(new TableCell { Content = "INV-1" });
            bodyRow.Items.Add(new TableCell { Content = "Pro Plan" });
            table.Items.Add(bodyRow);
            VerifyControl(table);
            VerifyControl(hdr);
            VerifyControl(bodyRow);

            // DataTable
            VerifyControl(new DataTable
            {
                ItemsSource = new[] { new SampleTask("1", "Test", "Done", "High") },
                PageSize = 5
            });

            // Menubar
            var menubar = new Menubar();
            var menu = new MenubarMenu { Header = "File" };
            var mItem = new MenubarItem { Header = "New", IconKind = SharpIconKind.Plus, Shortcut = "Ctrl+N" };
            var mCheck = new MenubarCheckboxItem { Header = "Status Bar", IsChecked = true };
            var mSep = new MenubarSeparator();
            menu.Items.Add(mItem);
            menu.Items.Add(mSep);
            menu.Items.Add(mCheck);
            menubar.Items.Add(menu);
            VerifyControl(menubar);
            VerifyControl(menu);
            VerifyControl(mItem);
            VerifyControl(mCheck);
            VerifyControl(mSep);

            // Sidebar
            var sidebar = new Sidebar { Header = "SharpCN", Footer = "v1.0" };
            var sbGroup = new SidebarGroup { Header = "Main" };
            var sbItem = new SidebarMenuItem { Label = "Home", IconKind = SharpIconKind.Home, BadgeText = "3", IsActive = true };
            sbGroup.Items.Add(sbItem);
            sidebar.Items.Add(sbGroup);
            VerifyControl(sidebar);
            VerifyControl(sbGroup);
            VerifyControl(sbItem);

            // Resizable
            var resGroup = new ResizablePanelGroup { Orientation = Orientation.Horizontal };
            var p1 = new ResizablePanel { DefaultSize = 40, Content = new TextBlock { Text = "Left" } };
            var handle = new ResizableHandle { WithHandle = true };
            var p2 = new ResizablePanel { DefaultSize = 60, Content = new TextBlock { Text = "Right" } };
            resGroup.Items.Add(p1);
            resGroup.Items.Add(handle);
            resGroup.Items.Add(p2);
            VerifyControl(resGroup);
            VerifyControl(p1);
            VerifyControl(handle);
            VerifyControl(p2);

            // Carousel
            var carousel = new Carousel { ShowIndicators = true };
            var slide = new CarouselItem { Content = new TextBlock { Text = "Slide 1" } };
            carousel.Items.Add(slide);
            VerifyControl(carousel);
            VerifyControl(slide);
        });
    }

    [Fact]
    public void Wave3_LivePopupsAndCommandDialogOpenWithoutCrash()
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

            var panel = new StackPanel();
            var cb = new Combobox();
            cb.Items.Add(new ComboboxItem { Content = "Item 1", Value = "1" });
            var dp = new DatePicker();
            var mb = new Menubar();
            var mbMenu = new MenubarMenu { Header = "File" };
            mbMenu.Items.Add(new MenubarItem { Header = "New" });
            mb.Items.Add(mbMenu);

            panel.Children.Add(cb);
            panel.Children.Add(dp);
            panel.Children.Add(mb);

            var host = new OverlayHost { Content = panel };
            var win = new Window
            {
                Content = host,
                Width = 600,
                Height = 450,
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

                cb.IsOpen = true;
                Pump();
                cb.IsOpen = false;

                dp.IsOpen = true;
                Pump();
                dp.IsOpen = false;

                mbMenu.IsOpen = true;
                Pump();
                mbMenu.IsOpen = false;

                var cmd = new Command();
                var item = new CommandItem { Label = "Settings", Value = "settings" };
                cmd.Items.Add(item);

                var dlgTask = CommandDialog.ShowAsync(cmd, host);
                Pump();
                Assert.True(cmd.InvokeActiveItem());
                Pump();
                Assert.True(dlgTask.Wait(TimeSpan.FromSeconds(2)));
                Assert.Same(item, dlgTask.Result);
            }
            finally
            {
                win.Close();
            }
        });
    }
}
