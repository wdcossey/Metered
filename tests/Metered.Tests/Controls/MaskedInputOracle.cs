using System.Text.Json;

namespace Metered.Tests;

/// <summary>
/// What Base Web's own masked input does (tools/reference/masked-input.js, written by tools/reference/cases.js): the props
/// its MaskedInput gives react-input-mask 2.0.4, and react-input-mask's own InputElement driven through each case's steps,
/// the value and selection after each.
/// </summary>
internal static class MaskedInputOracle
{
    public static MaskedInputOracleFile Value { get; } = Load();

    private static MaskedInputOracleFile Load()
    {
        using var stream = typeof(MaskedInputOracle).Assembly.GetManifestResourceStream("Metered.Tests.Reference.masked-input.oracle.json")
            ?? throw new InvalidOperationException("masked-input.oracle.json isn't embedded: run node tools/reference/cases.js");
        return JsonSerializer.Deserialize<MaskedInputOracleFile>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    public static MaskedInputCase Case(string name) => Value.Cases.Single(c => c.Name == name);
}

internal sealed record MaskedInputOracleFile(string Baseui, string ReactInputMask, MaskedInputGiven Defaults, MaskedInputCase[] Cases);

/// <summary>
/// The props of react-input-mask's own that Base Web's MaskedInput gave it: <c>maskChar</c> as given (null for none),
/// <c>beforeMaskedValueChange</c> by the case's name for it.
/// </summary>
internal sealed record MaskedInputGiven(
    string? Mask, string? MaskChar, Dictionary<string, string>? FormatChars, bool? AlwaysShowMask, string? BeforeMaskedValueChange,
    string? Value, bool Disabled, bool ReadOnly, int? MaxLength);

/// <summary>
/// A case: its mask and props, its parent (null keeps the value it is given, <c>digits</c> only its digits), its steps, and
/// what the input showed after mounting and after each step.
/// </summary>
internal sealed record MaskedInputCase(
    string Name, string Mask, string Value, Dictionary<string, string>? FormatChars, bool AlwaysShowMask, string? Before,
    bool ReadOnly, string? Parent, MaskedInputStep[] Steps, MaskedInputGiven Given, MaskedInputResult Initial, MaskedInputResult[] Results,
    MaskedInputCall[] Calls)
{
    public override string ToString() => Name;
}

/// <summary>
/// A step: <c>focus</c> (<c>how</c>: tab or script), <c>click</c> (a press at a caret position, held <c>hold</c> ms),
/// <c>blur</c>, <c>select</c>, <c>type</c>, <c>backspace</c>, <c>delete</c>, <c>cut</c>, <c>paste</c>, <c>clear</c>
/// (<c>how</c>: escape or icon), <c>value</c> (the app's), <c>mask</c> (a new mask).
/// </summary>
internal sealed record MaskedInputStep(string Op, string? How, string? Text, int Start, int End, int At, int Hold, string? Value, string? Mask)
{
    public override string ToString() => Op + (How is null ? "" : " " + How) + (Text is null ? "" : $" \"{Text}\"")
        + (Op == "select" ? $" {Start}-{End}" : "") + (Value is null ? "" : $" \"{Value}\"") + (Mask is null ? "" : $" \"{Mask}\"");
}

internal sealed record MaskedInputResult(string Value, int[] Selection, bool Focused);

/// <summary>A call of beforeMaskedValueChange: the new state, the old, what was entered, the mask's config.</summary>
internal sealed record MaskedInputCall(
    string NewValue, int[]? NewSelection, string? OldValue, int[]? OldSelection, string? UserInput, MaskedInputCallConfig Config);

internal sealed record MaskedInputCallConfig(string? Mask, string? MaskChar, int[] Permanents, bool AlwaysShowMask);
