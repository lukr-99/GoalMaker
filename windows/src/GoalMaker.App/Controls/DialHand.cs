using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.Controls;

/// <summary>The hand: it points at now, and dragging it previews another time.</summary>
public sealed class DialHand : FrameworkElement
{
    public DialHand()
    {
        Focusable = true;
        FocusVisualStyle = null;
        Cursor = Cursors.Hand;
    }

    public Point Centre { get; set; }

    public int Minute { get; set; }

    public string Label { get; set; } = string.Empty;

    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    protected override void OnRender(DrawingContext context)
    {
        var accent = DialGeometry.Brush(this, "GM.AccentBrush");
        var on = DialGeometry.Brush(this, "GM.OnAccentBrush");
        var knob = DialGeometry.At(Centre, DialRules.OuterRadius + 56, Minute);
        context.DrawLine(
            new Pen(accent, 3) { EndLineCap = PenLineCap.Round },
            DialGeometry.At(Centre, DialGeometry.CentreRadius, Minute),
            DialGeometry.At(Centre, DialRules.OuterRadius + 44, Minute));
        var text = DialGeometry.Text(this, Label, 16, on, "GM.NumberFont");
        var tag = new Rect(knob.X - (text.Width / 2) - 9, knob.Y - 14, text.Width + 18, 28);
        context.DrawRoundedRectangle(accent, IsKeyboardFocused ? new Pen(DialGeometry.Brush(this, "GM.TextBrush"), 3) : null, tag, 14, 14);
        DialGeometry.DrawCentred(context, text, knob);
    }
}
