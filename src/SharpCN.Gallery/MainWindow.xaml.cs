using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SharpCN.Controls;
using SharpCN.Gallery.Controls;
using SharpCN.Gallery.Pages;
using SharpCN.Icons;
using SharpCN.Primitives;
using SharpCN.Theming;

namespace SharpCN.Gallery;

public partial class MainWindow : SharpWindow
{
    private readonly Dictionary<string, UserControl> _pages = new();
    private bool _commandPaletteOpen;

    public MainWindow()
    {
        InitializeComponent();
        ThemeManager.ThemeChanged += OnThemeChanged;
        PreviewKeyDown += OnWindowPreviewKeyDown;
        Closed += (_, _) =>
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            PreviewKeyDown -= OnWindowPreviewKeyDown;
        };

        UpdateThemeIndicators();
        NavigateTo("Overview");
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            e.Handled = true;
            OpenCommandPalette();
        }
    }

    private void OnOpenCommandPaletteClick(object sender, RoutedEventArgs e) => OpenCommandPalette();

    private async void OpenCommandPalette()
    {
        if (_commandPaletteOpen)
        {
            return;
        }

        _commandPaletteOpen = true;
        try
        {
            var cmd = new Command { Placeholder = "Jump to page or run action..." };

            var navGroup = new CommandGroup { Header = "Gallery Pages" };
            navGroup.Items.Add(new CommandItem { Label = "Overview", IconKind = SharpIconKind.Home, Value = "Overview" });
            navGroup.Items.Add(new CommandItem { Label = "Colors & Tokens", IconKind = SharpIconKind.Palette, Value = "Colors" });
            navGroup.Items.Add(new CommandItem { Label = "Typography & Radii", IconKind = SharpIconKind.Type, Value = "Typography" });
            navGroup.Items.Add(new CommandItem { Label = "Core Icons", IconKind = SharpIconKind.Sparkles, Value = "Icons" });
            navGroup.Items.Add(new CommandItem { Label = "Overlay & Popup Primitives", IconKind = SharpIconKind.Layers, Value = "Primitives" });
            navGroup.Items.Add(new CommandItem { Label = "Button & Group", IconKind = SharpIconKind.Box, Value = "Buttons" });
            navGroup.Items.Add(new CommandItem { Label = "Input & Textarea", IconKind = SharpIconKind.Terminal, Value = "Inputs" });
            navGroup.Items.Add(new CommandItem { Label = "Selection & Slider", IconKind = SharpIconKind.SlidersHorizontal, Value = "Selection" });
            navGroup.Items.Add(new CommandItem { Label = "Command, Combobox, OTP & Dates", IconKind = SharpIconKind.Search, Value = "AdvancedInputs" });
            navGroup.Items.Add(new CommandItem { Label = "Desktop Inputs (NumberBox, TimePicker, FileDropZone, TagInput, ShortcutInput, ColorPicker)", IconKind = SharpIconKind.Keyboard, Value = "DesktopInputs" });
            navGroup.Items.Add(new CommandItem { Label = "Card, Badge & Alert", IconKind = SharpIconKind.Layers, Value = "Surfaces" });
            navGroup.Items.Add(new CommandItem { Label = "Select, Tabs & Media", IconKind = SharpIconKind.Layers, Value = "Composite" });
            navGroup.Items.Add(new CommandItem { Label = "Inspector & Flows (PropertyGrid, EmptyState, Stepper, Alert Banner)", IconKind = SharpIconKind.SlidersHorizontal, Value = "InspectorFlows" });
            navGroup.Items.Add(new CommandItem { Label = "Overlays & Toast", IconKind = SharpIconKind.Layers, Value = "Overlays" });
            navGroup.Items.Add(new CommandItem { Label = "Popovers & Menus", IconKind = SharpIconKind.Menu, Value = "Floating" });
            navGroup.Items.Add(new CommandItem { Label = "Disclosure & Nav", IconKind = SharpIconKind.SlidersHorizontal, Value = "Navigation" });
            navGroup.Items.Add(new CommandItem { Label = "DataTable, Menubar, Sidebar & Workspace", IconKind = SharpIconKind.PanelLeft, Value = "WorkspaceData" });
            navGroup.Items.Add(new CommandItem { Label = "Desktop Workspace (TreeView, DocumentTabs, StatusBar, ToolBar, SplitButton)", IconKind = SharpIconKind.FolderOpen, Value = "DesktopWorkspace" });
            navGroup.Items.Add(new CommandItem { Label = "Charts & Desktop Tools (BarChart, LineChart, DonutChart, LogViewer, PathPicker, Kbd, LoadingOverlay)", IconKind = SharpIconKind.Sparkles, Value = "Wave5Showcase" });
            navGroup.Items.Add(new CommandItem { Label = "Example Blocks", IconKind = SharpIconKind.Sparkles, Value = "Examples" });
            navGroup.Items.Add(new CommandItem { Label = "Developer & Project Info", IconKind = SharpIconKind.Info, Value = "DeveloperInfo" });

            var actionGroup = new CommandGroup { Header = "Actions" };
            actionGroup.Items.Add(new CommandItem { Label = "Toggle Light / Dark Mode", IconKind = SharpIconKind.Moon, Value = "__toggle_mode" });
            actionGroup.Items.Add(new CommandItem { Label = "Open Theme Customizer", IconKind = SharpIconKind.Palette, Value = "__customizer" });

            cmd.Items.Add(navGroup);
            cmd.Items.Add(new CommandSeparator());
            cmd.Items.Add(actionGroup);

            CommandItem? picked = await CommandDialog.ShowAsync(cmd, RootOverlayHost);
            if (picked?.Value is string key)
            {
                if (key == "__toggle_mode")
                {
                    ThemeManager.ToggleMode();
                }
                else if (key == "__customizer")
                {
                    OpenThemeCustomizer();
                }
                else
                {
                    NavigateTo(key);
                }
            }
        }
        finally
        {
            _commandPaletteOpen = false;
        }
    }

    public void OpenThemeCustomizer()
    {
        var panel = new ThemeCustomizerPanel { Margin = new Thickness(0, 0, 16, 0) };
        var entry = new OverlayEntry(panel)
        {
            Key = "gallery-theme-customizer",
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            AnimationStyle = OverlayAnimationStyle.SlideRight,
            CloseOnBackdropClick = true,
            CloseOnEscape = true
        };
        panel.CloseRequested += (_, _) => entry.Close();

        _ = RootOverlayHost.ShowAsync(entry);
    }

    private void NavigateTo(string key)
    {
        if (!_pages.TryGetValue(key, out UserControl? page))
        {
            page = key switch
            {
                "Colors" => new ColorsPage(),
                "Typography" => new TypographyPage(),
                "Icons" => new IconsPage(),
                "Primitives" => new PrimitivesPage(),
                "Buttons" => new ButtonsPage(),
                "Surfaces" => new SurfacesPage(),
                "Inputs" => new InputsPage(),
                "Selection" => new SelectionPage(),
                "Composite" => new CompositePage(),
                "Examples" => new ExamplesPage(),
                "Overlays" => new OverlaysPage(),
                "Floating" => new FloatingPage(),
                "Navigation" => new NavigationPage(),
                "AdvancedInputs" => new AdvancedInputsPage(),
                "WorkspaceData" => new WorkspaceDataPage(),
                "DesktopWorkspace" => new DesktopWorkspacePage(),
                "Wave5Showcase" => new Wave5ShowcasePage(),
                "DesktopInputs" => new DesktopInputsPage(),
                "InspectorFlows" => new InspectorFlowsPage(),
                "DeveloperInfo" => new DeveloperInfoPage(),
                _ => new OverviewPage(OpenThemeCustomizer)
            };
            _pages[key] = page;
        }

        if (PageHost is not null)
        {
            PageHost.Content = page;
        }

        SyncActiveSidebarItem(key);
    }

    private void SyncActiveSidebarItem(string key)
    {
        if (AppSidebar is null)
        {
            return;
        }

        foreach (object? obj in AppSidebar.Items)
        {
            if (obj is SidebarGroup group)
            {
                foreach (object? child in group.Items)
                {
                    if (child is SidebarMenuItem item)
                    {
                        item.IsActive = string.Equals(item.Tag as string, key, StringComparison.Ordinal);
                    }
                }
            }
            else if (obj is SidebarMenuItem direct)
            {
                direct.IsActive = string.Equals(direct.Tag as string, key, StringComparison.Ordinal);
            }
        }
    }

    private void OnSidebarItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is SidebarMenuItem { Tag: string key })
        {
            NavigateTo(key);
        }
    }

    private void OnToggleModeClick(object sender, RoutedEventArgs e) => ThemeManager.ToggleMode();

    private void OnOpenCustomizerClick(object sender, RoutedEventArgs e) => OpenThemeCustomizer();

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e) => UpdateThemeIndicators();

    private void UpdateThemeIndicators()
    {
        if (ThemeModeIcon is not null)
        {
            ThemeModeIcon.Kind = ThemeManager.IsDark ? SharpIconKind.Sun : SharpIconKind.Moon;
        }

        if (ActiveThemeSummary is not null)
        {
            string modeLabel = ThemeManager.IsDark ? "Dark" : "Light";
            ActiveThemeSummary.Text = $"{ThemeManager.CurrentTheme.Name} · {modeLabel} · {ThemeManager.Radius:0.#}px · {ThemeManager.Density}";
        }
    }
}
