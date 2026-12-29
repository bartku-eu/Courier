using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;

namespace Courier;

/// <summary>Compact square switch used by the settings page instead of the default Fluent ToggleSwitch.</summary>
public sealed class SettingsSwitch : ToggleButton
{
    public IBrush? OnBrush { get; set; }
    public IBrush? OffBrush { get; set; }
    public IBrush? TrackBorder { get; set; }
    public IBrush? TrackHover { get; set; }
    public IBrush? KnobOn { get; set; }
    public IBrush? KnobOff { get; set; }
    public IBrush? FocusRing { get; set; }

    public SettingsSwitch()
    {
        Width = 44; Height = 24; MinWidth = 44; MinHeight = 24; MaxWidth = 44; MaxHeight = 24;
        Padding = new Thickness(0); Focusable = true; Cursor = new Cursor(StandardCursorType.Hand);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCheckedProperty || change.Property == IsFocusedProperty ||
            change.Property == IsPointerOverProperty || change.Property == IsPressedProperty)
            InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var w = Bounds.Width; var h = Bounds.Height;
        if (w <= 1 || h <= 1) return;
        var on = IsChecked == true;
        var border = on ? OnBrush : IsPointerOver || IsPressed ? TrackHover ?? TrackBorder : TrackBorder;
        context.DrawRectangle(on ? OnBrush : OffBrush, new Pen(border ?? Brushes.Transparent, 1), new Rect(0.5, 0.5, w - 1, h - 1), 4, 4);
        var knob = Math.Min(18, h - 6);
        var x = on ? w - knob - 3 : 3;
        var y = (h - knob) / 2;
        context.DrawRectangle(on ? KnobOn : KnobOff, null, new Rect(x, y, knob, knob), 3, 3);
        if (IsFocused && FocusRing != null)
            context.DrawRectangle(null, new Pen(FocusRing, 1.5), new Rect(1, 1, w - 2, h - 2), 3, 3);
    }
}

/// <summary>
/// Two-child settings row: label block left and control right on wide pages;
/// stacks the control below the label when the card becomes narrow.
/// </summary>
public sealed class SettingsRow : Panel
{
    public double StackBelowWidth { get; set; } = 620;
    public double HorizontalSpacing { get; set; } = 24;
    public double VerticalSpacing { get; set; } = 10;
    public double LeftWidth { get; set; } = double.NaN;
    public bool RightAligned { get; set; } = true;

    bool stacked;
    double fallback = 800;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children.Count == 0) return new Size(0, 0);
        var left = Children[0];
        var right = Children.Count > 1 ? Children[1] : null;
        var width = double.IsInfinity(availableSize.Width) || availableSize.Width <= 0 ? fallback : availableSize.Width;
        if (right == null)
        {
            left.Measure(new Size(width, double.PositiveInfinity));
            return new Size(width, left.DesiredSize.Height);
        }
        stacked = width < StackBelowWidth;
        if (stacked)
        {
            left.Measure(new Size(width, double.PositiveInfinity));
            right.Measure(new Size(width, double.PositiveInfinity));
            return new Size(width, left.DesiredSize.Height + VerticalSpacing + right.DesiredSize.Height);
        }
        if (!double.IsNaN(LeftWidth))
        {
            left.Measure(new Size(LeftWidth, double.PositiveInfinity));
            var rightX = LeftWidth + HorizontalSpacing;
            right.Measure(new Size(Math.Max(0, width - rightX), double.PositiveInfinity));
            return new Size(width, Math.Max(left.DesiredSize.Height, right.DesiredSize.Height));
        }
        if (RightAligned)
        {
            right.Measure(new Size(width, double.PositiveInfinity));
            var rightWidth = right.DesiredSize.Width;
            var leftWidth = Math.Max(0, width - rightWidth - HorizontalSpacing);
            left.Measure(new Size(leftWidth, double.PositiveInfinity));
            return new Size(width, Math.Max(left.DesiredSize.Height, right.DesiredSize.Height));
        }
        right.Measure(new Size(width, double.PositiveInfinity));
        left.Measure(new Size(width, double.PositiveInfinity));
        return new Size(width, Math.Max(left.DesiredSize.Height, right.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children.Count == 0) return finalSize;
        var left = Children[0];
        var right = Children.Count > 1 ? Children[1] : null;
        var width = finalSize.Width;
        if (right == null)
        {
            left.Arrange(new Rect(0, 0, width, left.DesiredSize.Height));
            return finalSize;
        }
        if (stacked)
        {
            left.Arrange(new Rect(0, 0, width, left.DesiredSize.Height));
            right.Arrange(new Rect(0, left.DesiredSize.Height + VerticalSpacing, width, right.DesiredSize.Height));
            return finalSize;
        }
        double leftWidth, rightX, rightWidth;
        if (!double.IsNaN(LeftWidth))
        {
            leftWidth = LeftWidth;
            rightX = leftWidth + HorizontalSpacing;
            rightWidth = Math.Max(0, width - rightX);
        }
        else if (RightAligned)
        {
            rightWidth = right.DesiredSize.Width;
            rightX = Math.Max(0, width - rightWidth);
            leftWidth = Math.Max(0, rightX - HorizontalSpacing);
        }
        else
        {
            leftWidth = width / 2;
            rightX = leftWidth + HorizontalSpacing;
            rightWidth = Math.Max(0, width - rightX);
        }
        var height = Math.Max(left.DesiredSize.Height, right.DesiredSize.Height);
        left.Arrange(new Rect(0, (height - left.DesiredSize.Height) / 2, leftWidth, left.DesiredSize.Height));
        right.Arrange(new Rect(rightX, (height - right.DesiredSize.Height) / 2, rightWidth, right.DesiredSize.Height));
        return finalSize;
    }
}
