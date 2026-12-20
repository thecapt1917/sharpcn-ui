using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SharpCN.Primitives;
using Xunit;

// WPF STA tests share global Application and ThemeManager state; parallel execution is unsafe.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SharpCN.Tests;

/// <summary>
/// Deterministically initializes WPF's <c>pack://application:,,,</c> URI scheme and WebRequest prefix
/// before any parallel xUnit test runs, preventing intermittent <see cref="NotSupportedException"/> flakes.
/// </summary>
internal static class WpfTestBootstrap
{
    [ModuleInitializer]
    internal static void InitializePackUriSupport()
    {
        _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
    }
}

public class PrimitivesPolishTests
{
    private static void RunOnSta(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(
                    new System.Windows.Threading.DispatcherSynchronizationContext(
                        System.Windows.Threading.Dispatcher.CurrentDispatcher));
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
            throw new AggregateException(captured);
        }
    }

    [Fact]
    public void RoundedClipHelper_UniformCornerRadius_ClipsChildToFrozenRectangleGeometry()
    {
        RunOnSta(() =>
        {
            var child = new Grid();
            var border = new Border
            {
                Width = 200,
                Height = 100,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Child = child
            };

            RoundedClipHelper.SetClipToRoundedCorners(border, true);
            border.Measure(new Size(200, 100));
            border.Arrange(new Rect(0, 0, 200, 100));
            border.UpdateLayout();

            Assert.NotNull(child.Clip);
            var rectGeom = Assert.IsType<RectangleGeometry>(child.Clip);
            Assert.True(rectGeom.IsFrozen);
            Assert.Equal(198.0, rectGeom.Rect.Width, 3);
            Assert.Equal(98.0, rectGeom.Rect.Height, 3);
            Assert.Equal(7.0, rectGeom.RadiusX, 3);
            Assert.Equal(7.0, rectGeom.RadiusY, 3);

            // Disabling clears clip cleanly
            RoundedClipHelper.SetClipToRoundedCorners(border, false);
            Assert.Null(child.Clip);
        });
    }

    [Fact]
    public void RoundedClipHelper_AsymmetricCornerRadius_ClipsChildToFrozenStreamGeometry()
    {
        RunOnSta(() =>
        {
            var child = new Grid();
            var border = new Border
            {
                Width = 160,
                Height = 80,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8, 0, 0, 8),
                Child = child
            };

            RoundedClipHelper.SetClipToRoundedCorners(border, true);
            border.Measure(new Size(160, 80));
            border.Arrange(new Rect(0, 0, 160, 80));
            border.UpdateLayout();

            Assert.NotNull(child.Clip);
            var streamGeom = Assert.IsType<StreamGeometry>(child.Clip);
            Assert.True(streamGeom.IsFrozen);
        });
    }

    [Fact]
    public void MotionHelper_EasingAndHoverDefaults_AreFrozenAndValid()
    {
        Assert.True(((Freezable)MotionHelper.EaseHover).IsFrozen);
        Assert.True(((Freezable)MotionHelper.EaseSonner).IsFrozen);
        Assert.True(((Freezable)MotionHelper.EaseOut).IsFrozen);
        Assert.True(MotionHelper.DurationHoverOut.TimeSpan > MotionHelper.DurationHoverIn.TimeSpan);
        Assert.Equal(TimeSpan.FromMilliseconds(400), MotionHelper.DurationToast.TimeSpan);
    }
}
