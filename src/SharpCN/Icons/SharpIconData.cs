using System.Collections.Concurrent;
using System.Windows.Media;

namespace SharpCN.Icons;

/// <summary>
/// Stores frozen Lucide-compatible 24x24 <see cref="Geometry"/> definitions for <see cref="SharpIconKind"/>.
/// </summary>
public static class SharpIconData
{
    private static readonly ConcurrentDictionary<SharpIconKind, Geometry> GeometryCache = new();

    private static readonly Dictionary<SharpIconKind, string> PathStrings = new()
    {
        [SharpIconKind.Check] = "M20 6 9 17 4 12",
        [SharpIconKind.X] = "M18 6 6 18 M6 6 18 18",
        [SharpIconKind.Plus] = "M5 12 H19 M12 5 V19",
        [SharpIconKind.Minus] = "M5 12 H19",
        [SharpIconKind.ChevronDown] = "M6 9 12 15 18 9",
        [SharpIconKind.ChevronUp] = "M18 15 12 9 6 15",
        [SharpIconKind.ChevronLeft] = "M15 18 9 12 15 6",
        [SharpIconKind.ChevronRight] = "M9 18 15 12 9 6",
        [SharpIconKind.ChevronsUpDown] = "M7 15 12 20 17 15 M7 9 12 4 17 9",
        [SharpIconKind.ChevronsLeft] = "M11 17 6 12 11 7 M18 17 13 12 18 7",
        [SharpIconKind.ChevronsRight] = "M6 17 11 12 6 7 M13 17 18 12 13 7",
        [SharpIconKind.Search] = "M19 11 A8 8 0 1 1 3 11 A8 8 0 1 1 19 11 Z M21 21 16.65 16.65",
        [SharpIconKind.Calendar] = "M8 2 V6 M16 2 V6 M3 10 H21 M5 4 H19 A2 2 0 0 1 21 6 V20 A2 2 0 0 1 19 22 H5 A2 2 0 0 1 3 20 V6 A2 2 0 0 1 5 4 Z",
        [SharpIconKind.Clock] = "M22 12 A10 10 0 1 1 2 12 A10 10 0 1 1 22 12 Z M12 6 V12 L16 14",
        [SharpIconKind.Sun] = "M16 12 A4 4 0 1 1 8 12 A4 4 0 1 1 16 12 Z M12 2 V4 M12 20 V22 M4.93 4.93 6.34 6.34 M17.66 17.66 19.07 19.07 M2 12 H4 M20 12 H22 M6.34 17.66 4.93 19.07 M19.07 4.93 17.66 6.34",
        [SharpIconKind.Moon] = "M12 3 A6 6 0 0 0 21 12 A9 9 0 1 1 12 3 Z",
        [SharpIconKind.Monitor] = "M4 3 H20 A2 2 0 0 1 22 5 V15 A2 2 0 0 1 20 17 H4 A2 2 0 0 1 2 15 V5 A2 2 0 0 1 4 3 Z M8 21 H16 M12 17 V21",
        [SharpIconKind.Eye] = "M2 12 C4.5 7 8 5 12 5 C16 5 19.5 7 22 12 C19.5 17 16 19 12 19 C8 19 4.5 17 2 12 Z M15 12 A3 3 0 1 1 9 12 A3 3 0 1 1 15 12 Z",
        [SharpIconKind.EyeOff] = "M9.88 9.88 A3 3 0 1 0 14.12 14.12 M10.73 5.08 A10.43 10.43 0 0 1 12 5 C16 5 19.5 7 22 12 A13.16 13.16 0 0 1 19.16 15.86 M6.61 6.61 A13.53 13.53 0 0 0 2 12 C4.5 17 8 19 12 19 A9.74 9.74 0 0 0 17.39 17.39 M2 2 22 22",
        [SharpIconKind.Copy] = "M10 8 H20 A2 2 0 0 1 22 10 V20 A2 2 0 0 1 20 22 H10 A2 2 0 0 1 8 20 V10 A2 2 0 0 1 10 8 Z M4 16 C2.9 16 2 15.1 2 14 V4 C2 2.9 2.9 2 4 2 H14 C15.1 2 16 2.9 16 4",
        [SharpIconKind.ClipboardCheck] = "M9 2 H15 A1 1 0 0 1 16 3 V5 A1 1 0 0 1 15 6 H9 A1 1 0 0 1 8 5 V3 A1 1 0 0 1 9 2 Z M16 4 H18 A2 2 0 0 1 20 6 V20 A2 2 0 0 1 18 22 H6 A2 2 0 0 1 4 20 V6 A2 2 0 0 1 6 4 H8 M9 14 11 16 15 12",
        [SharpIconKind.AlertCircle] = "M22 12 A10 10 0 1 1 2 12 A10 10 0 1 1 22 12 Z M12 8 V12 M12 16 H12.01",
        [SharpIconKind.Info] = "M22 12 A10 10 0 1 1 2 12 A10 10 0 1 1 22 12 Z M12 16 V12 M12 8 H12.01",
        [SharpIconKind.CheckCircle2] = "M22 12 A10 10 0 1 1 2 12 A10 10 0 1 1 22 12 Z M9 12 11 14 15 10",
        [SharpIconKind.TriangleAlert] = "M10.29 3.86 1.82 18 A2 2 0 0 0 3.53 21 H20.47 A2 2 0 0 0 22.18 18 L13.71 3.86 A2 2 0 0 0 10.29 3.86 Z M12 9 V13 M12 17 H12.01",
        [SharpIconKind.Loader2] = "M21 12 A9 9 0 1 1 15.79 3.83",
        [SharpIconKind.PanelLeft] = "M5 3 H19 A2 2 0 0 1 21 5 V19 A2 2 0 0 1 19 21 H5 A2 2 0 0 1 3 19 V5 A2 2 0 0 1 5 3 Z M9 3 V21",
        [SharpIconKind.Menu] = "M4 6 H20 M4 12 H20 M4 18 H20",
        [SharpIconKind.GripVertical] = "M9 5 A1 1 0 1 0 9 5.01 M9 12 A1 1 0 1 0 9 12.01 M9 19 A1 1 0 1 0 9 19.01 M15 5 A1 1 0 1 0 15 5.01 M15 12 A1 1 0 1 0 15 12.01 M15 19 A1 1 0 1 0 15 19.01",
        [SharpIconKind.GripHorizontal] = "M5 9 A1 1 0 1 0 5 9.01 M12 9 A1 1 0 1 0 12 9.01 M19 9 A1 1 0 1 0 19 9.01 M5 15 A1 1 0 1 0 5 15.01 M12 15 A1 1 0 1 0 12 15.01 M19 15 A1 1 0 1 0 19 15.01",
        [SharpIconKind.MoreHorizontal] = "M6 12 A1 1 0 1 0 6 12.01 M12 12 A1 1 0 1 0 12 12.01 M18 12 A1 1 0 1 0 18 12.01",
        [SharpIconKind.MoreVertical] = "M12 6 A1 1 0 1 0 12 6.01 M12 12 A1 1 0 1 0 12 12.01 M12 18 A1 1 0 1 0 12 18.01",
        [SharpIconKind.Settings] = "M12 15 A3 3 0 1 0 12 9 A3 3 0 1 0 12 15 Z M19.4 15 A1.65 1.65 0 0 0 19.73 16.82 L19.79 16.88 A2 2 0 1 1 16.96 19.71 L16.9 19.65 A1.65 1.65 0 0 0 15.08 19.32 A1.65 1.65 0 0 0 14.08 20.83 V21 A2 2 0 1 1 10.08 21 V20.91 A1.65 1.65 0 0 0 9 19.4 A1.65 1.65 0 0 0 7.18 19.73 L7.12 19.79 A2 2 0 1 1 4.29 16.96 L4.35 16.9 A1.65 1.65 0 0 0 4.68 15.08 A1.65 1.65 0 0 0 3.17 14.08 H3 A2 2 0 1 1 3 10.08 H3.09 A1.65 1.65 0 0 0 4.6 9 A1.65 1.65 0 0 0 4.27 7.18 L4.21 7.12 A2 2 0 1 1 7.04 4.29 L7.1 4.35 A1.65 1.65 0 0 0 8.92 4.68 H9 A1.65 1.65 0 0 0 10 3.17 V3 A2 2 0 1 1 14 3 V3.09 A1.65 1.65 0 0 0 15 4.6 A1.65 1.65 0 0 0 16.82 4.27 L16.88 4.21 A2 2 0 1 1 19.71 7.04 L19.65 7.1 A1.65 1.65 0 0 0 19.32 8.92 V9 A1.65 1.65 0 0 0 20.83 10 H21 A2 2 0 1 1 21 14 H20.91 A1.65 1.65 0 0 0 19.4 15 Z",
        [SharpIconKind.SlidersHorizontal] = "M21 4 H14 M10 4 H3 M21 12 H12 M8 12 H3 M21 20 H16 M12 20 H3 M14 2 V6 M8 10 V14 M16 18 V22",
        [SharpIconKind.Palette] = "M12 2 A10 10 0 0 0 2 12 A10 10 0 0 0 12 22 C13.5 22 14.5 21 14.5 19.7 C14.5 19.1 14.3 18.6 14 18.2 C13.7 17.8 13.5 17.3 13.5 16.7 A1.5 1.5 0 0 1 15 15.2 H16.8 A5.2 5.2 0 0 0 22 10 C22 5.58 17.52 2 12 2 Z M6.5 12 A1 1 0 1 0 6.5 12.01 M8.5 7.5 A1 1 0 1 0 8.5 7.51 M13.5 6.5 A1 1 0 1 0 13.5 6.51 M17.5 9.5 A1 1 0 1 0 17.5 9.51",
        [SharpIconKind.Sparkles] = "M12 3 13.9 8.1 19 10 13.9 11.9 12 17 10.1 11.9 5 10 10.1 8.1 12 3 Z M19 3 V6 M17.5 4.5 H20.5 M5 17 V20 M3.5 18.5 H6.5",
        [SharpIconKind.Layers] = "M12 2 2 7 12 12 22 7 12 2 Z M2 17 12 22 22 17 M2 12 12 17 22 12",
        [SharpIconKind.Box] = "M21 8 A2 2 0 0 0 20 6.27 L13 2.27 A2 2 0 0 0 11 2.27 L4 6.27 A2 2 0 0 0 3 8 V16 A2 2 0 0 0 4 17.73 L11 21.73 A2 2 0 0 0 13 21.73 L20 17.73 A2 2 0 0 0 21 16 Z M3.3 7 12 12 20.7 7 M12 22 V12",
        [SharpIconKind.Type] = "M4 7 V4 H20 V7 M9 20 H15 M12 4 V20",
        [SharpIconKind.Home] = "M3 10 12 3 21 10 V20 A1 1 0 0 1 20 21 H15 V14 H9 V21 H4 A1 1 0 0 1 3 20 Z",
        [SharpIconKind.ArrowRight] = "M5 12 H19 M12 5 19 12 12 19",
        [SharpIconKind.ArrowLeft] = "M19 12 H5 M12 19 5 12 12 5",
        [SharpIconKind.ArrowUp] = "M12 19 V5 M5 12 12 5 19 12",
        [SharpIconKind.ArrowDown] = "M12 5 V19 M19 12 12 19 5 12",
        [SharpIconKind.ExternalLink] = "M15 3 H21 V9 M10 14 21 3 M18 13 V19 A2 2 0 0 1 16 21 H5 A2 2 0 0 1 3 19 V8 A2 2 0 0 1 5 6 H11",
        [SharpIconKind.Trash2] = "M3 6 H21 M19 6 V20 A2 2 0 0 1 17 22 H7 A2 2 0 0 1 5 20 V6 M8 6 V4 A2 2 0 0 1 10 2 H14 A2 2 0 0 1 16 4 V6 M10 11 V17 M14 11 V17",
        [SharpIconKind.Square] = "M5 5 H19 V19 H5 Z",
        [SharpIconKind.CopyRestore] = "M8 8 H19 V19 H8 Z M5 16 V5 H16",
        [SharpIconKind.RefreshCw] = "M21 12 A9 9 0 0 0 6 5.3 L3 8 M3 3 V8 H8 M3 12 A9 9 0 0 0 18 18.7 L21 16 M16 16 H21 V21",
        [SharpIconKind.Terminal] = "M4 17 10 11 4 5 M12 19 H20",
        [SharpIconKind.Code] = "M16 18 22 12 16 6 M8 6 2 12 8 18",
        [SharpIconKind.Folder] = "M4 20 H20 A2 2 0 0 0 22 18 V8 A2 2 0 0 0 20 6 H12.07 A2 2 0 0 1 10.4 5.1 L9.6 3.9 A2 2 0 0 0 7.93 3 H4 A2 2 0 0 0 2 5 V18 A2 2 0 0 0 4 20 Z",
        [SharpIconKind.FolderOpen] = "M2 18 V5 A2 2 0 0 1 4 3 H7.93 A2 2 0 0 1 9.6 3.9 L10.4 5.1 A2 2 0 0 0 12.07 6 H19 A2 2 0 0 1 21 8 V10 M2 18 5 10 H22 L19.5 18.5 A2 2 0 0 1 17.58 20 H4 A2 2 0 0 1 2 18 Z",
        [SharpIconKind.File] = "M14 2 H6 A2 2 0 0 0 4 4 V20 A2 2 0 0 0 6 22 H18 A2 2 0 0 0 20 20 V8 Z M14 2 V8 H20",
        [SharpIconKind.Upload] = "M21 15 V19 A2 2 0 0 1 19 21 H5 A2 2 0 0 1 3 19 V15 M17 8 12 3 7 8 M12 3 V15",
        [SharpIconKind.Keyboard] = "M4 5 H20 A2 2 0 0 1 22 7 V17 A2 2 0 0 1 20 19 H4 A2 2 0 0 1 2 17 V7 A2 2 0 0 1 4 5 Z M6 9 H6.01 M10 9 H10.01 M14 9 H14.01 M18 9 H18.01 M8 13 H8.01 M12 13 H12.01 M16 13 H16.01 M7 16 H17",
        [SharpIconKind.Lock] = "M5 11 H19 A2 2 0 0 1 21 13 V20 A2 2 0 0 1 19 22 H5 A2 2 0 0 1 3 20 V13 A2 2 0 0 1 5 11 Z M7 11 V7 A5 5 0 0 1 17 7 V11",
        [SharpIconKind.LockOpen] = "M5 11 H19 A2 2 0 0 1 21 13 V20 A2 2 0 0 1 19 22 H5 A2 2 0 0 1 3 20 V13 A2 2 0 0 1 5 11 Z M7 11 V7 A5 5 0 0 1 16.9 6"
    };

    /// <summary>
    /// Gets the frozen <see cref="Geometry"/> for the specified <paramref name="kind"/>,
    /// or <see langword="null"/> for <see cref="SharpIconKind.None"/>.
    /// </summary>
    public static Geometry? GetGeometry(SharpIconKind kind)
    {
        if (kind == SharpIconKind.None)
        {
            return null;
        }

        return GeometryCache.GetOrAdd(kind, static k =>
        {
            if (!PathStrings.TryGetValue(k, out string? data))
            {
                return Geometry.Empty;
            }

            Geometry geom = Geometry.Parse(data);
            if (geom.CanFreeze)
            {
                geom.Freeze();
            }

            return geom;
        });
    }

    /// <summary>
    /// Gets all available non-empty <see cref="SharpIconKind"/> values.
    /// </summary>
    public static IReadOnlyList<SharpIconKind> AllKinds { get; } =
        Enum.GetValues<SharpIconKind>().Where(k => k != SharpIconKind.None).ToArray();
}
