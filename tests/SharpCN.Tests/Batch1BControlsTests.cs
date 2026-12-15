using SharpCN.Controls;

namespace SharpCN.Tests;

public sealed class Batch1BControlsTests
{
    [Fact]
    public void Slider_ClampRange_ClampsAndOrdersValues()
    {
        (double start, double end) = Slider.ClampRange(120, -10, 0, 100);
        Assert.Equal(0, start);
        Assert.Equal(100, end);
    }

    [Fact]
    public void Slider_ClampRange_WithStep_SnapsAccurately()
    {
        (double start, double end) = Slider.ClampRange(13, 67, 0, 100, step: 10);
        Assert.Equal(10, start);
        Assert.Equal(70, end);
    }

    [Fact]
    public void Slider_ClampRange_SwappedInputs_OrdersStartBeforeEnd()
    {
        (double start, double end) = Slider.ClampRange(80, 20, 0, 100);
        Assert.Equal(20, start);
        Assert.Equal(80, end);
    }

    [Fact]
    public void Progress_ComputeFraction_NormalAndOutOfRange()
    {
        Assert.Equal(0.5, Progress.ComputeFraction(50, 0, 100), 4);
        Assert.Equal(0.0, Progress.ComputeFraction(-10, 0, 100), 4);
        Assert.Equal(1.0, Progress.ComputeFraction(150, 0, 100), 4);
        Assert.Equal(0.0, Progress.ComputeFraction(50, 100, 100), 4);
        Assert.Equal(0.0, Progress.ComputeFraction(double.NaN, 0, 100), 4);
    }

    [Fact]
    public void RadioGroup_WrapIndex_WrapsForwardAndBackward()
    {
        Assert.Equal(0, RadioGroup.WrapIndex(2, 1, 3));
        Assert.Equal(2, RadioGroup.WrapIndex(0, -1, 3));
        Assert.Equal(1, RadioGroup.WrapIndex(0, 1, 3));
        Assert.Equal(-1, RadioGroup.WrapIndex(0, 1, 0));
    }

    [Fact]
    public void RadioGroup_SelectedValue_SyncsBidirectionallyWithItems()
    {
        RunSta(() =>
        {
            var itemA = new RadioGroupItem { Value = "comfortable", Content = "Comfortable" };
            var itemB = new RadioGroupItem { Value = "compact", Content = "Compact" };
            var group = new RadioGroup { SelectedValue = "comfortable" };
            group.Items.Add(itemA);
            group.Items.Add(itemB);

            Assert.True(itemA.IsChecked);
            Assert.False(itemB.IsChecked);

            itemB.IsChecked = true;
            Assert.Equal("compact", group.SelectedValue);
        });
    }

    [Fact]
    public void Textarea_DefaultsAndAutoGrow_BehaveCorrectly()
    {
        RunSta(() =>
        {
            var textarea = new Textarea { Height = 120 };
            Assert.True(textarea.AcceptsReturn);
            Assert.Equal(System.Windows.TextWrapping.Wrap, textarea.TextWrapping);

            textarea.AutoGrow = true;
            Assert.True(double.IsNaN(textarea.Height));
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
