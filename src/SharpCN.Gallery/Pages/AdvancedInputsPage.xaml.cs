using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;
using SharpCN.Icons;

namespace SharpCN.Gallery.Pages;

public partial class AdvancedInputsPage : UserControl
{
    public AdvancedInputsPage()
    {
        InitializeComponent();
    }

    private void OnInlineCommandSelected(object? sender, CommandItemSelectedEventArgs e)
    {
        CommandStatusText.Text = $"Executed: {e.Item.Label}";
    }

    private async void OnOpenCommandDialogClick(object sender, RoutedEventArgs e)
    {
        var cmd = new Command { Placeholder = "Type a command or search..." };
        var group = new CommandGroup { Header = "Quick Actions" };
        group.Items.Add(new CommandItem { Label = "Toggle Dark / Light Theme", IconKind = SharpIconKind.Moon, Shortcut = "Ctrl+D" });
        group.Items.Add(new CommandItem { Label = "Show Success Toast", IconKind = SharpIconKind.CheckCircle2 });
        group.Items.Add(new CommandItem { Label = "Inspect Design Tokens", IconKind = SharpIconKind.Palette });
        cmd.Items.Add(group);

        CommandItem? selected = await CommandDialog.ShowAsync(cmd);
        if (selected is not null)
        {
            CommandStatusText.Text = $"Dialog selected: {selected.Label}";
            if (selected.Label == "Show Success Toast")
            {
                ToastService.Success("Command Executed", "Triggered from CommandDialog.");
            }
        }
    }

    private void OnComboboxChanged(object sender, RoutedEventArgs e)
    {
        if (ComboboxStatusText is null || SingleCombobox is null || MultiCombobox is null)
        {
            return;
        }

        string singleVal = SingleCombobox.SelectedValue?.ToString() ?? "none";
        var multiVals = MultiCombobox.GetSelectedValues();
        string multiStr = multiVals.Count == 0 ? "none" : string.Join(", ", multiVals);
        ComboboxStatusText.Text = $"Selected: {singleVal} · Tags: {multiStr}";
    }

    private void OnOtpCompleted(object sender, RoutedEventArgs e)
    {
        OtpStatusText.Text = $"OTP Verified: {DemoOtp.Value}";
        ToastService.Success("OTP Completed", $"Entered code {DemoOtp.Value}");
    }

    private void OnCalendarChanged(object sender, RoutedEventArgs e)
    {
        if (RangeCalendar.SelectedRangeStart.HasValue && RangeCalendar.SelectedRangeEnd.HasValue)
        {
            CalendarStatusText.Text = $"Range: {RangeCalendar.SelectedRangeStart:MMM dd} – {RangeCalendar.SelectedRangeEnd:MMM dd, yyyy}";
        }
        else if (RangeCalendar.SelectedRangeStart.HasValue)
        {
            CalendarStatusText.Text = $"Start: {RangeCalendar.SelectedRangeStart:MMM dd, yyyy} (pick end date)";
        }
    }

    private void OnDatePickerChanged(object sender, RoutedEventArgs e)
    {
        string s = SingleDatePicker.DisplayText ?? "none";
        string r = RangeDatePicker.DisplayText ?? "none";
        DatePickerStatusText.Text = $"Single: {s} · Range: {r}";
    }
}
