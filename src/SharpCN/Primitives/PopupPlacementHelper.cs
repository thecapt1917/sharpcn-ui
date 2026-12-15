using System.Windows;

namespace SharpCN.Primitives;

/// <summary>
/// Pure geometry calculations for <see cref="SharpPopup"/> placement with monitor work-area
/// collision flipping and edge clamping.
/// </summary>
public static class PopupPlacementHelper
{
    /// <summary>
    /// Computes the popup position relative to the target element's top-left corner,
    /// flipping to the opposite side if the preferred side overflows <paramref name="workArea"/>.
    /// </summary>
    /// <param name="popupSize">Measured popup size in DIPs.</param>
    /// <param name="targetSize">Placement target size in DIPs.</param>
    /// <param name="targetScreenOrigin">Top-left corner of the placement target in screen DIPs.</param>
    /// <param name="workArea">Current monitor work area in screen DIPs.</param>
    /// <param name="placement">Preferred placement side and alignment.</param>
    /// <param name="sideOffset">Gap in DIPs between target and popup along the primary axis.</param>
    /// <param name="alignOffset">Additional offset in DIPs along the cross axis.</param>
    /// <returns>The popup top-left offset relative to the target's top-left corner.</returns>
    public static Point ComputeRelativeOffset(
        Size popupSize,
        Size targetSize,
        Point targetScreenOrigin,
        Rect workArea,
        SharpPopupPlacement placement,
        double sideOffset = 4.0,
        double alignOffset = 0.0)
    {
        Point preferred = ComputeRawOffset(popupSize, targetSize, placement, sideOffset, alignOffset);
        double screenX = targetScreenOrigin.X + preferred.X;
        double screenY = targetScreenOrigin.Y + preferred.Y;

        if (!workArea.IsEmpty && workArea.Width > 0 && workArea.Height > 0)
        {
            if (IsVerticalSide(placement))
            {
                bool overflowsBottom = placement is SharpPopupPlacement.BottomStart or SharpPopupPlacement.BottomCenter or SharpPopupPlacement.BottomEnd
                    && (screenY + popupSize.Height > workArea.Bottom);
                bool overflowsTop = placement is SharpPopupPlacement.TopStart or SharpPopupPlacement.TopCenter or SharpPopupPlacement.TopEnd
                    && (screenY < workArea.Top);

                if (overflowsBottom || overflowsTop)
                {
                    Point flipped = ComputeRawOffset(popupSize, targetSize, FlipPlacement(placement), sideOffset, alignOffset);
                    double flippedY = targetScreenOrigin.Y + flipped.Y;

                    bool flippedFitsBetter = overflowsBottom
                        ? flippedY >= workArea.Top
                        : (flippedY + popupSize.Height <= workArea.Bottom);

                    if (flippedFitsBetter)
                    {
                        screenY = flippedY;
                    }
                }
            }
            else
            {
                bool overflowsRight = placement is SharpPopupPlacement.RightStart or SharpPopupPlacement.RightCenter or SharpPopupPlacement.RightEnd
                    && (screenX + popupSize.Width > workArea.Right);
                bool overflowsLeft = placement is SharpPopupPlacement.LeftStart or SharpPopupPlacement.LeftCenter or SharpPopupPlacement.LeftEnd
                    && (screenX < workArea.Left);

                if (overflowsRight || overflowsLeft)
                {
                    Point flipped = ComputeRawOffset(popupSize, targetSize, FlipPlacement(placement), sideOffset, alignOffset);
                    double flippedX = targetScreenOrigin.X + flipped.X;

                    bool flippedFitsBetter = overflowsRight
                        ? flippedX >= workArea.Left
                        : (flippedX + popupSize.Width <= workArea.Right);

                    if (flippedFitsBetter)
                    {
                        screenX = flippedX;
                    }
                }
            }

            // Clamp within workArea bounds with a small margin.
            const double margin = 4.0;
            double maxX = Math.Max(workArea.Left + margin, workArea.Right - popupSize.Width - margin);
            double maxY = Math.Max(workArea.Top + margin, workArea.Bottom - popupSize.Height - margin);

            screenX = Math.Clamp(screenX, workArea.Left + margin, maxX);
            screenY = Math.Clamp(screenY, workArea.Top + margin, maxY);
        }

        return new Point(
            Math.Round(screenX - targetScreenOrigin.X),
            Math.Round(screenY - targetScreenOrigin.Y));
    }

    internal static Point ComputeRawOffset(
        Size popupSize,
        Size targetSize,
        SharpPopupPlacement placement,
        double sideOffset,
        double alignOffset)
    {
        double x = placement switch
        {
            SharpPopupPlacement.BottomStart or SharpPopupPlacement.TopStart => alignOffset,
            SharpPopupPlacement.BottomCenter or SharpPopupPlacement.TopCenter => (targetSize.Width - popupSize.Width) * 0.5 + alignOffset,
            SharpPopupPlacement.BottomEnd or SharpPopupPlacement.TopEnd => targetSize.Width - popupSize.Width + alignOffset,
            SharpPopupPlacement.RightStart or SharpPopupPlacement.RightCenter or SharpPopupPlacement.RightEnd => targetSize.Width + sideOffset,
            SharpPopupPlacement.LeftStart or SharpPopupPlacement.LeftCenter or SharpPopupPlacement.LeftEnd => -popupSize.Width - sideOffset,
            _ => 0
        };

        double y = placement switch
        {
            SharpPopupPlacement.BottomStart or SharpPopupPlacement.BottomCenter or SharpPopupPlacement.BottomEnd => targetSize.Height + sideOffset,
            SharpPopupPlacement.TopStart or SharpPopupPlacement.TopCenter or SharpPopupPlacement.TopEnd => -popupSize.Height - sideOffset,
            SharpPopupPlacement.RightStart or SharpPopupPlacement.LeftStart => alignOffset,
            SharpPopupPlacement.RightCenter or SharpPopupPlacement.LeftCenter => (targetSize.Height - popupSize.Height) * 0.5 + alignOffset,
            SharpPopupPlacement.RightEnd or SharpPopupPlacement.LeftEnd => targetSize.Height - popupSize.Height + alignOffset,
            _ => 0
        };

        return new Point(x, y);
    }

    private static bool IsVerticalSide(SharpPopupPlacement placement) =>
        placement is SharpPopupPlacement.BottomStart or SharpPopupPlacement.BottomCenter or SharpPopupPlacement.BottomEnd
            or SharpPopupPlacement.TopStart or SharpPopupPlacement.TopCenter or SharpPopupPlacement.TopEnd;

    private static SharpPopupPlacement FlipPlacement(SharpPopupPlacement placement) =>
        placement switch
        {
            SharpPopupPlacement.BottomStart => SharpPopupPlacement.TopStart,
            SharpPopupPlacement.BottomCenter => SharpPopupPlacement.TopCenter,
            SharpPopupPlacement.BottomEnd => SharpPopupPlacement.TopEnd,
            SharpPopupPlacement.TopStart => SharpPopupPlacement.BottomStart,
            SharpPopupPlacement.TopCenter => SharpPopupPlacement.BottomCenter,
            SharpPopupPlacement.TopEnd => SharpPopupPlacement.BottomEnd,
            SharpPopupPlacement.RightStart => SharpPopupPlacement.LeftStart,
            SharpPopupPlacement.RightCenter => SharpPopupPlacement.LeftCenter,
            SharpPopupPlacement.RightEnd => SharpPopupPlacement.LeftEnd,
            SharpPopupPlacement.LeftStart => SharpPopupPlacement.RightStart,
            SharpPopupPlacement.LeftCenter => SharpPopupPlacement.RightCenter,
            SharpPopupPlacement.LeftEnd => SharpPopupPlacement.RightEnd,
            _ => placement
        };
}
