# LLM.md — Guide for AI Agents working on SharpCN

## 1. What this repo is
- **SharpCN** is a shadcn/ui-inspired WPF control library for `.NET 10` (`net10.0-windows`).
- **Hard rule: zero third-party dependencies** in `src/SharpCN` and `src/SharpCN.Icons` (no `<PackageReference>`). Color math, CSS parsing, icons, overlays, and Win32 interop are written in-house on top of BCL + WPF + `[LibraryImport]` P/Invoke.
- Projects in `SharpCN.slnx`:
  - `src/SharpCN` — core controls, theming engine, primitives, built-in icons (~150+ public types).
  - `src/SharpCN.Icons` — optional Lucide icon pack (`LucideIcon`, `LucideIconKind`).
  - `src/SharpCN.Gallery` — showcase app (WinExe, PerMonitorV2 manifest, `IsPackable=false`).
  - `tests/SharpCN.Tests` — xUnit STA test suite (137 tests as of v1.1.0).
- Version is set in `Directory.Build.props` (`VersionPrefix`), currently `1.1.0`.
- XAML namespace: `xmlns:sh="urn:sharpcn"` (registered in `src/SharpCN/Properties/AssemblyInfo.cs`).

## 2. Coding & architecture rules
- **Control pattern**: custom control in `src/SharpCN/Controls/<Name>.cs` + template in `src/SharpCN/Themes/Controls/<Name>.xaml`, merged in `src/SharpCN/Themes/Generic.xaml`.
- Call `DefaultStyleKeyProperty.OverrideMetadata(typeof(X), new FrameworkPropertyMetadata(typeof(X)))` in a static constructor.
- Prefer `DependencyProperty`, `ICommand`, and `RoutedEvent` for MVVM and TwoWay binding compatibility.
- **Theming**: always use `{DynamicResource Sh.Brush.* / Sh.Color.* / Sh.Radius.* / Sh.Font.* / Sh.Shadow.* / Sh.Density.*}` in templates. Never hardcode theme hex colors or use `StaticResource` for theme brushes inside a `ControlTemplate`.
- `Themes/Tokens/DefaultTokens.xaml` must keep a fallback for every `Sh.*` token so the XAML Designer does not crash.
- Freeze `SolidColorBrush`, `StreamGeometry`, `DropShadowEffect`, easing functions and `BitmapCache` created in C# before putting them into resources (unless animated directly).
- **Event cleanup**: any control subscribing to `ThemeManager.ThemeChanged` or OS/window events must unsubscribe on `Unloaded` / `Closed` (or use weak events). If handlers are detached on `Unloaded` because a template part is reused, re-attach them on `Loaded` (see `HoverCard`, `ToastCard`, `RoundedClipHelper`).
- **Reduced motion**: respect `MotionHelper.IsReducedMotionEnabled` (`!SystemParameters.ClientAreaAnimation`). `Icon.IsSpinning` and `LucideIcon.IsSpinning` are coerced off under reduced motion.
- **XML docs**: every public type, enum, member and `DependencyProperty` must have `/// <summary>` docs (`GenerateDocumentationFile=true`, 0 warnings required).
- Use `UseLayoutRounding="True"` and `SnapsToDevicePixels="True"` on template roots and `SharpWindow`.
- Keep public API backward compatible; prefer adding attached properties, overrides or optional parameters over breaking signatures.

## 3. Theming engine notes
- `ThemeManager` is static and pushes tokens to all `SharpThemeDictionary` instances (tracked via weak refs). `SharpThemeDictionary` is registered in `App.xaml`.
- `SharpThemeDictionary.EndInit()` only applies the initial configuration for the **first** dictionary; later dictionaries must not reset the app's live theme.
- `ThemeManager.ApplyAll()` marshals to the WPF UI dispatcher only when called from a non-STA background thread. Calls from a thread with its own STA dispatcher (tests) run directly.
- `SharpPopup` keeps `StaysOpen=false` as **metadata default** via `OverrideMetadata` (not a constructor local value) so template attributes like `StaysOpen="True"` (Tooltip wrapper) actually win.
- `ThemeManager.Apply(...)` is the batched API (mode/baseColor/accentColor/radius/density) raising `ThemeChanged` once.

## 4. Testing rules (important)
- Tests live in `tests/SharpCN.Tests` and use plain xUnit (no WPF test framework).
- Most tests run in a helper `RunOnSta(Action)` creating an STA thread; `WpfTestBootstrap` has a `[ModuleInitializer]` that initializes `pack://` URI support.
- **Do not open real `Window` instances in new tests.** Use `control.Resources.MergedDictionaries.Add(generic); control.ApplyTemplate(); control.Measure(...); control.Arrange(...);` instead, and `FakePresentationSource` where a `PresentationSource` is needed. Opening real windows in test threads caused the test host to hang in the past.
- **Keep suite serialized**: `WpfTestBootstrap.cs` declares `[assembly: CollectionBehavior(DisableTestParallelization = true)]` because tests mutate global `Application`/`ThemeManager` state. Do not remove it.
- Any test asserting animated opacity/durations must account for CI runners where `MotionHelper.IsReducedMotionEnabled` is true (check `TransitionContentControl_FirstLoadAnimationStartsAfterTemplateApplied`).
- When asserting `ThemeManager` changes, always restore defaults (`Light`, `Neutral`, `Default`, radius 10, `SharpDensity.Default`) in a `finally` block.
- `dotnet build SharpCN.slnx -c Release` must stay at **0 warnings / 0 errors**.

## 5. Commands
```powershell
# Full build (must be 0 warnings, 0 errors)
dotnet build SharpCN.slnx -c Release

# Run tests
dotnet test SharpCN.slnx -c Release --no-build

# Run Gallery for visual QA
dotnet run --project src/SharpCN.Gallery

# Pack NuGet packages to artifacts/packages
dotnet pack SharpCN.slnx -c Release --no-build -o artifacts/packages
```

## 6. CI & release
- `.github/workflows/ci.yml`: restore, Release build, test, pack, upload NuGet artifacts on push/PR to `main`.
- `.github/workflows/release.yml` (triggered by tag `v*`): restore, build/test/pack, **publish Gallery** (`win-x64`, framework-dependent) into `artifacts/SharpCN.Gallery-v<ver>-win-x64.zip`, push NuGet via OIDC, then create/update a GitHub Release with `CHANGELOG.md` notes and the Gallery zip attached.
- Release checklist: update `CHANGELOG.md`, bump `Directory.Build.props` `VersionPrefix` and `src/SharpCN.Gallery/app.manifest` version if needed, commit, `git tag -f v<ver>`, push `main` and tag with `--force`.

## 7. Known gotchas / recent fixes
- `DataTable` template root is a `Grid` (`Auto/*/Auto`) so the inner `DataGrid` has bounded height and virtualization works; header template includes `PART_LeftHeaderGripper`/`PART_RightHeaderGripper`.
- `DataTable.FilterItems` / `SortItems` swallow property-getter exceptions; `LogViewer.CopyLogsToClipboard` swallows clipboard `COMException`.
- Data-backed `Combobox`/`Select` selection is synced after popup opens (`OnPopupOpened`), and `Combobox.SelectedValue` is authoritative for single-mode before containers exist.
- `PathPicker` and `LogViewer` debounce filesystem/filter work while loaded (`PathPicker` 250 ms, `LogViewer.SearchDebounceMs` default 150 ms; `DataTable.FilterDebounceMs` default 150 ms).
- `ChartBase` reconciles per-series `Points` subscriptions when the `Series` collection changes.
- `Calendar.SelectedDates` external mutations raise `SelectionChanged`; `SelectDate` does not double-rebuild in Multiple mode.
- `ColorPicker` coerces alpha to 255 when `ShowAlpha=false` for both setter and slider paths.
- Native WPF `ToolTip` implicit style lives in `Themes/Tokens/ImplicitStyles.xaml` (not `Themes/Controls/Tooltip.xaml`, which only holds the `SharpCN.Controls.Tooltip` wrapper style).

## 8. Definition of Done for a control change
1. Build clean: `dotnet build SharpCN.slnx -c Release` → 0 warnings, 0 errors.
2. Non-visual logic covered by tests in `tests/SharpCN.Tests`.
3. Works in Light/Dark and live theme/radius changes.
4. Keyboard navigation works; focus ring only appears for keyboard focus.
5. Gallery page with interactive example + XAML snippet updated (`src/SharpCN.Gallery`).
