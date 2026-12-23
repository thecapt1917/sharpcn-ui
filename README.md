<p align="center">
  <img src="assets/banner.svg" alt="SharpCN-UI — shadcn/ui-inspired components for .NET 10 WPF" width="100%" />
</p>

# SharpCN-UI

[![CI](https://github.com/thecapt1917/sharpcn-ui/actions/workflows/ci.yml/badge.svg)](https://github.com/thecapt1917/sharpcn-ui/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/SharpCN.svg)](https://www.nuget.org/packages/SharpCN)
[![NuGet Downloads](https://img.shields.io/nuget/dt/SharpCN.svg)](https://www.nuget.org/packages/SharpCN)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10.0%20WPF-512BD4.svg)](https://dotnet.microsoft.com/)

**Modern `shadcn/ui`-inspired UI component library for C# WPF (.NET 10+) with zero third-party dependencies.**

SharpCN-UI brings the clean design tokens, live theming, fluid micro-interactions, and keyboard accessibility of `shadcn/ui` natively to Windows Presentation Foundation without pulling in external NuGet packages.

📖 **Full Developer Reference:** See **[DOCS.md](DOCS.md)** for architecture, design tokens, `MotionHelper`, `RoundedClipHelper`, `ToastService`, and contribution rules.

## Preview

<p align="center">
  <img src="https://i.postimg.cc/wMDfDs3D/image.png" alt="SharpCN-UI Preview 1" width="100%" />
</p>

| | |
| :---: | :---: |
| ![SharpCN-UI Preview 2](https://i.postimg.cc/28F96vPh/image2.png) | ![SharpCN-UI Preview 3](https://i.postimg.cc/kMWf1KXC/image.png) |

### Live Demo Gallery

Download the latest **SharpCN.Gallery** desktop showcase from the [Releases page](https://github.com/thecapt1917/sharpcn-ui/releases/latest) (`SharpCN.Gallery-v<version>-win-x64.zip`, requires the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)). It includes every control with live theme customizer, `Ctrl+K` command palette, charts, and workspace demos.

Or run it from source:
```powershell
dotnet run --project src/SharpCN.Gallery
```

## Highlights

- **Zero Third-Party Dependencies:** Both `SharpCN` and `SharpCN.Icons` have zero external `<PackageReference>` dependencies.
- **Full `shadcn/ui` Token Engine:** Live Light / Dark / System mode switching, 5 base palettes (`Neutral`, `Slate`, `Zinc`, `Gray`, `Stone`), 8 accent presets, dynamic `CornerRadius` (`0–16px`), **Density presets** (`Default` / `Compact`), and **Paste CSS Theme** (`:root` / `.dark` HSL, RGB, HEX, OKLCH).
- **Smooth GPU Motion:** Fade-in/out hover overlays (`200ms`/`260ms` `SineEase`), tactile `2px` button press translation, Sonner-style stacked/expandable Toast deck (`400ms` `QuarticEase`), and OS reduced-motion support (`SystemParameters.ClientAreaAnimation`).
- **Pixel-Precise Rounded Clipping:** Built-in `RoundedClipHelper.ClipToRoundedCorners` keeps child surfaces cleanly clipped to inner rounded borders.
- **50+ Production Controls:** Covering inputs, forms, surfaces, overlays, navigation, virtualized data tables, and IDE-style desktop workspace shells.
- **Optional Icon Pack (`SharpCN.Icons`):** 120 crisp vector Lucide icons ready for XAML via `<icons:LucideIcon Kind="..." />`.

## Packages

| Package | NuGet | Description |
| --- | --- | --- |
| [`SharpCN`](https://www.nuget.org/packages/SharpCN) | [![NuGet](https://img.shields.io/nuget/v/SharpCN.svg)](https://www.nuget.org/packages/SharpCN) | Core WPF control library, theming engine, primitives, and built-in core icons |
| [`SharpCN.Icons`](https://www.nuget.org/packages/SharpCN.Icons) | [![NuGet](https://img.shields.io/nuget/v/SharpCN.Icons.svg)](https://www.nuget.org/packages/SharpCN.Icons) | Optional expanded Lucide vector icon pack (120 icons) |

## Quick Start

### 1. Install the package

```powershell
dotnet add package SharpCN
# Optional expanded icon pack:
dotnet add package SharpCN.Icons
```

### 2. Register `SharpThemeDictionary` in `App.xaml`

```xml
<Application x:Class="MyApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:sh="urn:sharpcn"
             StartupUri="MainWindow.xaml">
  <Application.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <sh:SharpThemeDictionary Mode="System"
                                 BaseColor="Neutral"
                                 AccentColor="Default"
                                 Density="Default"
                                 Radius="8"
                                 ApplyImplicitStyles="True" />
      </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
  </Application.Resources>
</Application>
```

### 3. Build your window with `SharpWindow` & `OverlayHost`

```xml
<sh:SharpWindow x:Class="MyApp.MainWindow"
                xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                xmlns:sh="urn:sharpcn"
                Title="My SharpCN App"
                Width="960"
                Height="640">
  <sh:OverlayHost>
    <StackPanel Margin="24" MaxWidth="420">
      <sh:Card>
        <StackPanel>
          <sh:CardHeader Title="Welcome to SharpCN"
                         Description="Zero-dependency shadcn/ui controls for .NET 10 WPF." />
          <sh:CardContent Margin="0,16,0,0">
            <sh:Input Placeholder="Enter your workspace name..." Margin="0,0,0,12" />
            <sh:Button Content="Get Started" Variant="Default" />
          </sh:CardContent>
        </StackPanel>
      </sh:Card>
    </StackPanel>
  </sh:OverlayHost>
</sh:SharpWindow>
```

### 4. Switch themes, accents, or density at runtime

```csharp
using SharpCN.Theming;

ThemeManager.SetMode(SharpThemeMode.Dark);
ThemeManager.SetBaseColor(BaseColorPreset.Zinc);
ThemeManager.SetAccentColor(AccentColorPreset.Blue);
ThemeManager.SetDensity(SharpDensity.Compact);
ThemeManager.SetRadius(8);
```

### Using an AI coding agent?

Copy this prompt into your agent (Claude Code, Cursor, Copilot, OpenCode, Codex, ...) inside your WPF project:

```text
Install and use SharpCN in this project. First read the LLM usage guide:
https://raw.githubusercontent.com/thecapt1917/sharpcn-ui/main/LLM.md

Then:
1. Add the SharpCN NuGet package (dotnet add package SharpCN).
2. Register SharpThemeDictionary in App.xaml.
3. Wrap the main window content in SharpWindow > OverlayHost.
4. Rewrite/build the UI using SharpCN controls and Sh.* DynamicResource tokens, following LLM.md.
```

## Control Catalog

- **Inputs & Forms:** `Button`, `SplitButton`, `Toggle`, `ToggleGroup`, `Input` (with password reveal & Caps Lock indicator), `Textarea`, `Checkbox`, `RadioGroup`, `Switch`, `Slider` (single & range), `Select`, `Combobox` (single, multi-select & removable chips), `NumberBox`, `ColorPicker`, `DatePicker`, `Calendar`, `TimePicker`, `TagInput`, `ShortcutInput`, `FileDropZone`, `PathPicker` (`OpenFile`, `SaveFile`, `OpenFolder`), `FormField`
- **Display & Surfaces:** `Card`, `Badge`, `Kbd`, `Avatar`, `Alert`, `Separator`, `Skeleton`, `Progress`, `LoadingOverlay`, `AspectRatio`, `ScrollArea`, `Accordion`, `Collapsible`, `EmptyState`, `Carousel`
- **Overlays & Navigation:** `SharpWindow`, `OverlayHost`, `SharpPopup`, `Dialog`, `AlertDialog`, `Sheet`, `Popover`, `Tooltip`, `HoverCard`, `DropdownMenu`, `ContextMenu`, `Menubar`, `NavigationMenu`, `Tabs`, `Breadcrumb`, `Pagination`, `Stepper`, `Command` (`Ctrl+K`), `Toaster` & `ToastService`
- **Data, Charts & Desktop Workspace:** `DataTable`, `Table`, `BarChart`, `LineChart`, `DonutChart`, `LogViewer`, `TreeView`, `DocumentTabs`, `Sidebar`, `ResizablePanelGroup`, `ToolBar`, `StatusBar`, `PropertyGrid`

## Building, Testing & Packing

Requires **.NET 10 SDK** on Windows (`net10.0-windows`).

```powershell
# Build all projects
dotnet build SharpCN.slnx -c Release

# Run unit tests
dotnet test SharpCN.slnx -c Release --no-build

# Launch the interactive Showcase Gallery
dotnet run --project src/SharpCN.Gallery

# Create NuGet packages (.nupkg + .snupkg)
dotnet pack SharpCN.slnx -c Release --no-build -o artifacts/packages
```

## Documentation

- **[Developer Guide (`DOCS.md`)](DOCS.md)** — Architecture, resource tokens, GPU hover/press motion (`MotionHelper`), rounded-corner clipping (`RoundedClipHelper`), `ToastService`, and coding standards.
- **[LLM Usage Guide (`LLM.md`)](LLM.md)** — Compact, task-oriented reference for AI coding agents (setup, control cheat sheet, theming API, gotchas).
- **[GitHub Repository](https://github.com/thecapt1917/sharpcn-ui)** — Source code, issues, and releases by [@thecapt1917](https://github.com/thecapt1917).

## License

Released under the [MIT License](LICENSE).
