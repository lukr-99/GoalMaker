using System.Globalization;
using System.Windows;
using System.Windows.Media;
using GoalMaker.App.ViewModels;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.Controls;

/// <summary>
/// What lies under the blocks: the track, the night, the time gone by, the hours, the booked stretches,
/// the seam where the day ends, and the words in the middle.
/// </summary>
public sealed class DialBackdrop : FrameworkElement
{
    public DialViewModel? ViewModel { get; set; }

    public Point Centre { get; set; }

    /// <summary>The block under the pointer or the keyboard, told about in the middle.</summary>
    public DialTaskViewModel? Focused { get; set; }

    protected override void OnRender(DrawingContext context)
    {
        if (ViewModel is not { } face)
        {
            return;
        }

        var surface = DialGeometry.Brush(this, "GM.SurfaceBrush");
        var outline = DialGeometry.Brush(this, "GM.OutlineBrush");
        var muted = DialGeometry.Brush(this, "GM.TextMutedBrush");
        var accent = DialGeometry.Brush(this, "GM.AccentBrush");
        var danger = DialGeometry.Brush(this, "GM.DangerBrush");
        var dayStart = DialRules.DayStart(face.StartHour);
        var dayEnd = dayStart + DialRules.Day;

        context.DrawEllipse(null, new Pen(surface, DialRules.OuterRadius - DialRules.InnerRadius), Centre, DialRules.RingRadius, DialRules.RingRadius);
        var rim = new Pen(DialGeometry.Faded(outline, 0.5), 1);
        context.DrawEllipse(null, rim, Centre, DialRules.InnerRadius, DialRules.InnerRadius);
        context.DrawEllipse(null, rim, Centre, DialRules.OuterRadius, DialRules.OuterRadius);

        // The night, before waking and after bed.
        var night = DialGeometry.Faded(muted, 0.16);
        if (face.Wake > dayStart)
        {
            Band(context, night, dayStart, face.Wake);
        }

        if (face.Bed < dayEnd)
        {
            Band(context, night, Math.Max(face.Bed, dayStart), dayEnd);
        }

        if (face.IsToday && face.ViewMinute > dayStart)
        {
            Band(context, DialGeometry.Faded(outline, 0.22), dayStart, face.ViewMinute);
        }

        for (var hour = 0; hour < 24; hour++)
        {
            var major = hour % 3 == 0;
            context.DrawLine(
                new Pen(DialGeometry.Faded(muted, major ? 0.8 : 0.4), major ? 2 : 1),
                DialGeometry.At(Centre, DialRules.OuterRadius + 2, hour * 60),
                DialGeometry.At(Centre, DialRules.OuterRadius + (major ? 12 : 7), hour * 60));
            if (major)
            {
                var number = DialGeometry.Text(this, hour.ToString("00", CultureInfo.CurrentCulture), 19, muted, "GM.NumberFont");
                DialGeometry.DrawCentred(context, number, DialGeometry.At(Centre, DialGeometry.NumberRadius, hour * 60));
            }
        }

        foreach (var (start, end) in face.Booked)
        {
            context.DrawGeometry(danger, null, DialGeometry.Sector(Centre, DialRules.OuterRadius + 14, DialRules.OuterRadius + 19, start, end));
        }

        // The seam: where this day ends and the next begins.
        context.DrawLine(
            new Pen(accent, 3) { DashStyle = DashStyles.Dash },
            DialGeometry.At(Centre, DialRules.InnerRadius - 14, dayStart),
            DialGeometry.At(Centre, DialRules.OuterRadius + 14, dayStart));
        DialGeometry.DrawCentred(context, DialGeometry.Text(this, Resource("Dial.DayEnds"), 14, muted), DialGeometry.At(Centre, DialRules.InnerRadius - 28, dayStart));

        Words(context, face, muted, face.IsOver ? danger : accent);
    }

    private void Band(DrawingContext context, Brush brush, double from, double to) =>
        context.DrawGeometry(brush, null, DialGeometry.Sector(Centre, DialRules.InnerRadius, DialRules.OuterRadius, from, to));

    private void Words(DrawingContext context, DialViewModel face, Brush muted, Brush load)
    {
        const double Width = 340;
        var text = DialGeometry.Brush(this, "GM.TextBrush");
        void Line(string words, double size, Brush brush, double y, string font = "GM.BodyFont")
        {
            if (words.Length == 0)
            {
                return;
            }

            var formatted = DialGeometry.Text(this, words, size, brush, font, Width);
            formatted.TextAlignment = TextAlignment.Center;
            context.DrawText(formatted, new Point(Centre.X - (Width / 2), Centre.Y + y));
        }

        if (Focused is { Start: { } start } block)
        {
            Line(block.Title, 26, text, -54, "GM.BodyStrongFont");
            var range = face.Range(start, block.Length);
            Line(range, 24, text, -12, "GM.NumberFont");
            // While a block is dragged the detail is often the range again; say it once.
            Line(block.Detail == range ? string.Empty : block.Detail, 18, muted, 24);
            return;
        }

        Line(face.DayTitle, 20, muted, -90);
        if (face.IsToday)
        {
            Line(face.Clock(face.ViewMinute), 60, text, -62, "GM.NumberFont");
            Line(face.LoadText, 28, load, 20, "GM.BodyStrongFont");
        }
        else
        {
            Line(face.LoadText, 38, load, -34, "GM.BodyStrongFont");
        }

        Line(face.NotesText, 18, muted, 60);
        Line(face.EventsText, 18, muted, 90);
    }

    private string Resource(string key) => TryFindResource(key) as string ?? key;
}
