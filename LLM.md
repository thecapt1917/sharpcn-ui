# SharpCN — Usage Guide (LLM)

`.NET 10` WPF (`net10.0-windows`) · XAML ns `xmlns:sh="urn:sharpcn"` · types: `SharpCN.Controls`, `SharpCN.Theming`, `SharpCN.Primitives`, `SharpCN.Icons`.
Zero transitive deps. `SharpCN.Icons` optional (`xmlns:shi="urn:sharpcn-icons"`, 120 Lucide icons).

## Setup

```powershell
dotnet add package SharpCN          # + SharpCN.Icons optional
```
`csproj`: `<TargetFramework>net10.0-windows</TargetFramework>` + `<UseWPF>true</UseWPF>`.

`App.xaml` (REQUIRED, else unstyled):
```xml
<Application x:Class="MyApp.App" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:sh="urn:sharpcn" StartupUri="MainWindow.xaml">
  <Application.Resources>
    <sh:SharpThemeDictionary Mode="System" BaseColor="Neutral" AccentColor="Default"
                             Density="Default" Radius="8" ApplyImplicitStyles="True"/>
  </Application.Resources>
</Application>
```
- `Mode`: Light|Dark|System · `BaseColor`: Neutral|Slate|Zinc|Gray|Stone · `AccentColor`: Default|Red|Rose|Orange|Green|Blue|Yellow|Violet · `Density`: Default|Compact · `Radius` 0..16 (def 10) · `ApplyImplicitStyles` styles ScrollBar + native ToolTip.
- Only the FIRST `SharpThemeDictionary` sets the initial theme; later ones never reset live theme.

Every window: `SharpWindow` + `OverlayHost` (required for Dialog/AlertDialog/Sheet/Drawer/CommandDialog/ToastService):
```xml
<sh:SharpWindow x:Class="MyApp.MainWindow" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                xmlns:sh="urn:sharpcn" Title="MyApp" Width="960" Height="640">
  <sh:OverlayHost>...</sh:OverlayHost>
</sh:SharpWindow>
```

## Rules

- `Content` is the default content property for most controls (`Button`, `Badge`, `Alert`, `ComboboxItem`, `SelectItem`, `TabItem`, `DocumentTabItem`, ...). Items controls: `Items` (Carousel, ResizablePanelGroup, DropdownMenuItem, TableRow).
- Custom XAML: theme tokens via `{DynamicResource Sh.Brush.*|Sh.Radius.*|Sh.Text.*|Sh.Font.*|Sh.Density.*}` — NEVER hardcode `#hex` or use `StaticResource` for theme brushes. Typography helpers `Style="{StaticResource Sh.Style.Heading1|Heading2|Heading3|Heading4|Muted|Code}"`.
- User content: bg `Sh.Brush.Background`/`Card`, text `Foreground`/`MutedForeground`, border `Sh.Brush.Border`.
- Icons: `<sh:Icon Kind="Search" Size="16"/>` (`SharpIconKind`: Check, X, Plus, Search, Settings, Copy, Code, Folder, FolderOpen, File, Home, Sparkles, Trash2, ChevronDown, Calendar, Palette, Moon, Monitor, ...); Lucide `<shi:LucideIcon Kind="Rocket" Size="16"/>` or `<sh:LucideIcon/>`.
- C# name clashes with `System.Windows.Controls`: `Button`, `Slider`, `Select`, `Calendar`, `DatePicker`, `TreeView`, `Textarea`, `Label` — alias (`using SharpButton = SharpCN.Controls.Button;`).
- `Input`/`Textarea` : TextBox (`Text`), `Checkbox` : CheckBox (`IsThreeState`), `Switch`/`Toggle` : ToggleButton, `Slider` : Slider, `Progress` : ProgressBar, `ScrollArea` : ScrollViewer, `Tabs` : TabControl, `TreeView` : TreeView, `ContextMenu`/`ContextMenuItem` : WPF ContextMenu/MenuItem, `SharpWindow` : Window.
- Placement enum everywhere: `SharpPopupPlacement` = BottomStart|BottomCenter|BottomEnd|TopStart|TopCenter|TopEnd|RightStart|RightCenter|RightEnd|LeftStart|LeftCenter|LeftEnd.

## Controls (props in XAML attribute syntax)

### Inputs & buttons
- `Button`: Variant(Default|Destructive|Outline|Secondary|Ghost|Link), Size(Xs|Sm|Default|Lg|Icon|IconSm|IconLg), IsLoading, Click.
- `ButtonGroup`: Orientation(Horizontal|Vertical) wrapping Buttons.
- `Toggle`: Variant(Default|Outline), Size(Sm|Default|Lg), IsChecked, Content. `ToggleGroup`: SelectionMode(Single|Multiple), Variant, SelectedValue, SelectionChanged + `ToggleGroupItem`(Value, Content, IsChecked).
- `SplitButton`: Content, IconKind, Variant, Size, Command, IsDropDownOpen; children = `DropdownMenuItem`.
- `Badge`: Variant(Default|Secondary|Destructive|Outline), LeadingIcon, TrailingIcon. `Kbd`: Keys("Ctrl+Shift+S"), Size(Sm|Default).
- `Label`: Content, Target="{Binding ElementName=...}".
- `Input`: Placeholder, IsInvalid, IsPassword, IsPasswordRevealed, ShowPasswordToggle, ShowCapsLockIndicator, `Input.LeadingContent`/`TrailingContent`.
- `Textarea`: Placeholder, AutoGrow, IsInvalid.
- `Checkbox`: Content, IsChecked, IsInvalid, IsThreeState. `Switch`: Content, Size(Default|Sm), IsChecked.
- `RadioGroup`: Orientation, SelectedValue, SelectionChanged + `RadioGroupItem`(Value, Content).
- `Slider`: Minimum, Maximum, Value; range: IsRange=True + RangeStart, RangeEnd, RangeChanged.
- `Progress`: Value, IsIndeterminate.
- `NumberBox`: Value, Minimum, Maximum, Step, LargeStep, DecimalPlaces, Prefix, Suffix, ShowSteppers, IsInvalid, ValueChanged.
- `Select`: SelectedValue|SelectedItem (rewritable), SelectedText(read-only), Placeholder, IsDropDownOpen, IsInvalid, MaxDropDownHeight, SelectionChanged + children `SelectItem`(Value, Content), `SelectGroup`(Label), `SelectLabel`, `SelectSeparator`. ItemsSource: matched by `SelectItem.Value`/`Content`.
- `Combobox`: SelectionMode(Single|Multiple), SelectedValue (single; authoritative before containers), IsOpen, DisplayText(read-only), Placeholder, SearchPlaceholder, EmptyText, ShowChips, AllowClear, MaxVisibleChips, SelectionChanged + `ComboboxItem`(Content, Value, IsSelected). Multi: `IsSelected` per item, code `GetSelectedValues()` / `RemoveSelectedItem(item)`; chips render when `ShowChips=True`.
- `Calendar`: SelectionMode(Single|Multiple|Range), SelectedDate, SelectedRangeStart, SelectedRangeEnd, MinDate, MaxDate, FirstDayOfWeek, DisplayMonth, SelectionChanged; `SelectedDates` collection; `DisabledDatePredicate = d => ...`.
- `DatePicker`: SelectionMode(Single|Range), SelectedDate, SelectedRangeStart, SelectedRangeEnd, Placeholder, DateFormat("MMM dd, yyyy"), ShowPresets, DateChanged.
- `TimePicker`: SelectedTime (`TimeSpan?`), Is24Hour, ShowSeconds, MinuteStep, Placeholder, SelectedTimeChanged.
- `ColorPicker`: SelectedColor, ShowAlpha, ShowPresets, PresetColors, SelectedColorChanged.
- `InputOTP`: MaxLength, GroupSize, DigitsOnly, Value, SlotStyle, Completed.
- `TagInput`: Placeholder, MaxTags, AllowDuplicates, Separators; `.Tags`, TagAdded, TagRemoved.
- `ShortcutInput`: Key, Modifiers, RequireModifier, AllowClear, ShortcutChanged.
- `FileDropZone`: AcceptExtensions, AllowMultiple, MaxFileCount, Title, Description, FilesChanged; `.Files`, `BrowseFiles()`.
- `PathPicker`: Mode(OpenFile|SaveFile|OpenFolder), Path, Placeholder, Filter, DialogTitle, ValidateExistence, IsReadOnly, PathChanged.

### Surfaces & layout
- `Card` > `CardHeader`(Title, Description, `CardHeader.Action`), `CardContent`, `CardFooter`.
- `Separator`: Orientation, Thickness. `Avatar`: Source, Fallback, Size(Xs|Sm|Default|Lg|Xl), Shape(Circle|Rounded). `Skeleton`: Width, Height, IsAnimated. `AspectRatio`: Ratio.
- `ScrollArea`: AutoHideScrollBars, CornerRadius (content as child).
- `EmptyState`: Variant(Default|Dashed|Compact), IconKind, Title, Description, `EmptyState.ActionContent`.
- `LoadingOverlay`: IsLoading, Message, SpinnerSize, ScrimOpacity (content child = wrapped area).
- `TransitionContentControl`: Transition(None|Fade|SlideUp|SlideDown|SlideLeft|SlideRight), Duration, SlideDistance, AnimateOnFirstLoad, ResetScrollOnTransition.
- `Alert`: Variant(Default|Destructive|Success|Warning|Info), Title, Description, IconKind, IsClosable, IsOpen, `Alert.ActionContent`, event Closed.
- `Accordion`: SelectionMode(Single|Multiple), IsCollapsible + `AccordionItem`(Header, IsExpanded). `Collapsible`: IsExpanded, `Collapsible.Header`, content.

### Overlays
- `Dialog`: Title, Description, DialogWidth, IsOpen, ShowCloseButton, CloseOnBackdropClick, CloseOnEscape, `Dialog.Footer`, event Closed.
  - Code: `await dlg.ShowAsync(owner)` returns `Close(result)` value (`null` if dismissed); `dlg.Close(result)`. Static: `await Dialog.ShowAsync("Title", content, description: "...", footer: footer, owner: this)`. Declarative: `IsOpen=True` + `ProfileDialog.Close("saved")`.
- `AlertDialog` : Dialog + ConfirmText, CancelText, IsDestructive. Code: `await AlertDialog.ConfirmAsync("Title", "Desc", confirmText: "Delete", cancelText: "Cancel", isDestructive: true, owner: this) => bool`. Declarative with `IsOpen`.
- `Sheet`: Side(Top|Right|Bottom|Left), Title, Description, Footer, IsOpen, ShowCloseButton, CloseOnBackdropClick, CloseOnEscape, `ShowAsync(owner)` / `Close(result)`. `Drawer`: Direction(Bottom|Top|Left|Right), DismissThreshold, ShowHandle, same API (drag-to-dismiss).
- `Popover`: `Popover.Trigger`, Placement, PopoverWidth, SideOffset, AlignOffset, IsOpen. `Tooltip`: Text, Placement, DelayMs, SideOffset, IsOpen, content = trigger. `HoverCard`: `HoverCard.Trigger`, Placement, OpenDelayMs, CloseDelayMs, CardWidth, SideOffset, IsOpen.
- `DropdownMenu`: `DropdownMenu.Trigger`, Placement, MinMenuWidth, SideOffset, IsOpen + children: `DropdownMenuLabel`, `DropdownMenuSeparator`, `DropdownMenuItem`(Header, IconKind, Shortcut, IsDestructive, Command, nested children = submenu), `DropdownMenuCheckboxItem`(Header, IsChecked, Shortcut), `DropdownMenuRadioGroup`(SelectedValue, SelectionChanged) > `DropdownMenuRadioItem`(Header, Value, IsChecked).
- `ContextMenu` (attach to `Border.ContextMenu`): children `ContextMenuLabel`, `ContextMenuSeparator`, `ContextMenuItem`(Header, IconKind, Shortcut, IsDestructive, IsCheckable/IsChecked).
- `Menubar` > `MenubarMenu`(Header) > `MenubarItem`(Header, IconKind, Shortcut, IsDestructive), `MenubarCheckboxItem`(Header, IsChecked, Shortcut; CheckedChanged), `MenubarSeparator`.
- `NavigationMenu` > `NavigationMenuItem`(Header, ViewportWidth, Click) > `NavigationMenuLink`(Title, Description, Click).
- `Command`: Placeholder, EmptyText, SearchText, ItemSelected event; children `CommandGroup`(Header) > `CommandItem`(Label, Keywords, IconKind, Shortcut), `CommandSeparator`. Code: `SearchText`, `ApplyFilter(q)`, `MoveSelection(d)`, `InvokeActiveItem()`, `FocusSearch()`. Modal: `CommandItem? picked = await CommandDialog.ShowAsync(cmd, owner: overlayHost)` (needs `OverlayHost`).

### Toast
```csharp
ToastService.Success|Info|Warning|Error(title, desc?, actionLabel?, onAction?, durationMs?, owner?) // also Show(title, desc, ToastVariant, ...)
ToastService.Position = ToastPosition.BottomRight; // BottomRight|BottomLeft|BottomCenter|TopRight|TopLeft|TopCenter
ToastService.MaxVisible = 5; ToastService.Dismiss(id); ToastService.DismissAll();
```
`Toaster` auto-attached to nearest/default `OverlayHost`; pass `owner:` (element inside window) if needed.

### Navigation
- `Tabs`: Variant(Default|Line), CornerRadius + `TabItem`(Header, IsEnabled).
- `Breadcrumb` + `BreadcrumbItem`(Content, IsCurrent, Click), `BreadcrumbSeparator`, `BreadcrumbEllipsis`.
- `Pagination`: CurrentPage, TotalPages, SiblingCount, PageChanged.
- `Stepper`: ActiveStepIndex, Orientation, AllowStepClick, ActiveStepChanged + `StepperItem`(Title, Description, IconKind, Status(Pending|Active|Completed|Error), HasError).

### Data, workspace, desktop
- `DataTable`: ItemsSource (`IEnumerable`, plain CLR objects), PageSize, FilterText, FilterPlaceholder, ShowSearch, ShowPagination, FilterDebounceMs, SelectedItem, CurrentPage. Code: `ApplySort("Prop", ListSortDirection.Ascending)`, `SetColumnVisibility("Prop", false)`, `IsColumnVisible`, `FilteredCount`. Auto-generates columns.
- `Table`: Caption, ColumnWidths("120,*,120"), `Table.HeaderRow`/`FooterRow` + `TableRow` > `TableHead`/`TableCell` (Content).
- `TreeView` > `TreeViewItem`(Header, IconKind, ExpandedIconKind, IsExpanded, BadgeText, children).
- `PropertyGrid`: SelectedObject, ShowSearchBox, ShowCategories, ShowDescription, PropertyValueChanged. Reflects public read/write props; honors `[Category]`, `[DisplayName]`, `[Description]`, `[ReadOnly(true)]`, `[Browsable(false)]`.
- `LogViewer`: ItemsSource (`ObservableCollection<LogEntry>`), ShowToolbar, ShowTimestamp, AutoScroll, WrapText, MinimumLevel(LogLevel), SearchText, SearchDebounceMs, ClearRequested, CopyLogsToClipboard(), ScrollToBottom(). `new LogEntry(level, message, source?, timestamp?)`; `LogLevel`: Trace|Debug|Info|Warning|Error.
- `Carousel`(Loop, ShowIndicators, Orientation, SelectedIndex, SlideChanged; `Items` collection / `CarouselItem`, `Next()`, `Previous()`) · `ResizablePanelGroup`(Orientation) > `ResizablePanel`(DefaultSize, MinSize, MaxSize) + `ResizableHandle`(WithHandle).
- `Sidebar`: ExpandedWidth, CollapsedWidth, IsCollapsed, EnableKeyboardShortcut, `Sidebar.Header`/`Footer`; children `SidebarGroup`(Header) > `SidebarMenuItem`(Label, IconKind, BadgeText, BadgeVariant, IsActive, Click).
- `SharpWindow`: ShowTitleBar, TitleBarHeight, `TitleBarContent`, `TitleBarRightContent`, UseSystemCornerPreference, SyncDwmBorder.
- `ToolBar`: Orientation, CornerRadius, `ToolBar.OverflowItems`, `ToolBarSeparator`. `StatusBar` + `StatusBarItem`(Content, IconKind, IsInteractive, Click, Dock=Left|Right) + `StatusBarSeparator`(Dock).
- `DocumentTabs`: ShowAddButton, AllowDragReorder, AddTabRequested, TabClosed, TabReordered + `DocumentTabItem`(Header, IconKind, IsDirty, IsPinned, IsClosable).

### Charts
- `BarChart`: ShowGridLines, ShowLegend, ShowTooltip, ValueFormat, BarCornerRadius, `Points`|`Series`.
- `LineChart`: + ShowArea, StrokeThickness. `DonutChart`: + InnerRadiusRatio, CenterLabel.
- Code: `chart.Series = [ new ChartSeries("Name", [ new ChartDataPoint("Jan", 420) ]) ];` single-series `chart.Points = [ new ChartDataPoint("A", 10) ]`. `ChartDataPoint(label, value, brush?)` overrides `Sh.Brush.Chart1..Chart5`.

## Runtime theming

```csharp
using SharpCN.Theming;
ThemeManager.SetMode(SharpThemeMode.Dark);        // Light|Dark|System
ThemeManager.ToggleMode();
ThemeManager.SetBaseColor(BaseColorPreset.Zinc);  // Neutral|Slate|Zinc|Gray|Stone
ThemeManager.SetAccentColor(AccentColorPreset.Blue); // 8 presets
ThemeManager.SetDensity(SharpDensity.Compact);    // Default|Compact
ThemeManager.SetRadius(8);                        // 0..16
ThemeManager.Apply(mode: ..., baseColor: ..., accentColor: ..., radius: ..., density: ...); // batch, 1 ThemeChanged
// state: Mode, IsDark, BaseColor, AccentColor, Radius, Density, IsCustomTheme, CurrentTheme, ActiveTokens
var baseTheme = BuiltInThemes.GetTheme();
ThemeManager.ApplyTheme(new SharpTheme("Brand",
    baseTheme.Light with { Primary = ColorMath.FromOklch(0.55, 0.20, 150) },
    baseTheme.Dark  with { Primary = ColorMath.FromOklch(0.70, 0.17, 150) }, baseRadius: 8));
var r = ThemeManager.ApplyCssTheme(":root { --primary: oklch(0.55 0.2 150); --radius: 0.5rem; } .dark { --background: #0a0a0a; }", "Brand");
// r.AppliedLightTokens, r.AppliedDarkTokens, r.Warnings, r.IgnoredVariables
ThemeManager.ResetToBuiltIn();
ThemeManager.ThemeChanged += (_, e) => { /* e.Theme, e.ActiveTokens, e.IsDark, e.BaseRadius, e.Density */ };
```
- `SetBaseColor`/`SetAccentColor` replace custom theme with built-in preset; `SetMode`/`SetRadius`/`SetDensity` keep custom theme.
- CSS selectors: `:root`, `.dark`, combined `:root, .dark`. Tokens: `--background`, `--foreground`, `--card(-foreground)`, `--popover(-foreground)`, `--primary(-foreground)`, `--secondary(-foreground)`, `--muted(-foreground)`, `--accent(-foreground)`, `--destructive(-foreground)`, `--border`, `--input`, `--ring`, `--sidebar*`, `--chart-1..5`, `--radius`. Formats: hex, rgb/rgba, hsl/hsla, oklch.
- Restyle per-app: merge your own `ResourceDictionary` overriding `Sh.Brush.*`, `Sh.Radius.*`, `Sh.Density.*`.

## Primitives

```csharp
using SharpCN.Primitives;
MotionHelper.IsReducedMotionEnabled // !SystemParameters.ClientAreaAnimation
MotionHelper.DurationFast / DurationNormal / DurationSlow
RoundedClipHelper.SetClipToRoundedCorners(el, true); // XAML: sh:RoundedClipHelper.ClipToRoundedCorners="True"
```
`SharpPopup` (Popup): PlacementTarget, PlacementMode(SharpPopupPlacement), SideOffset, AlignOffset, IsClickThrough; child = popup content. `OverlayHost.GetFor(el)` / `OverlayHost.GetDefault()`.

## Gotchas

- No `SharpThemeDictionary` in App.xaml → unstyled. Overlay outside `OverlayHost` → won't open.
- `StaticResource` or `#hex` for theme brushes → breaks live switching; use `DynamicResource`.
- `Dialog.Close` before awaiting `ShowAsync` → result lost.
- `ApplyTheme` then `SetBaseColor` → custom palette replaced.
- Combobox single mode before containers: set `SelectedValue`, not `ComboboxItem` reference.
- `DropdownMenuCheckboxItem` has no public CheckedChanged event.
- `DropdownMenuItem` children = submenu (use `Header`), `SelectItem`/`ComboboxItem` use `Content` + `Value`.
- `DataTable` / `PropertyGrid` need plain CLR objects.

## New project checklist
1. `net10.0-windows` + `UseWPF`.
2. `dotnet add package SharpCN` (+ `SharpCN.Icons`).
3. `SharpThemeDictionary` in `App.xaml`.
4. `SharpWindow` > `OverlayHost`.
5. `DynamicResource` tokens for custom styling.
6. `dotnet build` → 0 errors.
