namespace Metered.Controls;

/// <summary>
/// Base Web's tag <c>KIND</c>, its supported kinds (<c>tag/constants.js</c>'s <c>SUPPORTED_KIND</c>): a colour by name, or
/// <see cref="Custom"/>, the tag's own <see cref="Tag.Color"/>. The deprecated kinds (<c>neutral</c>, <c>primary</c>,
/// <c>accent</c>, <c>positive</c>, <c>warning</c>, <c>negative</c>, <c>black</c>, <c>brown</c>) aren't built: Base Web's docs
/// page maps them to these.
/// </summary>
public enum TagKind
{
    /// <summary>Base Web's default.</summary>
    Gray,
    Custom,
    Red,
    Orange,
    Yellow,
    Green,
    Blue,
    Purple,
    Magenta,
    Teal,
    Lime,
}

/// <summary>Base Web's tag <c>HIERARCHY</c>: a light fill (secondary, the default) or a strong one (primary).</summary>
public enum TagHierarchy
{
    /// <summary>Base Web's default.</summary>
    Secondary,
    Primary,
}

/// <summary>Base Web's tag <c>SIZE</c>: 20, 24, 32 and 40 high.</summary>
public enum TagSize
{
    XSmall,

    /// <summary>Base Web's default.</summary>
    Small,
    Medium,
    Large,
}
