namespace SharpCN.Primitives;

/// <summary>
/// Specifies the preferred placement side and alignment of a <see cref="SharpPopup"/> relative to its target.
/// </summary>
public enum SharpPopupPlacement
{
    /// <summary>Below the target, aligned to its left edge.</summary>
    BottomStart,
    /// <summary>Below the target, horizontally centered.</summary>
    BottomCenter,
    /// <summary>Below the target, aligned to its right edge.</summary>
    BottomEnd,
    /// <summary>Above the target, aligned to its left edge.</summary>
    TopStart,
    /// <summary>Above the target, horizontally centered.</summary>
    TopCenter,
    /// <summary>Above the target, aligned to its right edge.</summary>
    TopEnd,
    /// <summary>To the right of the target, aligned to its top edge.</summary>
    RightStart,
    /// <summary>To the right of the target, vertically centered.</summary>
    RightCenter,
    /// <summary>To the right of the target, aligned to its bottom edge.</summary>
    RightEnd,
    /// <summary>To the left of the target, aligned to its top edge.</summary>
    LeftStart,
    /// <summary>To the left of the target, vertically centered.</summary>
    LeftCenter,
    /// <summary>To the left of the target, aligned to its bottom edge.</summary>
    LeftEnd
}
