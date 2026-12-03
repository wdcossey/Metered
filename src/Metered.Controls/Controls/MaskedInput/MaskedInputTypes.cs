namespace Metered.Controls;

/// <summary>A selection in the masked input's text: react-input-mask's <c>{ start, end }</c>, start never past end.</summary>
public readonly record struct MaskedInputSelection(int Start, int End);

/// <summary>
/// A state react-input-mask gives <c>beforeMaskedValueChange</c> and takes back from it: the value, and the selection
/// (null where react-input-mask's is null or has no start: before the input has focus, after it has lost it).
/// </summary>
public readonly record struct MaskedInputState(string Value, MaskedInputSelection? Selection);

/// <summary>react-input-mask's <c>beforeMaskedValueChange</c>'s fourth argument: the mask it masks with.</summary>
/// <param name="Mask">The mask with its escapes taken out, or null for none.</param>
/// <param name="MaskChar">The character an unfilled position shows, or null (or empty) for none.</param>
/// <param name="Permanents">The positions of the mask's literals.</param>
/// <param name="AlwaysShowMask">Whether the mask shows while the input is empty and unfocused.</param>
/// <param name="FormatChars">The rules: a mask character and the regular expression it accepts.</param>
public sealed record MaskedInputConfig(
    string? Mask, string? MaskChar, IReadOnlyList<int> Permanents, bool AlwaysShowMask, IReadOnlyDictionary<char, string> FormatChars);

/// <summary>
/// react-input-mask's <c>beforeMaskedValueChange</c>: called with the state the mask has made of a change, the state before
/// it, what the user entered (null if nothing) and the mask; what it returns is what the input shows.
/// </summary>
public delegate MaskedInputState MaskedInputBeforeChange(
    MaskedInputState newState, MaskedInputState oldState, string? userInput, MaskedInputConfig config);
