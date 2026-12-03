using Avalonia.Interactivity;

namespace Metered.Controls;

/// <summary>Base Web's StatefulPhoneInput's state (<c>types.d.ts</c>'s <c>State</c>): the country chosen and the text typed.</summary>
public sealed record PhoneInputState(PhoneInputCountry Country, string Text);

/// <summary>Base Web's <c>STATE_CHANGE_TYPE</c> (<c>phone-input/constants.js</c>): what changed the state.</summary>
public enum PhoneInputStateChangeType
{
    /// <summary><c>textChange</c>: text typed in the input.</summary>
    TextChange,

    /// <summary><c>countryChange</c>: a country chosen.</summary>
    CountryChange,
}

/// <summary>Base Web's <c>onTextChange</c>: the input's text changed; <see cref="Text"/> is its value.</summary>
public class PhoneInputTextChangeEventArgs(RoutedEvent routedEvent, object source, string text) : RoutedEventArgs(routedEvent, source)
{
    /// <summary>The input's new value, Base Web's <c>event.target.value</c>.</summary>
    public string Text { get; } = text;
}
