using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;

namespace Metered.Controls;

/// <summary>
/// The ProgressBarRounded's automation peer: Base Web's <c>role="progressbar"</c> with <c>aria-valuenow</c> the
/// progress, <c>aria-valuemin</c> 0 and <c>aria-valuemax</c> 1, read only; named by the app
/// (<c>AutomationProperties.Name</c>, Base Web's <c>ariaLabel</c> or <c>aria-label</c>) or as Base Web names it,
/// "50% complete". A control and a content element, so UI Automation's views include it. Base Web's
/// <c>aria-live="polite"</c> is the theme's live setting; the name's change and the value's are raised as they change.
/// </summary>
public class ProgressBarRoundedAutomationPeer : ControlAutomationPeer, IRangeValueProvider
{
    private string? _name;
    private double _value;

    public ProgressBarRoundedAutomationPeer(ProgressBarRounded owner)
        : base(owner)
    {
        _name = GetName();
        _value = owner.Progress;
        owner.PropertyChanged += OnOwnerPropertyChanged;
    }

    private new ProgressBarRounded Owner => (ProgressBarRounded)base.Owner;

    /// <summary>Base Web's <c>aria-valuenow</c>: the progress as given, unclamped.</summary>
    public double Value => Owner.Progress;

    /// <summary>Base Web's <c>aria-valuemin</c>.</summary>
    public double Minimum => 0;

    /// <summary>Base Web's <c>aria-valuemax</c>.</summary>
    public double Maximum => 1;

    /// <summary>A progress bar's value isn't the user's to set.</summary>
    public bool IsReadOnly => true;

    public double SmallChange => 0;

    public double LargeChange => 0;

    public void SetValue(double value) => throw new InvalidOperationException("A progress bar's value is read only.");

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;

    protected override string? GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : Owner.DefaultAccessibleName;

    protected override bool IsControlElementCore() => true;

    protected override bool IsContentElementCore() => true;

    private void OnOwnerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ProgressBarRounded.ProgressProperty)
        {
            var value = Owner.Progress;
            if (!value.Equals(_value)) RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, _value, value);
            _value = value;
        }
        else if (e.Property != AutomationProperties.NameProperty && e.Property != AutomationProperties.LabeledByProperty) return;

        var name = GetName();
        if (name == _name) return;
        RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, _name, name);
        _name = name;
    }
}
