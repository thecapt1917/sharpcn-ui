using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SharpCN.Controls;
using SharpCN.Theming;

namespace SharpCN.Gallery.Pages;

public partial class InspectorFlowsPage : UserControl
{
    public enum RenderQuality
    {
        Draft,
        Balanced,
        Ultra
    }

    public sealed class SampleDesktopSettings
    {
        [Category("Appearance")]
        [DisplayName("Window Title")]
        [Description("Displayed in the native SharpWindow title bar.")]
        public string Title { get; set; } = "SharpCN Studio";

        [Category("Appearance")]
        [DisplayName("Accent Color")]
        [Description("Primary highlight color picked with ColorPicker.")]
        public Color Accent { get; set; } = Color.FromRgb(59, 130, 246);

        [Category("Appearance")]
        [DisplayName("Font Size")]
        [Description("Base editor font size in DIPs.")]
        public int FontSize { get; set; } = 14;

        [Category("Performance")]
        [DisplayName("GPU Acceleration")]
        [Description("Enables transient BitmapCache during motion transitions.")]
        public bool EnableGpuCache { get; set; } = true;

        [Category("Performance")]
        [DisplayName("Render Quality")]
        [Description("Controls vector anti-aliasing and sampling preset.")]
        public RenderQuality Quality { get; set; } = RenderQuality.Ultra;

        [Category("System")]
        [DisplayName("Runtime")]
        [Description("Read-only target runtime identifier.")]
        [ReadOnly(true)]
        public string Runtime { get; } = ".NET 10 (net10.0-windows)";

        [Browsable(false)]
        public string InternalToken { get; set; } = "hidden-from-inspector";
    }

    private readonly SampleDesktopSettings _settings = new();

    public InspectorFlowsPage()
    {
        InitializeComponent();
        DemoPropertyGrid.SelectedObject = _settings;
        DemoBannerAlert.Closed += (_, _) => BannerStatusText.Text = "Banner status: Dismissed (click Reset Banner to reopen)";
        UpdateInspectorSummary();
    }

    private void OnResetBannerClick(object sender, RoutedEventArgs e)
    {
        DemoBannerAlert.IsOpen = true;
        BannerStatusText.Text = "Banner status: Visible";
    }

    private void OnBannerActionClick(object sender, RoutedEventArgs e)
    {
        BannerStatusText.Text = "Banner status: Restart action triggered";
    }

    private void OnPrevStepClick(object sender, RoutedEventArgs e) => DemoStepper.PreviousStep();

    private void OnNextStepClick(object sender, RoutedEventArgs e) => DemoStepper.NextStep();

    private void OnToggleErrorStep(object sender, RoutedEventArgs e)
    {
        if (DemoStepper.Items.Count > 2 && DemoStepper.Items[2] is StepperItem item)
        {
            item.HasError = ErrorStepToggle.IsChecked == true;
        }
    }

    private void OnInspectorValueChanged(object? sender, PropertyGridValueChangedEventArgs e)
    {
        UpdateInspectorSummary();
    }

    private void UpdateInspectorSummary()
    {
        InspectorSummaryText.Text =
            $"Title:      {_settings.Title}\n" +
            $"Accent:     {ColorMath.ToHex(_settings.Accent)}\n" +
            $"FontSize:   {_settings.FontSize}px\n" +
            $"GPU Cache:  {_settings.EnableGpuCache}\n" +
            $"Quality:    {_settings.Quality}\n" +
            $"Runtime:    {_settings.Runtime}";
    }
}
