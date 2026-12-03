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
/// a border width and a radius that aren't zero, in any state, and no such element in a template has both; a resource or a
/// binding counts as not zero. The exceptions are named here with their reason.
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
        foreach (var (path, open) in files)
        {
            if (!path.StartsWith(Folder, StringComparison.Ordinal) || !path.EndsWith(".axaml", StringComparison.Ordinal)) continue;
            XDocument doc;
            using (var stream = open()) doc = XDocument.Load(stream);

            foreach (var theme in doc.Descendants().Where(e => e.Name.LocalName == "ControlTheme"))
            {
                var key = (string?)theme.Attribute(X + "Key") ?? (string?)theme.Attribute("TargetType") ?? "?";
                if (Allowed.ContainsKey(key) || !DrawsAsBorder(theme, (string?)theme.Attribute("TargetType"))) continue;
                var setters = theme.Descendants().Where(e => e.Name.LocalName == "Setter").ToList();
                bool Sets(string property) => setters.Any(s => (string?)s.Attribute("Property") == property && !IsZero((string?)s.Attribute("Value")));
                if (Sets("BorderThickness") && Sets("CornerRadius"))
                    failures.Add($"{path}: {key} draws a border and a radius as an Avalonia Border does: make the part a RadioMark (#234)");
            }

            foreach (var element in doc.Descendants())
            {
                if (element.Attribute("BorderThickness") is not { } thickness || element.Attribute("CornerRadius") is not { } radius) continue;
                var name = element.GetPrefixOfNamespace(element.Name.Namespace) is { Length: > 0 } prefix
                    ? prefix + ":" + element.Name.LocalName
                    : element.Name.LocalName;
                if (DrawsAsBorder(element, name) && !IsZero(thickness.Value) && !IsZero(radius.Value))
                    failures.Add($"{path}: a {name} in a template draws a border and a radius as an Avalonia Border does: make it a RadioMark (#234)");
            }
        }

        return failures;
    }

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
