using System.Windows;
using System.Windows.Controls;

namespace SharpCN.Controls;

/// <summary>
/// A layout decorator that constrains its child to a specific width-to-height <see cref="Ratio"/>.
/// </summary>
public class AspectRatio : Decorator
{
    /// <summary>Identifies the <see cref="Ratio"/> dependency property.</summary>
    public static readonly DependencyProperty RatioProperty =
        DependencyProperty.Register(
            nameof(Ratio),
            typeof(double),
            typeof(AspectRatio),
            new FrameworkPropertyMetadata(16.0 / 9.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Gets or sets the target width-to-height ratio (for example, 16/9 = 1.7778, 4/3 = 1.3333, 1.0).</summary>
    public double Ratio
    {
        get => (double)GetValue(RatioProperty);
        set => SetValue(RatioProperty, value);
    }

    /// <summary>
    /// Computes the constrained size for <paramref name="availableSize"/> and <paramref name="ratio"/>.
    /// </summary>
    public static Size ComputeSize(Size availableSize, double ratio)
    {
        double safeRatio = double.IsNaN(ratio) || double.IsInfinity(ratio) || ratio <= 0 ? 1.0 : ratio;
        bool hasWidth = !double.IsInfinity(availableSize.Width);
        bool hasHeight = !double.IsInfinity(availableSize.Height);

        if (hasWidth && hasHeight)
        {
            double w = availableSize.Width;
            double h = w / safeRatio;
            if (h <= availableSize.Height)
            {
                return new Size(w, h);
            }

            h = availableSize.Height;
            w = h * safeRatio;
            return new Size(w, h);
        }

        if (hasWidth)
        {
            return new Size(availableSize.Width, availableSize.Width / safeRatio);
        }

        if (hasHeight)
        {
            return new Size(availableSize.Height * safeRatio, availableSize.Height);
        }

        return new Size(0, 0);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size constraint)
    {
        Size targetSize = ComputeSize(constraint, Ratio);

        if (Child is null)
        {
            return targetSize;
        }

        if (double.IsInfinity(constraint.Width) && double.IsInfinity(constraint.Height))
        {
            Child.Measure(constraint);
            double w = Child.DesiredSize.Width;
            double safeRatio = double.IsNaN(Ratio) || double.IsInfinity(Ratio) || Ratio <= 0 ? 1.0 : Ratio;
            return new Size(w, w / safeRatio);
        }

        Child.Measure(targetSize);
        return targetSize;
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (Child is not null)
        {
            Size fitted = ComputeSize(arrangeSize, Ratio);
            double x = (arrangeSize.Width - fitted.Width) / 2.0;
            double y = (arrangeSize.Height - fitted.Height) / 2.0;
            Child.Arrange(new Rect(x, y, fitted.Width, fitted.Height));
        }

        return arrangeSize;
    }
}
