using Avalonia;
using Avalonia.Styling;

namespace Metered.Controls;

/// <summary>
/// What an override's props give a part that is a Metered control: a setter of one of its properties (Base Web's plain
/// props, spread over the owner's own) and the nested overrides of its own (<c>props.overrides</c>), and Base Web's
/// <c>mergeOverrides</c> of those over the owner's.
/// </summary>
internal static class OverrideProps
{
    /// <summary>
    /// The setter of <paramref name="property"/> an override gives its part: its props theme's, else its style theme's (the
    /// props are merged over the style, so theirs wins), each its own last, else the nearest in what it is based on; none
    /// without one.
    /// </summary>
    public static Setter? Find(Override? entry, AvaloniaProperty property)
    {
        foreach (var start in new[] { entry?.Props, entry?.Style })
        {
            for (var theme = start; theme is not null; theme = theme.BasedOn)
            {
                if (theme.Setters.OfType<Setter>().LastOrDefault(s => s.Property == property) is { } setter) return setter;
            }
        }

        return null;
    }

    /// <summary>Whether an override sets <paramref name="property"/> on its part: Base Web's prop given, which wins.</summary>
    public static bool Sets(Override? entry, AvaloniaProperty property) => Find(entry, property) is not null;

    /// <summary>
    /// The nested overrides an override gives its part (Base Web's <c>props.overrides</c>): its setter of
    /// <paramref name="overrides"/>, whose value is the collection itself; none without one, or for a resource or a binding.
    /// </summary>
    public static OverrideCollection? Nested(Override? entry, AvaloniaProperty overrides) =>
        Find(entry, overrides)?.Value as OverrideCollection;

    /// <summary>
    /// Base Web's <c>mergeOverrides(target, source)</c>: the owner's overrides with an app's over them, part by part: the
    /// app's component replacing, its style and props merged over (<c>mergeOverride</c>); a part only one gives, as it is.
    /// </summary>
    public static OverrideCollection Merge(IEnumerable<Override> mine, IEnumerable<Override>? app)
    {
        var all = new OverrideCollection();
        var theirs = app?.ToList() ?? [];
        foreach (var m in mine)
        {
            var a = theirs.FirstOrDefault(o => o.Part == m.Part);
            if (a is not null) theirs.Remove(a);
            all.Add(new Override
            {
                Part = m.Part,
                Component = a?.Component ?? m.Component,
                Style = Both(m.Style, a?.Style),
                Props = Both(m.Props, a?.Props),
            });
        }

        foreach (var a in theirs) all.Add(a);
        return all;
    }

    /// <summary>
    /// Two themes as one, the second's winning (Base Web's mergeConfigurationOverrides). A first with a base of its own is
    /// used as it is (ADR 0001), so the second is layered over it, keeping its base; a second with a base of its own, as it is.
    /// </summary>
    private static ControlTheme? Both(ControlTheme? first, ControlTheme? second)
    {
        if (first is null || second is null) return second ?? first;
        if (first.BasedOn is null || second.BasedOn is not null) return Select.Combine(first, second);
        var cache = Layered.GetOrCreateValue(first);
        lock (cache)
        {
            if (cache.TryGetValue(second, out var both)) return both;
            both = new ControlTheme(second.TargetType ?? first.TargetType!) { BasedOn = first };
            foreach (var s in second.Setters) both.Setters.Add(s);
            foreach (var c in second.Children) both.Children.Add(c);
            foreach (var a in second.Animations) both.Animations.Add(a);
            cache[second] = both;
            return both;
        }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ControlTheme, Dictionary<ControlTheme, ControlTheme>> Layered = new();
}
