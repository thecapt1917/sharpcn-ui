using System.Windows;
using SharpCN.Primitives;

namespace SharpCN.Tests;

public sealed class PopupPlacementHelperTests
{
    private static readonly Rect WorkArea = new(0, 0, 1920, 1040);

    [Fact]
    public void ComputeRelativeOffset_BottomStart_FitsNormally()
    {
        Point offset = PopupPlacementHelper.ComputeRelativeOffset(
            popupSize: new Size(200, 120),
            targetSize: new Size(100, 32),
            targetScreenOrigin: new Point(500, 300),
            workArea: WorkArea,
            placement: SharpPopupPlacement.BottomStart,
            sideOffset: 4);

        Assert.Equal(0, offset.X);
        Assert.Equal(36, offset.Y);
    }

    [Fact]
    public void ComputeRelativeOffset_BottomStartNearBottomEdge_FlipsToTop()
    {
        Point offset = PopupPlacementHelper.ComputeRelativeOffset(
            popupSize: new Size(200, 120),
            targetSize: new Size(100, 32),
            targetScreenOrigin: new Point(500, 980),
            workArea: WorkArea,
            placement: SharpPopupPlacement.BottomStart,
            sideOffset: 4);

        // Flipped above target: -(120 + 4) = -124
        Assert.Equal(0, offset.X);
        Assert.Equal(-124, offset.Y);
    }

    [Fact]
    public void ComputeRelativeOffset_RightStartNearRightEdge_FlipsToLeft()
    {
        Point offset = PopupPlacementHelper.ComputeRelativeOffset(
            popupSize: new Size(200, 100),
            targetSize: new Size(100, 32),
            targetScreenOrigin: new Point(1800, 300),
            workArea: WorkArea,
            placement: SharpPopupPlacement.RightStart,
            sideOffset: 6);

        // Flipped left of target: -(200 + 6) = -206
        Assert.Equal(-206, offset.X);
        Assert.Equal(0, offset.Y);
    }

    [Fact]
    public void ComputeRelativeOffset_BottomStartNearRightEdge_ClampsHorizontally()
    {
        Point offset = PopupPlacementHelper.ComputeRelativeOffset(
            popupSize: new Size(240, 100),
            targetSize: new Size(80, 32),
            targetScreenOrigin: new Point(1820, 200),
            workArea: WorkArea,
            placement: SharpPopupPlacement.BottomStart,
            sideOffset: 4);

        // Screen X clamped to 1920 - 240 - 4 = 1676 -> relative = 1676 - 1820 = -144
        Assert.Equal(-144, offset.X);
        Assert.Equal(36, offset.Y);
    }
}
