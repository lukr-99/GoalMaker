using System.Globalization;
using System.Windows;
using System.Windows.Media;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.Controls;

/// <summary>The ring's shapes and text (docs/day-dial.md), in ring units: the band runs from 300 to 384.</summary>
public static class DialGeometry
{
    public const double HabitRadius = 262;
    public const double CentreRadius = 232;
    public const double NumberRadius = 410;

    public static Point Polar(Point centre, double radius, double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return new Point(centre.X + (radius * Math.Sin(radians)), centre.Y - (radius * Math.Cos(radians)));
    }

    public static Point At(Point centre, double radius, double minute) => Polar(centre, radius, DialRules.Angle(minute));

    /// <summary>A stretch of the band between two radii, from one day minute to another, clockwise.</summary>
    public static Geometry Sector(Point centre, double inner, double outer, double from, double to)
    {
        var sweep = Math.Clamp((to - from) / DialRules.Day * 360, 0.6, 359.8);
        var start = DialRules.Angle(from);
        var end = start + sweep;
        var large = sweep > 180;
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(Polar(centre, outer, start), isFilled: true, isClosed: true);
            context.ArcTo(Polar(centre, outer, end), new Size(outer, outer), 0, large, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
            context.LineTo(Polar(centre, inner, end), isStroked: true, isSmoothJoin: false);
            context.ArcTo(Polar(centre, inner, start), new Size(inner, inner), 0, large, SweepDirection.Counterclockwise, isStroked: true, isSmoothJoin: false);
        }

        geometry.Freeze();
        return geometry;
    }

    public static FormattedText Text(FrameworkElement element, string text, double size, Brush brush, string font = "GM.BodyFont", double? width = null)
    {
        var family = element.TryFindResource(font) as FontFamily ?? SystemFonts.MessageFontFamily;
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            size,
            brush,
            VisualTreeHelper.GetDpi(element).PixelsPerDip);
        if (width is { } most)
        {
            formatted.MaxTextWidth = most;
            formatted.MaxLineCount = 1;
            formatted.Trimming = TextTrimming.CharacterEllipsis;
        }

        return formatted;
    }

    public static void DrawCentred(DrawingContext context, FormattedText text, Point at) =>
        context.DrawText(text, new Point(at.X - (text.Width / 2), at.Y - (text.Height / 2)));

    public static Brush Brush(FrameworkElement element, string key) => element.TryFindResource(key) as Brush ?? Brushes.Gray;

    public static Brush Faded(Brush brush, double opacity)
    {
        var copy = brush.Clone();
        copy.Opacity = opacity;
        copy.Freeze();
        return copy;
    }
}
