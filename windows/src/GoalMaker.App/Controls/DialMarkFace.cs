using System.Windows;
using System.Windows.Media;

namespace GoalMaker.App.Controls;

/// <summary>A habit's mark on the inner ring: its sign, with how far today has come around it.</summary>
public sealed class DialMarkFace(string sign, double fraction, bool done) : FrameworkElement
{
    protected override Size MeasureOverride(Size availableSize) => new(36, 36);

    protected override void OnRender(DrawingContext context)
    {
        var centre = new Point(18, 18);
        var accent = DialGeometry.Brush(this, "GM.AccentBrush");
        var fill = done ? DialGeometry.Faded(accent, 0.3) : DialGeometry.Brush(this, "GM.SurfaceBrush");
        context.DrawEllipse(fill, new Pen(DialGeometry.Brush(this, "GM.OutlineBrush"), 1.5), centre, 16, 16);
        if (fraction >= 1)
        {
            context.DrawEllipse(null, new Pen(accent, 3), centre, 16, 16);
        }
        else if (fraction > 0)
        {
            var arc = new StreamGeometry();
            using (var draw = arc.Open())
            {
                draw.BeginFigure(DialGeometry.Polar(centre, 16, 0), isFilled: false, isClosed: false);
                draw.ArcTo(DialGeometry.Polar(centre, 16, fraction * 360), new Size(16, 16), 0, fraction > 0.5, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
            }

            context.DrawGeometry(null, new Pen(accent, 3), arc);
        }

        DialGeometry.DrawCentred(context, DialGeometry.Text(this, sign, 17, DialGeometry.Brush(this, "GM.TextBrush")), centre);
    }
}
