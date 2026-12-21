using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace GoalMaker.App.Controls;

/// <summary>What a screen reader hears for a block: a button named by its task and times; invoking it ticks it.</summary>
public sealed class DialArcPeer(DialArc owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider
{
    public void Invoke() => owner.Dispatcher.BeginInvoke(() => (owner.Parent as DialRing)?.Complete(owner.Item.Id));

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Invoke ? this : base.GetPattern(patternInterface);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

    protected override string GetClassNameCore() => nameof(DialArc);

    protected override string GetNameCore() => owner.Item.AccessibleName;

    protected override bool IsControlElementCore() => true;

    protected override bool IsContentElementCore() => true;
}
