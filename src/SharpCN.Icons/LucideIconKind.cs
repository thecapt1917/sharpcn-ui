namespace SharpCN.Icons;

/// <summary>
/// Curated expanded Lucide 24x24 vector icon catalog for desktop, developer, editor, media, and cloud apps.
/// </summary>
public enum LucideIconKind
{
    /// <summary>No icon.</summary>
    None = 0,

    // Files & Workspace (19)
    /// <summary>Code file icon.</summary>
    FileCode,
    /// <summary>JSON file icon.</summary>
    FileJson,
    /// <summary>Archive/zip file icon.</summary>
    FileArchive,
    /// <summary>Image file icon.</summary>
    FileImage,
    /// <summary>Audio file icon.</summary>
    FileAudio,
    /// <summary>Video file icon.</summary>
    FileVideo,
    /// <summary>Spreadsheet file icon.</summary>
    FileSpreadsheet,
    /// <summary>Add file icon.</summary>
    FilePlus,
    /// <summary>Remove file icon.</summary>
    FileMinus,
    /// <summary>Verified file icon.</summary>
    FileCheck,
    /// <summary>Warning file icon.</summary>
    FileWarning,
    /// <summary>Add folder icon.</summary>
    FolderPlus,
    /// <summary>Search folder icon.</summary>
    FolderSearch,
    /// <summary>Git repository folder icon.</summary>
    FolderGit,
    /// <summary>Folder tree hierarchy icon.</summary>
    FolderTree,
    /// <summary>Save disk icon.</summary>
    Save,
    /// <summary>Save all icon.</summary>
    SaveAll,
    /// <summary>Hard drive storage icon.</summary>
    HardDrive,
    /// <summary>Archive box icon.</summary>
    Archive,

    // Version Control & Dev (20)
    /// <summary>Git branch icon.</summary>
    GitBranch,
    /// <summary>Git commit icon.</summary>
    GitCommit,
    /// <summary>Git merge icon.</summary>
    GitMerge,
    /// <summary>Git pull request icon.</summary>
    GitPullRequest,
    /// <summary>Git compare icon.</summary>
    GitCompare,
    /// <summary>Git fork icon.</summary>
    GitFork,
    /// <summary>Bug/issue icon.</summary>
    Bug,
    /// <summary>Curly braces icon.</summary>
    Braces,
    /// <summary>Code angle brackets with slash icon.</summary>
    Code2,
    /// <summary>CPU processor chip icon.</summary>
    Cpu,
    /// <summary>Database cylinder icon.</summary>
    Database,
    /// <summary>Server rack icon.</summary>
    Server,
    /// <summary>Server configuration icon.</summary>
    ServerCog,
    /// <summary>Container box icon.</summary>
    Container,
    /// <summary>Modular blocks icon.</summary>
    Blocks,
    /// <summary>Package box icon.</summary>
    Package,
    /// <summary>Wrench tool icon.</summary>
    Wrench,
    /// <summary>Hammer tool icon.</summary>
    Hammer,
    /// <summary>Plugin puzzle piece icon.</summary>
    Puzzle,
    /// <summary>Workflow nodes icon.</summary>
    Workflow,

    // Editor & Formatting (20)
    /// <summary>Undo arrow icon.</summary>
    Undo2,
    /// <summary>Redo arrow icon.</summary>
    Redo2,
    /// <summary>Cut scissors icon.</summary>
    Scissors,
    /// <summary>Clipboard icon.</summary>
    Clipboard,
    /// <summary>Clipboard check icon.</summary>
    ClipboardCheck,
    /// <summary>Increase indent icon.</summary>
    Indent,
    /// <summary>Decrease indent icon.</summary>
    Outdent,
    /// <summary>Align left icon.</summary>
    AlignLeft,
    /// <summary>Align center icon.</summary>
    AlignCenter,
    /// <summary>Align right icon.</summary>
    AlignRight,
    /// <summary>Align justify icon.</summary>
    AlignJustify,
    /// <summary>Bulleted list icon.</summary>
    List,
    /// <summary>Ordered list icon.</summary>
    ListOrdered,
    /// <summary>Checklist icon.</summary>
    ListChecks,
    /// <summary>Heading 1 icon.</summary>
    Heading1,
    /// <summary>Heading 2 icon.</summary>
    Heading2,
    /// <summary>Blockquote icon.</summary>
    Quote,
    /// <summary>Hyperlink icon.</summary>
    Link2,
    /// <summary>Remove link icon.</summary>
    Unlink2,
    /// <summary>Wrap text icon.</summary>
    WrapText,

    // Media & Playback (16)
    /// <summary>Play icon.</summary>
    Play,
    /// <summary>Pause icon.</summary>
    Pause,
    /// <summary>Stop square icon.</summary>
    Square,
    /// <summary>Skip back icon.</summary>
    SkipBack,
    /// <summary>Skip forward icon.</summary>
    SkipForward,
    /// <summary>Rewind icon.</summary>
    Rewind,
    /// <summary>Fast forward icon.</summary>
    FastForward,
    /// <summary>Volume on icon.</summary>
    Volume2,
    /// <summary>Volume muted icon.</summary>
    VolumeX,
    /// <summary>Microphone on icon.</summary>
    Mic,
    /// <summary>Microphone muted icon.</summary>
    MicOff,
    /// <summary>Camera icon.</summary>
    Camera,
    /// <summary>Video camera icon.</summary>
    Video,
    /// <summary>Music note icon.</summary>
    Music,
    /// <summary>Headphones icon.</summary>
    Headphones,
    /// <summary>Picture image icon.</summary>
    Image,

    // Network, Cloud & Security (15)
    /// <summary>Cloud icon.</summary>
    Cloud,
    /// <summary>Cloud upload icon.</summary>
    CloudUpload,
    /// <summary>Cloud download icon.</summary>
    CloudDownload,
    /// <summary>Cloud offline icon.</summary>
    CloudOff,
    /// <summary>Wi-Fi connected icon.</summary>
    Wifi,
    /// <summary>Wi-Fi disconnected icon.</summary>
    WifiOff,
    /// <summary>Globe web icon.</summary>
    Globe,
    /// <summary>Network topology icon.</summary>
    Network,
    /// <summary>Security shield icon.</summary>
    Shield,
    /// <summary>Verified shield icon.</summary>
    ShieldCheck,
    /// <summary>Alert shield icon.</summary>
    ShieldAlert,
    /// <summary>Round key icon.</summary>
    KeyRound,
    /// <summary>Closed padlock icon.</summary>
    Lock,
    /// <summary>Open padlock icon.</summary>
    LockOpen,
    /// <summary>Fingerprint biometric icon.</summary>
    Fingerprint,
    /// <summary>Scanner line icon.</summary>
    ScanLine,
    /// <summary>QR code icon.</summary>
    QrCode,

    // Navigation, Layout & Actions (30)
    /// <summary>Maximize diagonal arrows icon.</summary>
    Maximize2,
    /// <summary>Minimize diagonal arrows icon.</summary>
    Minimize2,
    /// <summary>Grid layout icon.</summary>
    LayoutGrid,
    /// <summary>List layout icon.</summary>
    LayoutList,
    /// <summary>Two columns layout icon.</summary>
    Columns2,
    /// <summary>Two rows layout icon.</summary>
    Rows2,
    /// <summary>Left panel layout icon.</summary>
    PanelLeft,
    /// <summary>Right panel layout icon.</summary>
    PanelRight,
    /// <summary>Bottom panel layout icon.</summary>
    PanelBottom,
    /// <summary>Pin item icon.</summary>
    Pin,
    /// <summary>Unpin item icon.</summary>
    PinOff,
    /// <summary>Bookmark icon.</summary>
    Bookmark,
    /// <summary>Single tag icon.</summary>
    Tag,
    /// <summary>Multiple tags icon.</summary>
    Tags,
    /// <summary>Filter funnel icon.</summary>
    Filter,
    /// <summary>Horizontal sliders icon.</summary>
    SlidersHorizontal,
    /// <summary>Zoom in magnifier icon.</summary>
    ZoomIn,
    /// <summary>Zoom out magnifier icon.</summary>
    ZoomOut,
    /// <summary>Printer icon.</summary>
    Printer,
    /// <summary>Share nodes icon.</summary>
    Share2,
    /// <summary>Send paper plane icon.</summary>
    Send,
    /// <summary>AI sparkles icon.</summary>
    Sparkles,
    /// <summary>Lightning zap icon.</summary>
    Zap,
    /// <summary>Flame icon.</summary>
    Flame,
    /// <summary>Rocket launch icon.</summary>
    Rocket,
    /// <summary>Activity pulse icon.</summary>
    Activity,
    /// <summary>Performance gauge icon.</summary>
    Gauge,
    /// <summary>Clock icon.</summary>
    Clock,
    /// <summary>Stopwatch timer icon.</summary>
    Timer,
    /// <summary>History rewind clock icon.</summary>
    History
}
