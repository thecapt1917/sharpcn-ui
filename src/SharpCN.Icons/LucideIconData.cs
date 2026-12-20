using System.Collections.Concurrent;
using System.Windows.Media;

namespace SharpCN.Icons;

/// <summary>
/// Provides cached, frozen 24x24 Lucide vector <see cref="Geometry"/> instances for <see cref="LucideIconKind"/>.
/// </summary>
public static class LucideIconData
{
    private static readonly ConcurrentDictionary<LucideIconKind, Geometry> Cache = new();

    private static readonly IReadOnlyList<LucideIconKind> AllNonEmptyKinds =
        Enum.GetValues<LucideIconKind>().Where(static k => k != LucideIconKind.None).ToArray();

    /// <summary>
    /// Gets all available non-empty <see cref="LucideIconKind"/> values in this icon pack.
    /// </summary>
    public static IReadOnlyList<LucideIconKind> AllKinds => AllNonEmptyKinds;

    /// <summary>
    /// Gets the frozen <see cref="Geometry"/> for the specified <paramref name="kind"/>, or <see langword="null"/> for <see cref="LucideIconKind.None"/>.
    /// </summary>
    public static Geometry? GetGeometry(LucideIconKind kind)
    {
        if (kind == LucideIconKind.None)
        {
            return null;
        }

        return Cache.GetOrAdd(kind, static k =>
        {
            string data = GetPathData(k);
            Geometry geo = Geometry.Parse(data);
            if (geo.CanFreeze)
            {
                geo.Freeze();
            }

            return geo;
        });
    }

    /// <summary>
    /// Gets the raw 24x24 SVG path markup string for the specified <paramref name="kind"/>.
    /// </summary>
    public static string GetPathData(LucideIconKind kind) => kind switch
    {
        // Files & Workspace
        LucideIconKind.FileCode => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M10 13l-2 2 2 2 M14 17l2-2-2-2",
        LucideIconKind.FileJson => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M10 12a1 1 0 0 0-1 1v1a1 1 0 0 1-1 1 1 1 0 0 1 1 1v1a1 1 0 0 0 1 1 M14 18a1 1 0 0 0 1-1v-1a1 1 0 0 1 1-1 1 1 0 0 1-1-1v-1a1 1 0 0 0-1-1",
        LucideIconKind.FileArchive => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M10 12h1 M10 15h1 M10 18h1 M10 9h1",
        LucideIconKind.FileImage => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M9 13a1 1 0 1 0 2 0 1 1 0 1 0-2 0 M20 17l-4-4-7 7",
        LucideIconKind.FileAudio => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M11 18a2 2 0 1 1-2-2h2v-5l4-1v6",
        LucideIconKind.FileVideo => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M10 12l5 3-5 3z",
        LucideIconKind.FileSpreadsheet => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M8 13h8 M8 17h8 M12 11v8",
        LucideIconKind.FilePlus => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M12 18v-6 M9 15h6",
        LucideIconKind.FileMinus => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M9 15h6",
        LucideIconKind.FileCheck => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M9 15l2 2 4-4",
        LucideIconKind.FileWarning => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M12 11v4 M12 18h.01",
        LucideIconKind.FolderPlus => "M4 20h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.93a2 2 0 0 1-1.66-.9l-.82-1.2A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2z M12 10v6 M9 13h6",
        LucideIconKind.FolderSearch => "M4 20h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.93a2 2 0 0 1-1.66-.9l-.82-1.2A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2z M11.5 13.5a2.5 2.5 0 1 0 0-5 2.5 2.5 0 1 0 0 5z M13.5 15.5l2 2",
        LucideIconKind.FolderGit => "M4 20h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.93a2 2 0 0 1-1.66-.9l-.82-1.2A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2z M10 13a2 2 0 1 0 4 0 2 2 0 1 0-4 0 M7 13h3 M14 13h3",
        LucideIconKind.FolderTree => "M3 3v12a2 2 0 0 0 2 2h3 M3 9h5 M13 6h7a1 1 0 0 1 1 1v4a1 1 0 0 1-1 1h-7a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1z M13 15h7a1 1 0 0 1 1 1v4a1 1 0 0 1-1 1h-7a1 1 0 0 1-1-1v-4a1 1 0 0 1 1-1z",
        LucideIconKind.Save => "M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z M17 21v-8H7v8 M7 3v5h8",
        LucideIconKind.SaveAll => "M10 2v3a1 1 0 0 0 1 1h5 M18 18v-6a1 1 0 0 0-1-1h-6a1 1 0 0 0-1 1v6 M18 22H4a2 2 0 0 1-2-2V6 M8 18a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9.17a2 2 0 0 1 1.41.59l2.83 2.83A2 2 0 0 1 22 6.83V16a2 2 0 0 1-2 2z",
        LucideIconKind.HardDrive => "M22 12H2 M5.45 5.11L2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 4H7.24a2 2 0 0 0-1.79 1.11z M6 16h.01 M10 16h.01",
        LucideIconKind.Archive => "M2 4h20v4H2z M4 8v11a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8 M10 12h4",

        // Version Control & Dev
        LucideIconKind.GitBranch => "M6 3v12 M18 9a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M6 21a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M18 9a9 9 0 0 1-9 9",
        LucideIconKind.GitCommit => "M12 15a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M3 12h6 M15 12h6",
        LucideIconKind.GitMerge => "M18 21a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M6 9a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M6 21V9a9 9 0 0 0 9 9",
        LucideIconKind.GitPullRequest => "M18 21a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M6 9a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M13 6h3a2 2 0 0 1 2 2v7 M6 9v12",
        LucideIconKind.GitCompare => "M18 21a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M6 9a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M13 6h3a2 2 0 0 1 2 2v7 M11 18H8a2 2 0 0 1-2-2V9",
        LucideIconKind.GitFork => "M12 18a3 3 0 1 0 0 6 3 3 0 1 0 0-6z M6 3a3 3 0 1 0 0 6 3 3 0 1 0 0-6z M18 3a3 3 0 1 0 0 6 3 3 0 1 0 0-6z M18 9v2a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2V9 M12 13v5",
        LucideIconKind.Bug => "M8 2l1.88 1.88 M14.12 3.88L16 2 M9 7.13v-1a3 3 0 1 1 6 0v1 M12 20c-3.3 0-6-2.7-6-6v-3a4 4 0 0 1 4-4h4a4 4 0 0 1 4 4v3c0 3.3-2.7 6-6 6z M12 20v-9 M6 13H2 M22 13h-4 M6 17l-3 2 M18 17l3 2 M6 9L3 7 M18 9l3-2",
        LucideIconKind.Braces => "M8 3H7a2 2 0 0 0-2 2v5a2 2 0 0 1-2 2 2 2 0 0 1 2 2v5c0 1.1.9 2 2 2h1 M16 21h1a2 2 0 0 0 2-2v-5c0-1.1.9-2 2-2a2 2 0 0 1-2-2V5a2 2 0 0 0-2-2h-1",
        LucideIconKind.Code2 => "M18 16l4-4-4-4 M6 8l-4 4 4 4 M14.5 4l-5 16",
        LucideIconKind.Cpu => "M4 6a2 2 0 0 1 2-2h12a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2z M9 9h6v6H9z M9 1v3 M15 1v3 M9 20v3 M15 20v3 M20 9h3 M20 14h3 M1 9h3 M1 14h3",
        LucideIconKind.Database => "M12 8c4.97 0 9-1.34 9-3s-4.03-3-9-3-9 1.34-9 3 4.03 3 9 3z M3 5v14c0 1.66 4.03 3 9 3s9-1.34 9-3V5 M3 12c0 1.66 4.03 3 9 3s9-1.34 9-3",
        LucideIconKind.Server => "M2 4a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v4a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2z M2 16a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v4a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2z M6 6h.01 M6 18h.01",
        LucideIconKind.ServerCog => "M2 4a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v4a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2z M6 6h.01 M12 18a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M12 10v2 M12 18v2 M8 15h2 M14 15h2",
        LucideIconKind.Container => "M22 7.7c0-.6-.4-1.2-.8-1.5l-6.3-3.9a1.72 1.72 0 0 0-1.7 0l-10.3 6c-.5.2-.9.8-.9 1.4v6.6c0 .5.4 1.2.8 1.5l6.3 3.9a1.72 1.72 0 0 0 1.7 0l10.3-6c.5-.3.9-1 .9-1.5z M10 21.9V14L2.1 9.1 M10 14l11.9-6.9 M14 19.8v-8.1 M18 17.5V9.4",
        LucideIconKind.Blocks => "M14 2h6a2 2 0 0 1 2 2v6h-8z M2 12a2 2 0 0 1 2-2h6v12H4a2 2 0 0 1-2-2z M10 14h10a2 2 0 0 1 2 2v4a2 2 0 0 1-2 2H10z",
        LucideIconKind.Package => "M16.5 9.4l-9-5.19 M21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z M3.27 6.96L12 12.01l8.73-5.05 M12 22.08V12",
        LucideIconKind.Wrench => "M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z",
        LucideIconKind.Hammer => "M15 12l-8.5 8.5a2.12 2.12 0 0 1-3-3L12 9 M17.64 15L22 10.64 M20.91 11.7l-1.25-1.25c-.6-.6-.93-1.4-.93-2.25v-.86L16.01 4.6a5.56 5.56 0 0 0-3.94-1.64H9l.92.82A6.18 6.18 0 0 1 12 8.4v1.56l2 2h2.47l2.26 1.91",
        LucideIconKind.Puzzle => "M19.439 7.85c-.049.322.059.648.289.878l1.568 1.568c.47.47.706 1.087.706 1.704s-.235 1.233-.706 1.704l-1.611 1.611a.98.98 0 0 1-.837.276c-.47-.07-.802-.48-.968-.925a2.501 2.501 0 1 0-3.214 3.214c.446.166.855.497.925.968a.979.979 0 0 1-.276.837l-1.61 1.61a2.404 2.404 0 0 1-1.705.707 2.402 2.402 0 0 1-1.704-.706l-1.568-1.568a1.026 1.026 0 0 0-.877-.29c-.493.074-.84.504-1.02.968a2.5 2.5 0 1 1-3.237-3.237c.464-.18.894-.527.967-1.02a1.026 1.026 0 0 0-.289-.877l-1.568-1.568A2.402 2.402 0 0 1 2 12c0-.617.236-1.234.706-1.704L4.23 8.77c.24-.24.581-.353.917-.303.515.077.877.528 1.073 1.01a2.5 2.5 0 1 0 3.259-3.259c-.482-.196-.933-.558-1.01-1.073-.05-.336.062-.676.303-.917l1.525-1.525A2.402 2.402 0 0 1 12 2c.617 0 1.234.236 1.704.706l1.568 1.568c.23.23.556.338.877.29.493-.074.84-.504 1.02-.968a2.5 2.5 0 1 1 3.237 3.237c-.464.18-.894.527-.967 1.02z",
        LucideIconKind.Workflow => "M3 3h8v8H3z M7 11v4a2 2 0 0 0 2 2h4 M13 13h8v8h-8z",

        // Editor & Formatting
        LucideIconKind.Undo2 => "M9 14L4 9l5-5 M4 9h10.5a5.5 5.5 0 0 1 5.5 5.5 5.5 5.5 0 0 1-5.5 5.5H11",
        LucideIconKind.Redo2 => "M15 14l5-5-5-5 M20 9H9.5A5.5 5.5 0 0 0 4 14.5 5.5 5.5 0 0 0 9.5 20H13",
        LucideIconKind.Scissors => "M6 9a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M6 21a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M20 4L8.12 15.88 M14.47 14.48L20 20 M8.12 8.12L12 12",
        LucideIconKind.Clipboard => "M9 2h6a1 1 0 0 1 1 1v2a1 1 0 0 1-1 1H9a1 1 0 0 1-1-1V3a1 1 0 0 1 1-1z M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2",
        LucideIconKind.ClipboardCheck => "M9 2h6a1 1 0 0 1 1 1v2a1 1 0 0 1-1 1H9a1 1 0 0 1-1-1V3a1 1 0 0 1 1-1z M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2 M9 14l2 2 4-4",
        LucideIconKind.Indent => "M3 8l4 4-4 4 M21 12H11 M21 6H11 M21 18H11",
        LucideIconKind.Outdent => "M7 8l-4 4 4 4 M21 12H11 M21 6H11 M21 18H11",
        LucideIconKind.AlignLeft => "M21 6H3 M15 12H3 M17 18H3",
        LucideIconKind.AlignCenter => "M21 6H3 M17 12H7 M19 18H5",
        LucideIconKind.AlignRight => "M21 6H3 M21 12H9 M21 18H7",
        LucideIconKind.AlignJustify => "M3 6h18 M3 12h18 M3 18h18",
        LucideIconKind.List => "M8 6h13 M8 12h13 M8 18h13 M3 6h.01 M3 12h.01 M3 18h.01",
        LucideIconKind.ListOrdered => "M10 6h11 M10 12h11 M10 18h11 M4 6h1v4 M4 10h2 M6 18H4c0-1 2-2 2-3s-1-1.5-2-1",
        LucideIconKind.ListChecks => "M3 17l2 2 4-4 M3 7l2 2 4-4 M13 6h8 M13 12h8 M13 18h8",
        LucideIconKind.Heading1 => "M4 12h8 M4 18V6 M12 18V6 M17 12l3-2v8",
        LucideIconKind.Heading2 => "M4 12h8 M4 18V6 M12 18V6 M21 18h-4c0-4 4-3 4-6 0-1.5-2-2.5-4-1",
        LucideIconKind.Quote => "M3 21c3 0 7-1 7-8V5c0-1.25-.76-2.02-2-2H4c-1.25 0-2 .75-2 2v6c0 1.25.75 2 2 2h3c0 3-1 4-4 5 M15 21c3 0 7-1 7-8V5c0-1.25-.76-2.02-2-2h-4c-1.25 0-2 .75-2 2v6c0 1.25.75 2 2 2h3c0 3-1 4-4 5",
        LucideIconKind.Link2 => "M9 17H7A5 5 0 0 1 7 7h2 M15 7h2a5 5 0 1 1 0 10h-2 M8 12h8",
        LucideIconKind.Unlink2 => "M15 7h2a5 5 0 0 1 4 8 M9 17H7A5 5 0 0 1 7 7h2 M2 2l20 20",
        LucideIconKind.WrapText => "M3 6h18 M3 12h15a3 3 0 1 1 0 6h-4 M16 16l-2 2 2 2 M3 18h7",

        // Media & Playback
        LucideIconKind.Play => "M6 3l14 9-14 9z",
        LucideIconKind.Pause => "M6 4h4v16H6z M14 4h4v16h-4z",
        LucideIconKind.Square => "M5 5h14v14H5z",
        LucideIconKind.SkipBack => "M19 20L9 12l10-8z M5 19V5",
        LucideIconKind.SkipForward => "M5 4l10 8-10 8z M19 5v14",
        LucideIconKind.Rewind => "M11 19l-9-7 9-7z M22 19l-9-7 9-7z",
        LucideIconKind.FastForward => "M13 19l9-7-9-7z M2 19l9-7-9-7z",
        LucideIconKind.Volume2 => "M11 5L6 9H2v6h4l5 4z M15.54 8.46a5 5 0 0 1 0 7.07 M19.07 4.93a10 10 0 0 1 0 14.14",
        LucideIconKind.VolumeX => "M11 5L6 9H2v6h4l5 4z M22 9l-6 6 M16 9l6 6",
        LucideIconKind.Mic => "M12 2a3 3 0 0 0-3 3v7a3 3 0 0 0 6 0V5a3 3 0 0 0-3-3z M19 10v2a7 7 0 0 1-14 0v-2 M12 19v3",
        LucideIconKind.MicOff => "M2 2l20 20 M18.89 13.23A7.12 7.12 0 0 0 19 12v-2 M5 10v2a7 7 0 0 0 12 5 M15 9.34V5a3 3 0 0 0-5.68-1.33 M9 9v3a3 3 0 0 0 5.12 2.12 M12 19v3",
        LucideIconKind.Camera => "M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3z M12 16a3 3 0 1 0 0-6 3 3 0 1 0 0 6z",
        LucideIconKind.Video => "M2 8a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2z M16 13l6 4V7l-6 4",
        LucideIconKind.Music => "M9 18V5l12-2v13 M6 21a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M18 19a3 3 0 1 0 0-6 3 3 0 1 0 0 6z",
        LucideIconKind.Headphones => "M3 14h3a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a9 9 0 0 1 18 0v7a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3",
        LucideIconKind.Image => "M3 5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z M9 11a2 2 0 1 0 0-4 2 2 0 1 0 0 4z M21 15l-3.09-3.09a2 2 0 0 0-2.82 0L6 21",

        // Network, Cloud & Security
        LucideIconKind.Cloud => "M17.5 19H9a7 7 0 1 1 6.71-9h1.79a4.5 4.5 0 1 1 0 9z",
        LucideIconKind.CloudUpload => "M4 14.9A7 7 0 1 1 15.71 8h1.79a4.5 4.5 0 0 1 2.5 8.24 M12 12v9 M16 16l-4-4-4 4",
        LucideIconKind.CloudDownload => "M4 14.9A7 7 0 1 1 15.71 8h1.79a4.5 4.5 0 0 1 2.5 8.24 M12 12v9 M8 17l4 4 4-4",
        LucideIconKind.CloudOff => "M2 2l20 20 M5.78 5.78A7 7 0 0 0 9 19h8.5a4.5 4.5 0 0 0 1.3-.19 M21.53 16.5A4.5 4.5 0 0 0 17.5 10h-1.79A7 7 0 0 0 9.15 5.15",
        LucideIconKind.Wifi => "M12 20h.01 M2 8.82a15 15 0 0 1 20 0 M5 12.86a10 10 0 0 1 14 0 M8.5 16.43a5 5 0 0 1 7 0",
        LucideIconKind.WifiOff => "M2 2l20 20 M12 20h.01 M8.5 16.43a5 5 0 0 1 7 0 M5 12.86a10 10 0 0 1 5.17-2.69 M10.72 5.05A16 16 0 0 1 22.58 9 M1.42 9a15.9 15.9 0 0 1 4.7-2.88",
        LucideIconKind.Globe => "M12 22a10 10 0 1 0 0-20 10 10 0 1 0 0 20z M2 12h20 M12 2a14.5 14.5 0 0 0 0 20 14.5 14.5 0 0 0 0-20",
        LucideIconKind.Network => "M9 2h6v6H9z M2 16h6v6H2z M16 16h6v6h-6z M5 16v-3a1 1 0 0 1 1-1h12a1 1 0 0 1 1 1v3 M12 12V8",
        LucideIconKind.Shield => "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z",
        LucideIconKind.ShieldCheck => "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z M9 12l2 2 4-4",
        LucideIconKind.ShieldAlert => "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z M12 8v4 M12 16h.01",
        LucideIconKind.KeyRound => "M2 18v3c0 .6.4 1 1 1h4v-3h3v-3h2l1.4-1.4a6.5 6.5 0 1 0-4-4z M16.5 8.5a1 1 0 1 0 0-2 1 1 0 1 0 0 2z",
        LucideIconKind.Lock => "M5 11h14a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a2 2 0 0 1 2-2z M7 11V7a5 5 0 0 1 10 0v4",
        LucideIconKind.LockOpen => "M5 11h14a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a2 2 0 0 1 2-2z M7 11V7a5 5 0 0 1 9.9-1",
        LucideIconKind.Fingerprint => "M12 10a2 2 0 0 0-2 2c0 1.02-.1 2.51-.26 4 M14 13.12c0 2.38 0 6.38-1 8.88 M17.29 21.02c.12-.6.43-2.3.5-3.02 M2 12a10 10 0 0 1 18-6 M2 16h.01 M21.8 16c.2-2 .13-5.35 0-6 M5 19.5C5.5 18 6 15 6 12a6 6 0 0 1 .34-2 M8.65 22c.21-.66.45-1.32.57-2 M9 6.8a6 6 0 0 1 9 5.2v2",
        LucideIconKind.ScanLine => "M3 7V5a2 2 0 0 1 2-2h2 M17 3h2a2 2 0 0 1 2 2v2 M21 17v2a2 2 0 0 1-2 2h-2 M7 21H5a2 2 0 0 1-2-2v-2 M7 12h10",
        LucideIconKind.QrCode => "M3 3h5v5H3z M16 3h5v5h-5z M3 16h5v5H3z M21 16h-3a2 2 0 0 0-2 2v3 M21 21v.01 M12 7v3a2 2 0 0 1-2 2H7 M3 12h.01 M12 3h.01 M12 16v.01 M16 12h1 M21 12v.01 M12 21v-1",

        // Navigation, Layout & Actions
        LucideIconKind.Maximize2 => "M15 3h6v6 M9 21H3v-6 M21 3l-7 7 M3 21l7-7",
        LucideIconKind.Minimize2 => "M4 14h6v6 M20 10h-6V4 M14 10l7-7 M3 21l7-7",
        LucideIconKind.LayoutGrid => "M3 3h7v7H3z M14 3h7v7h-7z M14 14h7v7h-7z M3 14h7v7H3z",
        LucideIconKind.LayoutList => "M3 3h7v7H3z M3 14h7v7H3z M14 4h7 M14 9h7 M14 15h7 M14 20h7",
        LucideIconKind.Columns2 => "M3 5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z M12 3v18",
        LucideIconKind.Rows2 => "M3 5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z M3 12h18",
        LucideIconKind.PanelLeft => "M3 5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z M9 3v18",
        LucideIconKind.PanelRight => "M3 5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z M15 3v18",
        LucideIconKind.PanelBottom => "M3 5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z M3 15h18",
        LucideIconKind.Pin => "M12 17v5 M9 10.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1v-.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V7a1 1 0 0 1 1-1 2 2 0 0 0 0-4H8a2 2 0 0 0 0 4 1 1 0 0 1 1 1z",
        LucideIconKind.PinOff => "M2 2l20 20 M12 17v5 M9 9v1.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16a1 1 0 0 0 1 1h11 M15 9.34V7a1 1 0 0 1 1-1 2 2 0 0 0 0-4H7.89",
        LucideIconKind.Bookmark => "M19 21l-7-4-7 4V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2z",
        LucideIconKind.Tag => "M12 2H2v10l9.29 9.29c.94.94 2.48.94 3.42 0l6.58-6.58c.94-.94.94-2.48 0-3.42z M7 7h.01",
        LucideIconKind.Tags => "M9 5H2v7l6.29 6.29c.94.94 2.48.94 3.42 0l3.58-3.58c.94-.94.94-2.48 0-3.42z M6 9.01V9 M15 5l6.3 6.3a2.4 2.4 0 0 1 0 3.4L17 19",
        LucideIconKind.Filter => "M22 3H2l8 9.46V19l4 2v-8.54z",
        LucideIconKind.SlidersHorizontal => "M21 4h-7 M10 4H3 M21 12h-9 M8 12H3 M21 20h-5 M12 20H3 M14 2v4 M8 10v4 M16 18v4",
        LucideIconKind.ZoomIn => "M11 19a8 8 0 1 0 0-16 8 8 0 1 0 0 16z M21 21l-4.35-4.35 M11 8v6 M8 11h6",
        LucideIconKind.ZoomOut => "M11 19a8 8 0 1 0 0-16 8 8 0 1 0 0 16z M21 21l-4.35-4.35 M8 11h6",
        LucideIconKind.Printer => "M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2 M6 9V3a1 1 0 0 1 1-1h10a1 1 0 0 1 1 1v6 M6 14h12v8H6z",
        LucideIconKind.Share2 => "M18 8a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M6 15a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M18 22a3 3 0 1 0 0-6 3 3 0 1 0 0 6z M8.59 13.51l6.83 3.98 M15.41 6.51l-6.82 3.98",
        LucideIconKind.Send => "M22 2L11 13 M22 2l-7 20-4-9-9-4z",
        LucideIconKind.Sparkles => "M12 3l1.91 5.81a2 2 0 0 0 1.28 1.28L21 12l-5.81 1.91a2 2 0 0 0-1.28 1.28L12 21l-1.91-5.81a2 2 0 0 0-1.28-1.28L3 12l5.81-1.91a2 2 0 0 0 1.28-1.28z M5 3v4 M19 17v4 M3 5h4 M17 19h4",
        LucideIconKind.Zap => "M13 2L3 14h9l-1 8 10-12h-9z",
        LucideIconKind.Flame => "M8.5 14.5A2.5 2.5 0 0 0 11 12c0-1.38-.5-2-1-3-1.07-2.14-.22-4.05 2-6 .5 2.5 2 4.9 4 6.5 2 1.6 3 3.5 3 5.5a7 7 0 1 1-14 0c0-1.15.43-2.29 1-3a2.5 2.5 0 0 0 2.5 2.5z",
        LucideIconKind.Rocket => "M4.5 16.5c-1.5 1.26-2 5-2 5s3.74-.5 5-2c.71-.84.7-2.13-.09-2.91a2.18 2.18 0 0 0-2.91-.09z M12 15l-3-3a22 22 0 0 1 2-3.95A12.88 12.88 0 0 1 22 2c0 2.72-.78 7.5-6 11a22.35 22.35 0 0 1-4 2z M9 12H4s.55-3.03 2-4c1.62-1.08 5 0 5 0 M12 15v5s3.03-.55 4-2c1.08-1.62 0-5 0-5",
        LucideIconKind.Activity => "M22 12h-4l-3 9L9 3l-3 9H2",
        LucideIconKind.Gauge => "M12 14l4-4 M3.34 19a10 10 0 1 1 17.32 0",
        LucideIconKind.Clock => "M12 22a10 10 0 1 0 0-20 10 10 0 1 0 0 20z M12 6v6l4 2",
        LucideIconKind.Timer => "M10 2h4 M12 14l3-3 M12 22a8 8 0 1 0 0-16 8 8 0 1 0 0 16z",
        LucideIconKind.History => "M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8 M3 3v5h5 M12 7v5l4 2",
        _ => string.Empty
    };
}
