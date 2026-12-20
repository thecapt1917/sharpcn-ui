# SharpCN-UI Developer Guide

Comprehensive, concise technical reference for developing, theming, extending, and releasing **SharpCN-UI** — a zero-third-party-dependency `shadcn/ui`-inspired WPF component library for `.NET 10` (`net10.0-windows`).

## 1. Architecture & Solution Layout

| Project | Path | Purpose | External NuGet Deps |
| --- | --- | --- | --- |
| **SharpCN** | `src/SharpCN` | Core controls, theming engine, motion/clip primitives, built-in icons | **0** |
| **SharpCN.Icons** | `src/SharpCN.Icons` | Optional expanded Lucide vector icon pack (120 icons) | **0** |
| **SharpCN.Gallery** | `src/SharpCN.Gallery` | Interactive showcase app with live Theme Customizer & `Ctrl+K` palette | Project refs only |
| **SharpCN.Tests** | `tests/SharpCN.Tests` | xUnit STA test suite (`137` tests) with deterministic `WpfTestBootstrap` | xUnit / Test SDK |

### Core Namespaces (`xmlns:sh="urn:sharpcn"`)

- `SharpCN.Controls` — 50+ WPF controls (`Button`, `Input`, `Select`, `DataTable`, `Toaster`, `SharpWindow`, `DocumentTabs`, `PropertyGrid`, etc.)
- `SharpCN.Theming` — `SharpThemeDictionary`, `ThemeManager`, `SharpThemeMode`, `BaseColorPreset`, `AccentColorPreset`, `SharpDensity`, `SharpTheme`, `SharpColorTokens`, `CssThemeParser`
- `SharpCN.Primitives` — `MotionHelper`, `RoundedClipHelper`, `FocusRingHelper`, `SharpPopup`, `OverlayHost`
- `SharpCN.Icons` — Built-in core `Icon` (`SharpIconKind`) and optional `LucideIcon` (`LucideIconKind` in `SharpCN.Icons`)
- `SharpCN.Converters` — Zero-dependency value converters (`CornerRadiusClampConverter`, `BooleanToVisibilityConverter`, `NullToVisibilityConverter`, etc.)

## 2. Quick Start Integration

### Register `SharpThemeDictionary` in `App.xaml`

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

### Root Window with `OverlayHost`

Wrap your window content inside `<sh:OverlayHost>` so `Dialog`, `AlertDialog`, `Sheet`, `Command`, and `ToastService` render on top of the active window without z-index conflicts:

```xml
<sh:SharpWindow x:Class="MyApp.MainWindow"
                xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                xmlns:sh="urn:sharpcn"
                Title="Workspace"
                Width="1024"
                Height="680">
  <sh:OverlayHost>
    <!-- Application content -->
  </sh:OverlayHost>
</sh:SharpWindow>
```

## 3. Theming, Density & Design Tokens

All control templates bind via `{DynamicResource ...}` so theme, accent, radius, and density updates take effect live without restarting the application.

### Runtime Switching (`ThemeManager`)

```csharp
using SharpCN.Theming;

ThemeManager.SetMode(SharpThemeMode.Dark);          // Light, Dark, System
ThemeManager.SetBaseColor(BaseColorPreset.Zinc);    // Neutral, Slate, Zinc, Gray, Stone
ThemeManager.SetAccentColor(AccentColorPreset.Blue);
ThemeManager.SetDensity(SharpDensity.Compact);      // Default, Compact
ThemeManager.SetRadius(8);                          // 0..16 px

// Custom palettes: build any SharpTheme and apply it (IsCustomTheme becomes true;
// SetBaseColor/SetAccentColor/ResetToBuiltIn replace it again).
var baseTheme = BuiltInThemes.GetTheme();
ThemeManager.ApplyTheme(new SharpTheme(
    "Brand",
    baseTheme.Light with { Primary = ColorMath.FromOklch(0.55, 0.20, 150) },
    baseTheme.Dark with { Primary = ColorMath.FromOklch(0.70, 0.17, 150) },
    baseRadius: 8));

// Or apply a shadcn/ui CSS snippet (:root / .dark); omitted tokens keep the active theme.
ThemeManager.ApplyCssTheme(":root { --primary: oklch(0.55 0.2 150); }", "Brand CSS");
```

> **Note:** SharpCN intentionally uses `SharpThemeMode` (not `ThemeMode`) to avoid `CS0104` ambiguity with `.NET 10` WPF's built-in `System.Windows.ThemeMode`.

### Key Resource Tokens

| Category | Resource Keys |
| --- | --- |
| **Surfaces** | `Sh.Brush.Background`, `Sh.Brush.Card`, `Sh.Brush.Popover`, `Sh.Brush.Muted`, `Sh.Brush.Sidebar` |
| **Foregrounds** | `Sh.Brush.Foreground`, `Sh.Brush.MutedForeground`, `Sh.Brush.PrimaryForeground`, `Sh.Brush.AccentForeground` |
| **Semantic & Accent** | `Sh.Brush.Primary`, `Sh.Brush.PrimaryHover`, `Sh.Brush.Secondary`, `Sh.Brush.Accent`, `Sh.Brush.Destructive`, `Sh.Brush.Border`, `Sh.Brush.Input`, `Sh.Brush.Ring` |
| **Radius** | `Sh.Radius.Xs`, `Sh.Radius.Sm`, `Sh.Radius.Md`, `Sh.Radius.Lg`, `Sh.Radius.Xl`, `Sh.Radius.Full` |
| **Density** | `Sh.Density.ControlHeight`, `Sh.Density.ControlPadding`, `Sh.Density.ButtonPadding` |
| **Typography & Shadows** | `Sh.Font.Sans`, `Sh.Font.Mono`, `Sh.Text.Xs`–`Sh.Text.Base`, `Sh.Shadow.Xs`–`Sh.Shadow.Md` |

## 4. Motion & Visual Primitives

### Smooth GPU Hover & Press (`MotionHelper`)

Instead of mutating `Background` directly in `IsMouseOver` triggers (which snaps instantly and breaks `DynamicResource` animation), SharpCN animates an overlay `Border`'s `Opacity` on the GPU composition thread:

```xml
<Grid>
  <Border x:Name="PART_HoverOverlay"
          Background="{DynamicResource Sh.Brush.Accent}"
          CornerRadius="{TemplateBinding CornerRadius}"
          Opacity="0"
          primitives:MotionHelper.HoverOpacity="1.0"
          IsHitTestVisible="False" />
  <ContentPresenter />
</Grid>
```

```xml
<ControlTemplate.Triggers>
  <Trigger Property="IsMouseOver" Value="True">
    <Setter TargetName="PART_HoverOverlay" Property="primitives:MotionHelper.IsHoverActive" Value="True" />
  </Trigger>
  <Trigger Property="IsPressed" Value="True">
    <Setter TargetName="PART_Border" Property="primitives:MotionHelper.IsPressedTranslateActive" Value="True" />
  </Trigger>
</ControlTemplate.Triggers>
```

| Primitive / Constant | Behavior |
| --- | --- |
| `MotionHelper.IsHoverActive` | Fades overlay `Opacity` (`200ms` in / `260ms` out, frozen `SineEase` `EaseOut`) |
| `MotionHelper.HoverOpacity` | Optional target opacity (`0.0`–`1.0`, default `1.0`) for subtle overlays |
| `MotionHelper.IsPressedTranslateActive` | Translates `Y` down `2px` on press (`80ms`) and returns to `0px` on release (`110ms`) |
| `MotionHelper.DurationToast` / `EaseSonner` | `400ms` frozen `QuarticEase` (`EaseOut`) for Sonner-style Toast entrance, expand, and collapse |
| `MotionHelper.AttachTransientCache` | Applies a shared frozen `BitmapCache` (`EnableClearType = true`) during motion and clears it at rest |
| `MotionHelper.IsReducedMotionEnabled` | Automatically mirrors Windows `SystemParameters.ClientAreaAnimation` |

### Pixel-Precise Rounded Clipping (`RoundedClipHelper`)

WPF's `Border.ClipToBounds="True"` only clips to a rectangular box, causing child backgrounds to bleed over rounded corners. Attach `RoundedClipHelper.ClipToRoundedCorners="True"` on any zero-padding rounded `Border`:

```xml
<Border BorderBrush="{DynamicResource Sh.Brush.Border}"
        BorderThickness="1"
        CornerRadius="{DynamicResource Sh.Radius.Md}"
        sh:RoundedClipHelper.ClipToRoundedCorners="True">
  <!-- Child content is clipped to exact inner corner geometry (CornerRadius - BorderThickness) -->
</Border>
```

`RoundedClipHelper` supports both uniform (`RectangleGeometry`) and asymmetric (`StreamGeometry`) corner radii, freezes geometries, and memoizes dimensions (`ClipKey`) to skip redundant allocations.

## 5. Notifications (`ToastService` & `Toaster`)

```csharp
using SharpCN.Controls;

ToastService.Position = ToastPosition.BottomRight;
ToastService.Success("Saved", "Workspace settings updated.");
ToastService.Show(
    title: "Event created",
    description: "Sunday, December 3 at 9:00 AM",
    actionLabel: "Undo",
    onAction: () => { /* revert */ });
```

Toasts automatically stack as a Sonner-style depth deck (`Scale`, `TranslateY`, `Opacity`), expand smoothly on hover, pause all auto-dismiss timers while expanded, and collapse back on pointer leave.

## 6. Coding Standards & Contribution Rules

1. **Zero Third-Party Dependencies:** Never add `<PackageReference>` to `src/SharpCN` or `src/SharpCN.Icons`.
2. **Dynamic Tokens Only:** Always use `{DynamicResource Sh.Brush.*}` / `Sh.Radius.*` / `Sh.Density.*` inside templates; never hardcode static brushes for themeable surfaces.
3. **Freeze Shared `Freezable`s:** Freeze all static brushes, geometries, easing functions, and `BitmapCache` instances.
4. **Smooth Rounded Borders:** On colored rounded borders (`Alert`, circular `Ellipse` thumbs), use `SnapsToDevicePixels="False"` with `UseLayoutRounding="True"` to prevent pixelated corners.
5. **XAML Safety:** Never use `{TemplateBinding ..., Converter=...}` (use `{Binding ..., RelativeSource={RelativeSource TemplatedParent}, Converter=...}`) and never target a `Freezable` with `Setter TargetName="..."` inside a `ControlTemplate`.
6. **Public API Documentation:** All public types and members must have XML doc comments (`<GenerateDocumentationFile>true</GenerateDocumentationFile>`, **0 warnings**).

## 7. Build, Test & Release Commands

```powershell
# Build (Release, must produce 0 warnings and 0 errors)
dotnet build SharpCN.slnx -c Release

# Run full STA test suite (137 tests)
dotnet test SharpCN.slnx -c Release --no-build

# Launch interactive Gallery showcase
dotnet run --project src/SharpCN.Gallery

# Pack NuGet packages (.nupkg + .snupkg) into artifacts/packages/
dotnet pack SharpCN.slnx -c Release --no-build -o artifacts/packages
```

### CI Pipeline

`.github/workflows/ci.yml` runs on `windows-latest` with `.NET 10` on every `push` and `pull_request` to `main`, executing restore, Release build, Release test, NuGet pack, and artifact upload.
