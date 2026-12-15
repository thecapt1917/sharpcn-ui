using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;
using SharpCN.Icons;

namespace SharpCN.Tests;

public class Wave2Batch2CControlsTests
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
    public void Accordion_SingleMode_CollapsesOtherItemsAndRespectsIsCollapsible()
    {
        RunOnSta(() =>
        {
            var accordion = new Accordion
            {
                SelectionMode = AccordionSelectionMode.Single,
                IsCollapsible = true
            };
            var item1 = new AccordionItem { Header = "One", Content = "Body 1" };
            var item2 = new AccordionItem { Header = "Two", Content = "Body 2" };
            accordion.Items.Add(item1);
            accordion.Items.Add(item2);

            item1.Toggle();
            Assert.True(item1.IsExpanded);
            Assert.False(item2.IsExpanded);

            item2.Toggle();
            Assert.False(item1.IsExpanded);
            Assert.True(item2.IsExpanded);

            // Collapsible = true allows collapsing the active item
            item2.Toggle();
            Assert.False(item2.IsExpanded);

            // Collapsible = false prevents collapsing the active item
            accordion.IsCollapsible = false;
            item1.Toggle();
            Assert.True(item1.IsExpanded);
            item1.Toggle();
            Assert.True(item1.IsExpanded);
        });
    }

    [Fact]
    public void Accordion_MultipleMode_AllowsMultipleExpandedItems()
    {
        RunOnSta(() =>
        {
            var accordion = new Accordion { SelectionMode = AccordionSelectionMode.Multiple };
            var item1 = new AccordionItem { Header = "One", Content = "Body 1" };
            var item2 = new AccordionItem { Header = "Two", Content = "Body 2" };
            accordion.Items.Add(item1);
            accordion.Items.Add(item2);

            item1.Toggle();
            item2.Toggle();
            Assert.True(item1.IsExpanded);
            Assert.True(item2.IsExpanded);

            item1.Toggle();
            Assert.False(item1.IsExpanded);
            Assert.True(item2.IsExpanded);
        });
    }

    [Fact]
    public void ToggleGroup_SingleMode_EnforcesExclusiveSelectionAndSyncsSelectedValue()
    {
        RunOnSta(() =>
        {
            var group = new ToggleGroup { SelectionMode = ToggleGroupSelectionMode.Single };
            var left = new ToggleGroupItem { Content = "L", Value = "left" };
            var center = new ToggleGroupItem { Content = "C", Value = "center" };
            var right = new ToggleGroupItem { Content = "R", Value = "right" };
            group.Items.Add(left);
            group.Items.Add(center);
            group.Items.Add(right);

            group.SelectedValue = "center";
            Assert.False(left.IsChecked);
            Assert.True(center.IsChecked);
            Assert.False(right.IsChecked);

            right.IsChecked = true;
            Assert.False(center.IsChecked);
            Assert.True(right.IsChecked);
            Assert.Equal("right", group.SelectedValue);
        });
    }

    [Fact]
    public void ToggleGroup_MultipleMode_TracksMultipleSelectedValues()
    {
        RunOnSta(() =>
        {
            var group = new ToggleGroup { SelectionMode = ToggleGroupSelectionMode.Multiple };
            var bold = new ToggleGroupItem { Content = "B", Value = "bold" };
            var italic = new ToggleGroupItem { Content = "I", Value = "italic" };
            var underline = new ToggleGroupItem { Content = "U", Value = "underline" };
            group.Items.Add(bold);
            group.Items.Add(italic);
            group.Items.Add(underline);

            bold.IsChecked = true;
            underline.IsChecked = true;

            var selected = group.GetSelectedValues();
            Assert.Equal(2, selected.Count);
            Assert.Contains("bold", selected);
            Assert.Contains("underline", selected);
        });
    }

    [Fact]
    public void Pagination_ComputePages_HandlesSmallStartMiddleAndEndWindows()
    {
        // Small total (<= 7): no ellipses
        var small = Pagination.ComputePages(currentPage: 2, totalPages: 5, siblingCount: 1);
        Assert.Equal(new int?[] { 1, 2, 3, 4, 5 }, small);

        // Start window: right ellipsis only
        var start = Pagination.ComputePages(currentPage: 2, totalPages: 12, siblingCount: 1);
        Assert.Equal(new int?[] { 1, 2, 3, 4, 5, null, 12 }, start);

        // Middle window: both ellipses
        var middle = Pagination.ComputePages(currentPage: 6, totalPages: 12, siblingCount: 1);
        Assert.Equal(new int?[] { 1, null, 5, 6, 7, null, 12 }, middle);

        // End window: left ellipsis only
        var end = Pagination.ComputePages(currentPage: 11, totalPages: 12, siblingCount: 1);
        Assert.Equal(new int?[] { 1, null, 8, 9, 10, 11, 12 }, end);
    }

    [Fact]
    public void Pagination_CoercesCurrentPageWithinBounds()
    {
        RunOnSta(() =>
        {
            var pagination = new Pagination { TotalPages = 10, CurrentPage = 5 };
            Assert.Equal(5, pagination.CurrentPage);

            pagination.CurrentPage = 99;
            Assert.Equal(10, pagination.CurrentPage);

            pagination.CurrentPage = -3;
            Assert.Equal(1, pagination.CurrentPage);

            pagination.CurrentPage = 8;
            pagination.TotalPages = 4;
            Assert.Equal(4, pagination.CurrentPage);
        });
    }

    [Fact]
    public void Batch2C_AllControlTemplatesInstantiateWithoutError()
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

            var accordion = new Accordion();
            var accItem = new AccordionItem { Header = "FAQ 1", Content = "Answer 1", IsExpanded = true };
            accordion.Items.Add(accItem);
            VerifyControl(accordion);
            VerifyControl(accItem);

            VerifyControl(new Collapsible { Header = "Trigger", Content = "Collapsible Body", IsExpanded = true });
            VerifyControl(new Toggle { Content = "Bold", Variant = ToggleVariant.Outline, Size = ToggleSize.Sm, IsChecked = true });

            var toggleGroup = new ToggleGroup { Variant = ToggleVariant.Outline };
            var tgItem = new ToggleGroupItem { Content = "Center", Value = "center", IsChecked = true };
            toggleGroup.Items.Add(tgItem);
            VerifyControl(toggleGroup);
            VerifyControl(tgItem);

            var breadcrumb = new Breadcrumb();
            var crumb1 = new BreadcrumbItem { Content = "Home" };
            var sep = new BreadcrumbSeparator();
            var ellipsis = new BreadcrumbEllipsis();
            var crumb2 = new BreadcrumbItem { Content = "Navigation", IsCurrent = true };
            breadcrumb.Items.Add(crumb1);
            breadcrumb.Items.Add(sep);
            breadcrumb.Items.Add(ellipsis);
            breadcrumb.Items.Add(crumb2);
            VerifyControl(breadcrumb);
            VerifyControl(crumb1);
            VerifyControl(sep);
            VerifyControl(ellipsis);
            VerifyControl(crumb2);

            VerifyControl(new Pagination { CurrentPage = 5, TotalPages = 12, SiblingCount = 1 });

            var navMenu = new NavigationMenu();
            var navLink = new NavigationMenuLink { Title = "Introduction", Description = "Re-usable WPF components." };
            var navItem = new NavigationMenuItem { Header = "Getting Started", Content = navLink };
            navMenu.Items.Add(navItem);
            VerifyControl(navMenu);
            VerifyControl(navItem);
            VerifyControl(navLink);
        });
    }

    [Fact]
    public void Batch2C_LiveNavigationMenuPopupOpensWithoutCrash()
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

            var navMenu = new NavigationMenu();
            var navItem = new NavigationMenuItem
            {
                Header = "Components",
                ViewportWidth = 360,
                Content = new NavigationMenuLink
                {
                    Title = "Accordion",
                    Description = "A vertically stacked set of interactive headings."
                }
            };
            navMenu.Items.Add(navItem);

            var win = new Window
            {
                Content = navMenu,
                Width = 500,
                Height = 300,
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

                navItem.IsSubmenuOpen = true;
                Pump();
                Assert.True(navItem.IsSubmenuOpen);

                navItem.IsSubmenuOpen = false;
                Pump();
                Assert.False(navItem.IsSubmenuOpen);
            }
            finally
            {
                win.Close();
            }
        });
    }
}
