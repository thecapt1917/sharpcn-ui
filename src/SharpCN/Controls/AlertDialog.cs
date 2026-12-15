using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// A critical confirmation modal dialog with backdrop dismissal disabled by default
/// and built-in Cancel / Confirm action buttons.
/// </summary>
public class AlertDialog : Dialog
{
    /// <summary>Identifies the <see cref="CancelText"/> dependency property.</summary>
    public static readonly DependencyProperty CancelTextProperty =
        DependencyProperty.Register(
            nameof(CancelText),
            typeof(string),
            typeof(AlertDialog),
            new FrameworkPropertyMetadata("Cancel"));

    /// <summary>Identifies the <see cref="ConfirmText"/> dependency property.</summary>
    public static readonly DependencyProperty ConfirmTextProperty =
        DependencyProperty.Register(
            nameof(ConfirmText),
            typeof(string),
            typeof(AlertDialog),
            new FrameworkPropertyMetadata("Continue"));

    /// <summary>Identifies the <see cref="IsDestructive"/> dependency property.</summary>
    public static readonly DependencyProperty IsDestructiveProperty =
        DependencyProperty.Register(
            nameof(IsDestructive),
            typeof(bool),
            typeof(AlertDialog),
            new FrameworkPropertyMetadata(false));

    static AlertDialog()
    {
        CloseOnBackdropClickProperty.OverrideMetadata(
            typeof(AlertDialog),
            new FrameworkPropertyMetadata(false));
        ShowCloseButtonProperty.OverrideMetadata(
            typeof(AlertDialog),
            new FrameworkPropertyMetadata(false));
    }

    /// <summary>Gets or sets the cancel button label (default "Cancel").</summary>
    public string CancelText
    {
        get => (string)GetValue(CancelTextProperty);
        set => SetValue(CancelTextProperty, value);
    }

    /// <summary>Gets or sets the confirm button label (default "Continue").</summary>
    public string ConfirmText
    {
        get => (string)GetValue(ConfirmTextProperty);
        set => SetValue(ConfirmTextProperty, value);
    }

    /// <summary>Gets or sets whether the confirm button uses the destructive variant.</summary>
    public bool IsDestructive
    {
        get => (bool)GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    /// <summary>
    /// Shows an <see cref="AlertDialog"/> confirmation prompt and returns <c>true</c> if confirmed, <c>false</c> otherwise.
    /// </summary>
    public static async Task<bool> ConfirmAsync(
        string title,
        string description,
        string confirmText = "Continue",
        string cancelText = "Cancel",
        bool isDestructive = false,
        DependencyObject? owner = null)
    {
        var dialog = new AlertDialog
        {
            Title = title,
            Description = description,
            ConfirmText = confirmText,
            CancelText = cancelText,
            IsDestructive = isDestructive
        };

        var cancelButton = new Button
        {
            Content = cancelText,
            Variant = ButtonVariant.Outline,
            Margin = new Thickness(0, 0, 8, 0)
        };
        cancelButton.Click += (_, _) => dialog.Close(false);

        var confirmButton = new Button
        {
            Content = confirmText,
            Variant = isDestructive ? ButtonVariant.Destructive : ButtonVariant.Default
        };
        confirmButton.Click += (_, _) => dialog.Close(true);

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        footer.Children.Add(cancelButton);
        footer.Children.Add(confirmButton);
        dialog.Footer = footer;

        object? result = await dialog.ShowAsync(owner);
        return result is true;
    }
}
