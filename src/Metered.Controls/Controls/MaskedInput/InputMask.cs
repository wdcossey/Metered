using System.Text;
using System.Text.RegularExpressions;

namespace Metered.Controls;

// Ported from react-input-mask 2.0.4 (https://github.com/sanniassin/react-input-mask, lib/react-input-mask.development.js:
// its utils, parseMask and processChange), the version baseui 18.2.0 installs, under its MIT licence:
//
//   Copyright (c) 2016 Nikita Lobachev
//
//   Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated
//   documentation files (the "Software"), to deal in the Software without restriction, including without limitation the
//   rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit
//   persons to whom the Software is furnished to do so, subject to the following conditions:
//
//   The above copyright notice and this permission notice shall be included in all copies or substantial portions of the
//   Software.
//
//   THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
//   WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
//   COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR
//   OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

/// <summary>
/// A parsed mask: react-input-mask's <c>maskOptions</c> (<c>parseMask</c>). <see cref="Mask"/> is null when there is no
/// mask; it is the mask with its escapes (<c>\</c>) taken out.
/// </summary>
internal sealed class MaskOptions
{
    public required string? MaskChar { get; init; }
    public required IReadOnlyDictionary<char, string> FormatChars { get; init; }
    public required string? Mask { get; init; }
    public required string Prefix { get; init; }
    public required int? LastEditablePosition { get; init; }
    public required int[] Permanents { get; init; }

    /// <summary>JavaScript's truth of <c>maskChar</c>: neither null nor empty.</summary>
    public bool HasMaskChar => !string.IsNullOrEmpty(MaskChar);
}

/// <summary>react-input-mask 2.0.4's masking rules (its utils), ported function by function, in its names.</summary>
internal static class InputMask
{
    /// <summary>react-input-mask's <c>defaultFormatChars</c>.</summary>
    public static readonly IReadOnlyDictionary<char, string> DefaultFormatChars = new System.Collections.ObjectModel.ReadOnlyDictionary<char, string>(
        new Dictionary<char, string>
        {
            ['9'] = "[0-9]",
            ['a'] = "[A-Za-z]",
            ['*'] = "[A-Za-z0-9]",
        });

    private static readonly Dictionary<string, Regex?> Rules = new(StringComparer.Ordinal);

    public static MaskOptions ParseMask(string? mask, string? maskChar, IReadOnlyDictionary<char, string>? formatChars)
    {
        formatChars ??= DefaultFormatChars;
        if (string.IsNullOrEmpty(mask))
        {
            return new MaskOptions
            {
                MaskChar = maskChar, FormatChars = formatChars, Mask = null, Prefix = "", LastEditablePosition = null,
                Permanents = [],
            };
        }

        var parsed = new StringBuilder();
        var prefix = new StringBuilder();
        int? lastEditablePosition = null;
        var permanents = new List<int>();
        var isPermanent = false;
        foreach (var character in mask)
        {
            if (!isPermanent && character == '\\')
            {
                isPermanent = true;
                continue;
            }

            if (isPermanent || !(formatChars.TryGetValue(character, out var rule) && !string.IsNullOrEmpty(rule)))
            {
                permanents.Add(parsed.Length);
                if (parsed.Length == permanents.Count - 1) prefix.Append(character);
            }
            else
            {
                lastEditablePosition = parsed.Length + 1;
            }

            parsed.Append(character);
            isPermanent = false;
        }

        return new MaskOptions
        {
            MaskChar = maskChar, FormatChars = formatChars, Prefix = prefix.ToString(), Mask = parsed.ToString(),
            LastEditablePosition = lastEditablePosition, Permanents = [.. permanents],
        };
    }

    public static bool IsPermanentCharacter(MaskOptions o, int pos) => Array.IndexOf(o.Permanents, pos) != -1;

    /// <summary>The character at an index, or null past either end (JavaScript's <c>undefined</c>).</summary>
    private static char? At(string s, int i) => i >= 0 && i < s.Length ? s[i] : null;

    public static bool IsAllowedCharacter(MaskOptions o, int pos, char? character)
    {
        var mask = o.Mask!;
        if (character is not { } c) return false;
        if (IsPermanentCharacter(o, pos)) return At(mask, pos) == c;
        // new RegExp(undefined) matches anything: a position past the mask, or a rule missing.
        if (At(mask, pos) is not { } ruleChar || !o.FormatChars.TryGetValue(ruleChar, out var rule)) return true;
        return Rule(rule)?.IsMatch(c.ToString()) ?? false;
    }

    private static Regex? Rule(string rule)
    {
        lock (Rules)
        {
            if (!Rules.TryGetValue(rule, out var regex))
            {
                // JavaScript's RegExp: ECMAScript's character classes (\d is ASCII's digits). A pattern that won't compile
                // matches nothing, rather than throw from a key or a paste.
                try
                {
                    regex = new Regex(rule, RegexOptions.ECMAScript);
                }
                catch (ArgumentException)
                {
                    regex = null;
                }

                Rules[rule] = regex;
            }

            return regex;
        }
    }

    public static bool IsEmpty(MaskOptions o, string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (!(IsPermanentCharacter(o, i) || !IsAllowedCharacter(o, i, value[i]))) return false;
        }

        return true;
    }

    public static int GetFilledLength(MaskOptions o, string value)
    {
        var prefix = o.Prefix;
        if (!o.HasMaskChar)
        {
            while (value.Length > prefix.Length && IsPermanentCharacter(o, value.Length - 1)) value = value[..^1];
            return value.Length;
        }

        var filledLength = prefix.Length;
        for (var i = value.Length; i >= prefix.Length; i--)
        {
            var isEnteredCharacter = !IsPermanentCharacter(o, i) && IsAllowedCharacter(o, i, At(value, i));
            if (isEnteredCharacter)
            {
                filledLength = i + 1;
                break;
            }
        }

        return filledLength;
    }

    public static bool IsFilled(MaskOptions o, string value) => GetFilledLength(o, value) == o.Mask!.Length;

    public static string FormatValue(MaskOptions o, string value)
    {
        var mask = o.Mask!;
        var prefix = o.Prefix;
        if (!o.HasMaskChar)
        {
            value = InsertString(o, "", value, 0);
            if (value.Length < prefix.Length) value = prefix;
            while (value.Length < mask.Length && IsPermanentCharacter(o, value.Length)) value += mask[value.Length];
            return value;
        }

        if (value.Length > 0)
        {
            var emptyValue = FormatValue(o, "");
            return InsertString(o, emptyValue, value, 0);
        }

        var built = new StringBuilder();
        for (var i = 0; i < mask.Length; i++)
        {
            if (IsPermanentCharacter(o, i)) built.Append(mask[i]);
            else built.Append(o.MaskChar);
        }

        return built.ToString();
    }

    public static string ClearRange(MaskOptions o, string value, int start, int len)
    {
        var end = start + len;
        var mask = o.Mask!;
        if (!o.HasMaskChar)
        {
            // Remove any permanent characters after the cleared range: formatValue adds them back.
            var arrayValue = value.Select(c => c.ToString()).ToList();
            for (var i = end; i < arrayValue.Count; i++)
            {
                if (IsPermanentCharacter(o, i)) arrayValue[i] = "";
            }

            start = Math.Max(o.Prefix.Length, start);
            // Array.prototype.splice(start, end - start): nothing past the end, nothing for a negative count.
            if (start < arrayValue.Count)
            {
                var count = Math.Min(Math.Max(0, end - start), arrayValue.Count - start);
                arrayValue.RemoveRange(start, count);
            }

            return FormatValue(o, string.Concat(arrayValue));
        }

        var cleared = new StringBuilder();
        for (var i = 0; i < value.Length; i++)
        {
            if (i < start || i >= end) cleared.Append(value[i]);
            else if (IsPermanentCharacter(o, i)) cleared.Append(mask[i]);
            else cleared.Append(o.MaskChar);
        }

        return cleared.ToString();
    }

    public static string InsertString(MaskOptions o, string value, string insertStr, int insertPosition)
    {
        var mask = o.Mask!;
        var maskChar = o.MaskChar;
        var hasMaskChar = o.HasMaskChar;
        var prefix = o.Prefix;
        var isInputFilled = IsFilled(o, value);

        bool IsUsablePosition(int pos, char character) => !IsPermanentCharacter(o, pos) || At(mask, pos) == character;
        bool IsUsableCharacter(char character, int pos) => !hasMaskChar || !IsPermanentCharacter(o, pos) || character.ToString() != maskChar;

        // JavaScript's slice, clamped to the mask.
        if (!hasMaskChar && insertPosition > value.Length) value += Slice(mask, value.Length, insertPosition);

        foreach (var insertCharacter in insertStr)
        {
            var skip = false;
            while (!IsUsablePosition(insertPosition, insertCharacter))
            {
                if (insertPosition >= value.Length) value += mask[insertPosition];
                if (!IsUsableCharacter(insertCharacter, insertPosition))
                {
                    skip = true;
                    break;
                }

                insertPosition++;
                // Stop if the maximum length is reached.
                if (insertPosition >= mask.Length) return value;
            }

            if (skip) continue;
            var isAllowed = IsAllowedCharacter(o, insertPosition, insertCharacter) || insertCharacter.ToString() == maskChar;
            if (!isAllowed) continue;
            if (insertPosition < value.Length)
            {
                if (hasMaskChar || isInputFilled || insertPosition < prefix.Length)
                {
                    value = value[..insertPosition] + insertCharacter + value[(insertPosition + 1)..];
                }
                else
                {
                    value = value[..insertPosition] + insertCharacter + value[insertPosition..];
                    value = FormatValue(o, value);
                }
            }
            else if (!hasMaskChar)
            {
                value += insertCharacter;
            }

            insertPosition++;
            if (insertPosition >= mask.Length) break;
        }

        return value;
    }

    public static int GetInsertStringLength(MaskOptions o, string value, string insertStr, int insertPosition)
    {
        _ = value;
        var mask = o.Mask!;
        var initialInsertPosition = insertPosition;

        bool IsUsablePosition(int pos, char character) => !IsPermanentCharacter(o, pos) || At(mask, pos) == character;

        foreach (var insertCharacter in insertStr)
        {
            var stop = false;
            while (!IsUsablePosition(insertPosition, insertCharacter))
            {
                insertPosition++;
                if (insertPosition >= mask.Length)
                {
                    stop = true;
                    break;
                }
            }

            if (stop) break;
            var isAllowed = IsAllowedCharacter(o, insertPosition, insertCharacter) || insertCharacter.ToString() == o.MaskChar;
            if (isAllowed) insertPosition++;
            if (insertPosition >= mask.Length) break;
        }

        return insertPosition - initialInsertPosition;
    }

    public static int? GetLeftEditablePosition(MaskOptions o, int pos)
    {
        for (var i = pos; i >= 0; --i)
        {
            if (!IsPermanentCharacter(o, i)) return i;
        }

        return null;
    }

    public static int? GetRightEditablePosition(MaskOptions o, int pos)
    {
        for (var i = pos; i < o.Mask!.Length; ++i)
        {
            if (!IsPermanentCharacter(o, i)) return i;
        }

        return null;
    }

    /// <summary>
    /// react-input-mask's <c>processChange</c>: what a change the browser made (<paramref name="value"/> and
    /// <paramref name="selection"/>) becomes, from the value and selection before it. The entered string is null when
    /// nothing was entered.
    /// </summary>
    public static (string Value, string? EnteredString, int Cursor) ProcessChange(MaskOptions o, string value,
        MaskedInputSelection selection, string previousValue, MaskedInputSelection previousSelection)
    {
        var mask = o.Mask!;
        var prefix = o.Prefix;
        var newValue = value;
        var enteredString = "";
        var formattedEnteredStringLength = 0;
        var removedLength = 0;
        // JavaScript's null where an editable position is missing, which its arithmetic reads as 0.
        var cursorPosition = Math.Min(previousSelection.Start, selection.Start);
        // previousSelection.length: Math.abs(end - start), as setSelection saves it.
        var previousLength = Math.Abs(previousSelection.End - previousSelection.Start);
        if (selection.End > previousSelection.Start)
        {
            enteredString = Slice(newValue, previousSelection.Start, selection.End);
            formattedEnteredStringLength = GetInsertStringLength(o, previousValue, enteredString, cursorPosition);
            removedLength = formattedEnteredStringLength == 0 ? 0 : previousLength;
        }
        else if (newValue.Length < previousValue.Length)
        {
            removedLength = previousValue.Length - newValue.Length;
        }

        newValue = previousValue;
        if (removedLength != 0)
        {
            if (removedLength == 1 && previousLength == 0)
            {
                var deleteFromRight = previousSelection.Start == selection.Start;
                cursorPosition = (deleteFromRight
                    ? GetRightEditablePosition(o, selection.Start)
                    : GetLeftEditablePosition(o, selection.Start)) ?? 0;
            }

            newValue = ClearRange(o, newValue, cursorPosition, removedLength);
        }

        newValue = InsertString(o, newValue, enteredString, cursorPosition);
        cursorPosition += formattedEnteredStringLength;
        if (cursorPosition >= mask.Length)
        {
            cursorPosition = mask.Length;
        }
        else if (cursorPosition < prefix.Length && formattedEnteredStringLength == 0)
        {
            cursorPosition = prefix.Length;
        }
        else if (cursorPosition >= prefix.Length && o.LastEditablePosition is { } last && cursorPosition < last
            && formattedEnteredStringLength != 0)
        {
            cursorPosition = GetRightEditablePosition(o, cursorPosition) ?? 0;
        }

        newValue = FormatValue(o, newValue);
        return (newValue, enteredString.Length == 0 ? null : enteredString, cursorPosition);
    }

    /// <summary>JavaScript's <c>String.prototype.slice</c> for indices that are never negative.</summary>
    private static string Slice(string s, int start, int end)
    {
        start = Math.Min(start, s.Length);
        end = Math.Min(end, s.Length);
        return end > start ? s[start..end] : "";
    }
}
