using System.Windows;
using System.Windows.Controls;
using SharpCN.Controls;
using Button = SharpCN.Controls.Button;
using Label = SharpCN.Controls.Label;

namespace SharpCN.Tests;

public sealed class Batch1AControlsTests
{
    [Fact]
    public void AspectRatio_ComputeSize_WidthBounded_ComputesHeight()
    {
        Size size = AspectRatio.ComputeSize(new Size(320, double.PositiveInfinity), 16.0 / 9.0);
        Assert.Equal(320, size.Width, 3);
        Assert.Equal(180, size.Height, 3);
    }

    [Fact]
    public void AspectRatio_ComputeSize_HeightBounded_ComputesWidth()
    {
        Size size = AspectRatio.ComputeSize(new Size(double.PositiveInfinity, 180), 16.0 / 9.0);
        Assert.Equal(320, size.Width, 3);
        Assert.Equal(180, size.Height, 3);
    }

    [Fact]
    public void AspectRatio_ComputeSize_BothBounded_FitsTighterAxis()
    {
        Size size = AspectRatio.ComputeSize(new Size(320, 100), 16.0 / 9.0);
        Assert.Equal(177.778, size.Width, 2);
        Assert.Equal(100, size.Height, 3);
    }

    [Fact]
    public void AspectRatio_ComputeSize_InvalidRatio_FallsBackToSquare()
    {
        Size size = AspectRatio.ComputeSize(new Size(200, double.PositiveInfinity), 0);
        Assert.Equal(200, size.Width, 3);
        Assert.Equal(200, size.Height, 3);
    }

    [Fact]
    public void ButtonGroup_ComputeItemChrome_SingleItem_PreservesAllCorners()
    {
        var baseRadius = new CornerRadius(8);
        ButtonGroupItemChrome chrome = ButtonGroup.ComputeItemChrome(0, 1, Orientation.Horizontal, baseRadius, hasBorder: true);

        Assert.Equal(baseRadius, chrome.CornerRadius);
        Assert.Equal(new Thickness(0), chrome.Margin);
    }

    [Fact]
    public void ButtonGroup_ComputeItemChrome_HorizontalThreeItems_MergesInnerCornersAndOverlapsBorder()
    {
        var baseRadius = new CornerRadius(8);

        ButtonGroupItemChrome first = ButtonGroup.ComputeItemChrome(0, 3, Orientation.Horizontal, baseRadius, hasBorder: true);
        ButtonGroupItemChrome middle = ButtonGroup.ComputeItemChrome(1, 3, Orientation.Horizontal, baseRadius, hasBorder: true);
        ButtonGroupItemChrome last = ButtonGroup.ComputeItemChrome(2, 3, Orientation.Horizontal, baseRadius, hasBorder: true);

        Assert.Equal(new CornerRadius(8, 0, 0, 8), first.CornerRadius);
        Assert.Equal(new Thickness(0), first.Margin);

        Assert.Equal(new CornerRadius(0), middle.CornerRadius);
        Assert.Equal(new Thickness(-1, 0, 0, 0), middle.Margin);

        Assert.Equal(new CornerRadius(0, 8, 8, 0), last.CornerRadius);
        Assert.Equal(new Thickness(-1, 0, 0, 0), last.Margin);
    }

    [Fact]
    public void ButtonGroup_ComputeItemChrome_VerticalWithoutBorder_NoNegativeMargin()
    {
        var baseRadius = new CornerRadius(6);

        ButtonGroupItemChrome first = ButtonGroup.ComputeItemChrome(0, 2, Orientation.Vertical, baseRadius, hasBorder: false);
        ButtonGroupItemChrome second = ButtonGroup.ComputeItemChrome(1, 2, Orientation.Vertical, baseRadius, hasBorder: false);

        Assert.Equal(new CornerRadius(6, 6, 0, 0), first.CornerRadius);
        Assert.Equal(new Thickness(0), first.Margin);

        Assert.Equal(new CornerRadius(0, 0, 6, 6), second.CornerRadius);
        Assert.Equal(new Thickness(0), second.Margin);
    }

    [Fact]
    public void Button_WhenIsLoading_SuppressesClickEvent()
    {
        RunSta(() =>
        {
            var button = new Button { IsLoading = true };
            bool clicked = false;
            button.Click += (_, _) => clicked = true;

            typeof(Button)
                .GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(button, null);

            Assert.False(clicked);
        });
    }

    [Fact]
    public void Label_WhenTargetDisabled_UpdatesIsTargetDisabled()
    {
        RunSta(() =>
        {
            var target = new TextBox { IsEnabled = false };
            var label = new Label { Target = target };

            Assert.True(label.IsTargetDisabled);

            target.IsEnabled = true;
            // Before Loaded, changing Target re-evaluates; verify re-assigning Target reflects enabled state
            label.Target = null;
            label.Target = target;
            Assert.False(label.IsTargetDisabled);
        });
    }

    private static void RunSta(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(captured).Throw();
        }
    }
}
