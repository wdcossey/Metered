using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Metered.Controls;

namespace Metered.Tests.Repository;

/// <summary>
/// No part with a border and a radius is drawn as an Avalonia <see cref="Border"/> draws one (#234). A Border, and a
/// content presenter, which draws its own the same way, strokes its border along the middle of its width round its radius,
/// so both its curves are half the border's width rounder than CSS's; <see cref="OutlinedBox"/> draws CSS's. So no control
/// theme in <c>src/Metered.Themes/Controls/</c> whose target is a Border or a content presenter (or derives from one) sets
/// a border width and a radius that aren't zero, in any state (with the theme it is based on); no style for such an
/// element of a theme's template (<c>/template/ Border#X</c>) sets both; and no such element in a template has both, by
/// its own attributes, its theme's setters (its <c>Theme</c>, or its type's default) and every style of its control's theme
/// that reaches it through <c>/template/</c> by its name or its type, in any state, together. A resource or a binding counts as not zero. The exceptions are named here with their
/// reason. Not read: a templated control left on another theme's template (every Metered control theme sets its own), and
/// C#'s own boxes (none sets a border).
/// </summary>
internal static class BorderCornerGuard
{
    private const string Folder = "src/Metered.Themes/Controls/";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The themes allowed both, each for a reason a test holds (BorderCornersTests).</summary>
    internal static readonly IReadOnlyDictionary<string, string> Allowed = new Dictionary<string, string>
    {
        // A 16 px circle under a 4 px border: the middle stroke, its radius clamped to the box, is CSS's ring.
        ["HintDot.StyledBadge"] = "a circle, which the middle stroke draws as CSS does",
    };

    internal static IReadOnlyList<string> Check(IEnumerable<(string Path, Func<Stream> Open)> files)
    {
        var failures = new List<string>();
        var docs = new List<(string Path, XDocument Doc)>();
        foreach (var (path, open) in files)
        {
            if (!path.StartsWith(Folder, StringComparison.Ordinal) || !path.EndsWith(".axaml", StringComparison.Ordinal)) continue;
            using var stream = open();
            docs.Add((path, XDocument.Load(stream)));
        }

        var all = docs.SelectMany(d => d.Doc.Descendants().Where(e => e.Name.LocalName == "ControlTheme")).ToList();
        // The themes by key, and a type's default theme (keyed by its {x:Type}).
        var themes = all.Where(t => t.Attribute(X + "Key") is not null).GroupBy(t => (string)t.Attribute(X + "Key")!).ToDictionary(g => g.Key, g => g.Last());
        var defaults = all.Where(t => ((string?)t.Attribute(X + "Key"))?.StartsWith("{x:Type ", StringComparison.Ordinal) == true)
            .GroupBy(t => Resolve(t, (string)t.Attribute(X + "Key")!)!).ToDictionary(g => g.Key, g => g.Last());

        // What a theme sets on its own target, in any state (not in its /template/ styles, which set another element), and
        // what the theme it is based on sets.
        List<XElement> ThemeSetters(XElement theme)
        {
            var own = OwnSetters(theme);
            return ResourceKey((string?)theme.Attribute("BasedOn")) is { } based && themes.TryGetValue(based, out var parent) && parent != theme
                ? [.. own, .. ThemeSetters(parent)]
                : own;
        }

        foreach (var (path, doc) in docs)
        {
            foreach (var theme in doc.Descendants().Where(e => e.Name.LocalName == "ControlTheme"))
            {
                var key = (string?)theme.Attribute(X + "Key") ?? (string?)theme.Attribute("TargetType") ?? "?";
                if (!Allowed.ContainsKey(key) && DrawsAsBorder(Resolve(theme, (string?)theme.Attribute("TargetType"))) &&
                    Sets(ThemeSetters(theme), "BorderThickness") && Sets(ThemeSetters(theme), "CornerRadius"))
                    failures.Add($"{path}: {key} draws a border and a radius as an Avalonia Border does: make the part an OutlinedBox (#234)");

                // A style for an element of its template, named by its type: that type's.
                foreach (var (style, target) in TemplateStyles(theme))
                {
                    var typeName = System.Text.RegularExpressions.Regex.Match(target, @"^([A-Za-z]+:)?[A-Z]\w*").Value;
                    var setters = style.Elements().Where(e => e.Name.LocalName == "Setter").ToList();
                    if (typeName.Length > 0 && DrawsAsBorder(Resolve(style, typeName)) && Sets(setters, "BorderThickness") && Sets(setters, "CornerRadius"))
                        failures.Add($"{path}: {key}'s style {style.Attribute("Selector")!.Value} draws a border and a radius as an Avalonia Border does: make the part an OutlinedBox (#234)");
                }
            }

            // An element of a template: its own attributes, its theme's setters (its Theme, or its type's default) and every
            // style of its control's theme that reaches it through /template/ (by its name or its type), in any state, together.
            foreach (var element in doc.Descendants())
            {
                if (element.Name.LocalName.Contains('.') || element.Name.Namespace == X) continue;
                var name = element.GetPrefixOfNamespace(element.Name.Namespace) is { Length: > 0 } prefix
                    ? prefix + ":" + element.Name.LocalName
                    : element.Name.LocalName;
                var type = Resolve(element, name, strict: false);
                if (!DrawsAsBorder(type)) continue;
                var themeKey = ResourceKey((string?)element.Attribute("Theme"));
                if (themeKey is not null && Allowed.ContainsKey(themeKey)) continue;
                var theme = themeKey is not null ? themes.GetValueOrDefault(themeKey) : defaults.GetValueOrDefault(type!);
                var owner = element.Ancestors().FirstOrDefault(e => e.Name.LocalName == "ControlTheme");
                var elementName = (string?)element.Attribute("Name") ?? (string?)element.Attribute(X + "Name");
                var styles = owner is null
                    ? []
                    : TemplateStyles(owner).Where(x => Reaches(x.Target, elementName, element.Name.LocalName)).SelectMany(x => x.Style.Elements().Where(e => e.Name.LocalName == "Setter")).ToList();
                bool Has(string property) =>
                    (element.Attribute(property) is { } attribute && !IsZero(attribute.Value)) ||
                    (theme is not null && Sets(ThemeSetters(theme), property)) || Sets(styles, property);
                if (Has("BorderThickness") && Has("CornerRadius"))
                    failures.Add($"{path}: a {name}{(elementName is null ? "" : "#" + elementName)} in a template draws a border and a radius as an Avalonia Border does: make it an OutlinedBox (#234)");
            }
        }

        return failures;
    }

    // A theme's styles for elements of its template, each with what follows /template/ in each selector of its list.
    private static IEnumerable<(XElement Style, string Target)> TemplateStyles(XElement theme) =>
        theme.Descendants().Where(e => e.Name.LocalName == "Style")
            .SelectMany(style => ((string?)style.Attribute("Selector") ?? "").Split(',')
                .Where(part => part.Contains("/template/"))
                .Select(part => (style, part[(part.LastIndexOf("/template/", StringComparison.Ordinal) + "/template/".Length)..].Trim())));

    // Whether a /template/ selector's target ("Border#Root:focus", "#Root", "Border") reaches an element of this name and type.
    private static bool Reaches(string target, string? name, string localType)
    {
        var m = System.Text.RegularExpressions.Regex.Match(target, @"^(?:[A-Za-z]+:)?([A-Z]\w*)?(?:#(\w+))?");
        var type = m.Groups[1].Success ? m.Groups[1].Value : null;
        var id = m.Groups[2].Success ? m.Groups[2].Value : null;
        if (type is null && id is null) return false;
        return (type is null || type == localType) && (id is null || id == name);
    }

    private static List<XElement> OwnSetters(XElement theme) =>
        theme.Descendants().Where(e => e.Name.LocalName == "Setter" &&
            !e.Ancestors().TakeWhile(a => a != theme).Any(a => a.Name.LocalName is "Style" && ((string?)a.Attribute("Selector"))?.Contains("/template/") == true
                || a.Name.LocalName is "ControlTemplate")).ToList();

    private static bool Sets(IEnumerable<XElement> setters, string property) =>
        setters.Any(s => (string?)s.Attribute("Property") == property && !IsZero((string?)s.Attribute("Value")));

    // "{DynamicResource Key}" or "{StaticResource Key}": the key.
    private static string? ResourceKey(string? value) =>
        value is not null && (value.StartsWith("{DynamicResource ", StringComparison.Ordinal) || value.StartsWith("{StaticResource ", StringComparison.Ordinal))
            ? value[(value.IndexOf(' ') + 1)..^1].Trim()
            : null;

    private static bool DrawsAsBorder(Type? type) => typeof(Border).IsAssignableFrom(type) || typeof(ContentPresenter).IsAssignableFrom(type);

    /// <summary>
    /// A XAML type name: Metered's (Metered.Controls, Metered.Themes) by its prefix's namespace, otherwise Avalonia's
    /// (Avalonia.Controls, Avalonia.Base). Unknown: an error, or for an element of a template, nothing (an element that is
    /// none of these draws no border).
    /// </summary>
    internal static Type? Resolve(XElement at, string? typeName, bool strict = true)
    {
        if (string.IsNullOrEmpty(typeName)) return null;
        typeName = typeName.Trim();
        if (typeName.StartsWith("{x:Type ", StringComparison.Ordinal)) typeName = typeName[8..^1].Trim();
        var colon = typeName.IndexOf(':');
        var (prefix, local) = colon < 0 ? ("", typeName) : (typeName[..colon], typeName[(colon + 1)..]);
        var ns = prefix.Length == 0 ? at.GetDefaultNamespace() : at.GetNamespaceOfPrefix(prefix);
        System.Reflection.Assembly[] assemblies = ns?.NamespaceName == "https://github.com/wdcossey/Metered"
            ? [typeof(OutlinedBox).Assembly, typeof(Metered.Themes.BaseTheme).Assembly]
            : [typeof(Border).Assembly, typeof(Avalonia.AvaloniaObject).Assembly];
        var type = assemblies.SelectMany(a => a.GetExportedTypes()).FirstOrDefault(t => t.Name == local);
        if (type is null && strict) throw new InvalidOperationException($"{typeName}: no such type in {string.Join(" or ", assemblies.Select(a => a.GetName().Name))}");
        return type;
    }

    // "0", "0,0,0,0", "0 0": zero. Anything else, a resource or a binding among them, may not be.
    private static bool IsZero(string? value) =>
        value is not null && value.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } parts &&
        parts.All(p => double.TryParse(p, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) && d == 0);
}
