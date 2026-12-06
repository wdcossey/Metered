using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.LogicalTree;

namespace Metered.Controls;

/// <summary>What a presenter's <see cref="CentredLineText.KindProperty"/> makes of its text content.</summary>
internal enum CentredLineTextKind
{
    /// <summary>Avalonia's own text block, as a presenter makes it.</summary>
    None,

    /// <summary>A <see cref="CentredLineTextBlock"/>.</summary>
    Text,

    /// <summary>A <see cref="CentredLineAccessText"/>, for a presenter that recognises access keys.</summary>
    AccessText,
}

/// <summary>
/// The attached <c>Kind</c>: a presenter's own content, where it is text, drawn on its line where a browser puts it
/// (<see cref="CentredLineTextBlock"/>, #259), in place of the text block Avalonia makes for it. It stands in for Avalonia's
/// default template alone: the presenter's own content only, not a presenter's inside it; not a control, which is laid out
/// as itself; and not content an app's data template matches (its <c>ContentTemplate</c>, or a <c>DataTemplates</c> entry of
/// any element above it or of the application), which is the app's, as it would be with Avalonia's text block.
/// </summary>
internal static class CentredLineText
{
    public static readonly AttachedProperty<CentredLineTextKind> KindProperty =
        AvaloniaProperty.RegisterAttached<ContentPresenter, CentredLineTextKind>("Kind", typeof(CentredLineText));

    static CentredLineText()
    {
        KindProperty.Changed.AddClassHandler<ContentPresenter>((presenter, e) =>
        {
            foreach (var old in presenter.DataTemplates.OfType<Fallback>().ToList()) presenter.DataTemplates.Remove(old);
            if (e.NewValue is CentredLineTextKind kind and not CentredLineTextKind.None) presenter.DataTemplates.Add(new Fallback(presenter, kind));
        });
    }

    public static CentredLineTextKind GetKind(ContentPresenter presenter) => presenter.GetValue(KindProperty);

    public static void SetKind(ContentPresenter presenter, CentredLineTextKind value) => presenter.SetValue(KindProperty, value);

    /// <summary>The presenter's template for its own text content, matched where Avalonia's default template would be.</summary>
    private sealed class Fallback(ContentPresenter presenter, CentredLineTextKind kind) : IDataTemplate
    {
        public bool Match(object? data) =>
            data is not null and not Control && ReferenceEquals(data, presenter.Content) && !AppMatches(data);

        // As Avalonia's FuncDataTemplate.Default and .Access: the content's ToString.
        public Control? Build(object? param) => kind == CentredLineTextKind.AccessText
            ? new CentredLineAccessText { Text = param?.ToString() }
            : new CentredLineTextBlock { Text = param?.ToString() };

        /// <summary>Whether an app's template would take the content: FindDataTemplate's search past the presenter's own.</summary>
        private bool AppMatches(object data)
        {
            for (var logical = ((ILogical)presenter).LogicalParent; logical is not null; logical = logical.LogicalParent)
            {
                if (logical is IDataTemplateHost { IsDataTemplatesInitialized: true } host && host.DataTemplates.Any(t => t.Match(data))) return true;
            }

            return Application.Current is IGlobalDataTemplates { IsDataTemplatesInitialized: true } global && global.DataTemplates.Any(t => t.Match(data));
        }
    }
}
