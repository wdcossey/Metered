namespace Metered.Controls;

/// <summary>
/// The element of a multi select's <c>Tag</c> part (Base Web's <c>MultiValue</c> too): one value, Base Web's Tag as
/// <c>multi-value.js</c> renders it for the value: a <see cref="Tag"/>, gray, primary, small and closeable, its Root's
/// margins multi-value.js's.
/// </summary>
/// <remarks>
/// <para>Its parts are the Tag's but the start enhancer's (multi-value.js gives it none): <c>Root</c> (a
/// <see cref="TagRoot"/>), <c>Text</c>, <c>Action</c> and <c>ActionIcon</c>; their themes are its own,
/// <c>SelectTag.Styled{Part}</c>, the tag at multi-value.js's props, the tag's own Overrides merged over.</para>
/// <para>As the Tag: while it isn't disabled it is a focusable button, <c>Remove …</c> to UI Automation; a click or a tap on
/// its action removes it (multi-value.js's onActionClick, the select's removeValue), and Backspace or Delete while it is
/// focused.</para>
/// </remarks>
public class SelectTag : Tag
{
    public SelectTag() : base("SelectTag")
    {
        Hierarchy = TagHierarchy.Primary;
    }

    /// <summary>The option the tag shows.</summary>
    internal object? Value { get; set; }

    /// <summary>Base Web's <c>onActionClick</c>: the select's removeValue.</summary>
    internal Action? Remove { get; set; }

    /// <summary>Whether its action was just clicked: the select's control takes no click from it (stopPropagation).</summary>
    internal bool Clicked { get; set; }

    protected override Type StyleKeyOverride => typeof(SelectTag);

    /// <summary>onActionClick: the tag's ActionClick first, while it is in the tree to bubble, then the select's removeValue.</summary>
    private protected override void OnActionClick(bool pointer)
    {
        base.OnActionClick(pointer);
        if (pointer) Clicked = true;
        Remove?.Invoke();
    }
}
