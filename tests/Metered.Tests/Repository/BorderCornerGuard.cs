using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Metered.Controls;

namespace Metered.Tests.Repository;

/// <summary>
/// No part with a border and a radius is drawn as an Avalonia <see cref="Border"/> draws one (#234). A Border, and a
/// content presenter, which draws its own the same way, strokes its border along the middle of its width round its radius,
/// so both its curves are half the border's width rounder than CSS's; <see cref="RadioMark"/> draws CSS's. So no control
/// theme in <c>src/Metered.Themes/Controls/</c> whose target is a Border or a content presenter (or derives from one) sets
/// a border width and a radius that aren't zero, in any state; no style for such an element of a theme's template
/// (<c>/template/ Border#X</c>) sets both; and no such element in a template has both, by its own attributes and its
/// <c>Theme</c>'s setters together. A resource or a binding counts as not zero. The exceptions are named here with their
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

        // What each theme sets on its own target, in any state (not in its /template/ styles, which set another element).
        var themes = docs.SelectMany(d => d.Doc.Descendants().Where(e => e.Name.LocalName == "ControlTheme"))
            .Where(t => t.Attribute(X + "Key") is not null)
            .GroupBy(t => (string)t.Attribute(X + "Key")!)
            .ToDictionary(g => g.Key, g => g.Last());

        foreach (var (path, doc) in docs)
        {
            foreach (var theme in doc.Descendants().Where(e => e.Name.LocalName == "ControlTheme"))
            {
                var key = (string?)theme.Attribute(X + "Key") ?? (string?)theme.Attribute("TargetType") ?? "?";
                if (!Allowed.ContainsKey(key) && DrawsAsBorder(theme, (string?)theme.Attribute("TargetType")) &&
                    Sets(OwnSetters(theme), "BorderThickness") && Sets(OwnSetters(theme), "CornerRadius"))
                    failures.Add($"{path}: {key} draws a border and a radius as an Avalonia Border does: make the part a RadioMark (#234)");

                // A style for an element of its template: by that element's type.
                foreach (var style in theme.Descendants().Where(e => e.Name.LocalName == "Style" && ((string?)e.Attribute("Selector"))?.Contains("/template/") == true))
                {
                    var selector = (string)style.Attribute("Selector")!;
                    var target = selector[(selector.LastIndexOf("/template/", StringComparison.Ordinal) + "/template/".Length)..].Trim();
                    // Its type: a name with or without its prefix, before any name, class or pseudoclass ("b:RadioMark#Root:focus").
                    var typeName = System.Text.RegularExpressions.Regex.Match(target, @"^([A-Za-z]+:)?[A-Z]\w*").Value;
                    var setters = style.Elements().Where(e => e.Name.LocalName == "Setter").ToList();
                    if (typeName.Length > 0 && DrawsAsBorder(style, typeName) && Sets(setters, "BorderThickness") && Sets(setters, "CornerRadius"))
                        failures.Add($"{path}: {key}'s style {selector} draws a border and a radius as an Avalonia Border does: make the part a RadioMark (#234)");
                }
            }

            // An element of a template: its own attributes and its theme's setters together.
            foreach (var element in doc.Descendants())
            {
                if (element.Attribute("BorderThickness") is null && element.Attribute("CornerRadius") is null) continue;
                var themeKey = ResourceKey((string?)element.Attribute("Theme"));
                var theme = themeKey is not null && themes.TryGetValue(themeKey, out var t) ? t : null;
                if (themeKey is not null && Allowed.ContainsKey(themeKey)) continue;
                var name = element.GetPrefixOfNamespace(element.Name.Namespace) is { Length: > 0 } prefix
                    ? prefix + ":" + element.Name.LocalName
                    : element.Name.LocalName;
                bool Has(string property) =>
                    element.Attribute(property) is { } attribute ? !IsZero(attribute.Value) : theme is not null && Sets(OwnSetters(theme), property);
                if (DrawsAsBorder(element, name) && Has("BorderThickness") && Has("CornerRadius"))
                    failures.Add($"{path}: a {name} in a template draws a border and a radius as an Avalonia Border does: make it a RadioMark (#234)");
            }
        }

        return failures;
    }

    private static List<XElement> OwnSetters(XElement theme) =>
        theme.Descendants().Where(e => e.Name.LocalName == "Setter" &&
            !e.Ancestors().TakeWhile(a => a != theme).Any(a => a.Name.LocalName == "Style" && ((string?)a.Attribute("Selector"))?.Contains("/template/") == true)).ToList();

    private static bool Sets(IEnumerable<XElement> setters, string property) =>
        setters.Any(s => (string?)s.Attribute("Property") == property && !IsZero((string?)s.Attribute("Value")));

    // "{DynamicResource Key}" or "{StaticResource Key}": the key.
    private static string? ResourceKey(string? value) =>
        value is not null && (value.StartsWith("{DynamicResource ", StringComparison.Ordinal) || value.StartsWith("{StaticResource ", StringComparison.Ordinal))
            ? value[(value.IndexOf(' ') + 1)..^1].Trim()
            : null;

    private static bool DrawsAsBorder(XElement at, string? typeName)
    {
        var type = Resolve(at, typeName);
        return typeof(Border).IsAssignableFrom(type) || typeof(ContentPresenter).IsAssignableFrom(type);
    }

    /// <summary>A XAML type name: Metered's by its prefix's namespace, otherwise Avalonia's controls'.</summary>
    internal static Type? Resolve(XElement at, string? typeName)
    {
        if (string.IsNullOrEmpty(typeName)) return null;
        typeName = typeName.Trim();
        if (typeName.StartsWith("{x:Type ", StringComparison.Ordinal)) typeName = typeName[8..^1].Trim();
        var colon = typeName.IndexOf(':');
        var (prefix, local) = colon < 0 ? ("", typeName) : (typeName[..colon], typeName[(colon + 1)..]);
        var ns = prefix.Length == 0 ? at.GetDefaultNamespace() : at.GetNamespaceOfPrefix(prefix);
        var assembly = ns?.NamespaceName == "https://github.com/wdcossey/Metered" ? typeof(RadioMark).Assembly : typeof(Border).Assembly;
        return assembly.GetExportedTypes().FirstOrDefault(t => t.Name == local)
            ?? throw new InvalidOperationException($"{typeName}: no such type in {assembly.GetName().Name}");
    }

    // "0", "0,0,0,0", "0 0": zero. Anything else, a resource or a binding among them, may not be.
    private static bool IsZero(string? value) =>
        value is not null && value.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } parts &&
        parts.All(p => double.TryParse(p, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) && d == 0);
}
