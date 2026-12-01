using System.Globalization;
using Avalonia.Data.Converters;

namespace Metered.Controls;

/// <summary>
/// The height of the corner a textarea's text scroller keeps for the resize grip (<c>PART_ResizerCorner</c> in
/// Textarea.axaml): the grip's 16 while the textarea resizes, so the vertical scroll bar ends above it; 0 otherwise.
/// </summary>
public static class TextareaResizerCorner
{
    /// <summary>The grip's size (Textarea.Resizer's Width and Height).</summary>
    internal const double Size = 16;

    /// <summary>A <see cref="TextareaResize"/> to the corner's height.</summary>
    public static readonly IValueConverter Height = new FuncValueConverter<TextareaResize, double>(r => r == TextareaResize.None ? 0 : Size);
}
