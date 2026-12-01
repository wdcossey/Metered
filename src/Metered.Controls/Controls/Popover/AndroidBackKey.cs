using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Metered.Controls;

/// <summary>
/// Android's back key, which Avalonia's Android backend sends as an Escape key before its back request (#191). Every
/// key handler in Metered that an Escape reaches leaves it alone (the Escape handlers, and the slider's, which ends a keyed
/// change on any key), so one Back is the back request alone, which <see cref="Layers"/> gives to
/// the top layer (#123, #131), as a phone's browser sends Base Web no Escape for Back.
/// </summary>
/// <remarks>
/// Read in Avalonia 12.1.4's source: <c>src/Android/Avalonia.Android/Platform/Input/AndroidKeyboardDevice.cs</c> maps
/// <c>Keycode.Back</c> to <see cref="Key.Escape"/>, and
/// <c>src/Android/Avalonia.Android/Platform/Specific/Helpers/AndroidKeyboardEventsHelper.cs</c> raises it as a key down
/// and up, and passes the key up on to Android whatever its handling, so Android's own back handling
/// (<c>OnBackPressedDispatcher</c>) runs after it and Avalonia raises <see cref="TopLevel.BackRequestedEvent"/>
/// (<c>AvaloniaActivity.OnBackInvoked</c>, <c>Platform/AndroidSystemNavigationManager.cs</c>). The two are told apart by
/// what the helper gives a key: its physical key by its evdev scan code
/// (<c>Platform/Specific/Helpers/AndroidKeyInterop.cs</c>), none for the navigation bar's Back, the back gesture or a key
/// injected with no scan code, and <see cref="PhysicalKey.BrowserBack"/> for a hardware back key (<c>KEY_BACK</c>, 0x9E);
/// and its symbol (<c>GetKeySymbol</c>), none for Back (it has no character), where a keyboard's Escape key has
/// <see cref="PhysicalKey.Escape"/> (0x01) and the symbol <c>"\u001B"</c>. A soft keyboard's Escape key
/// (<c>KEYCODE_ESCAPE</c>) has no scan code and no character either, so it is taken as Back (Popover's known difference 13).
/// </remarks>
internal static class AndroidBackKey
{
    private static readonly ConditionalWeakTable<TopLevel, StrongBox<bool>> Fakes = [];

    /// <summary>
    /// The platform a top level's keys are read as, for a test: Android (true) or not (false); null gives the platform's
    /// back. Avalonia's headless platform isn't Android. It is read from the top level of the key's source: a window and
    /// the popups in its overlay layer, as every popup is on Android; a popup that is a top level of its own (a desktop's)
    /// needs its own.
    /// </summary>
    internal static void Fake(TopLevel top, bool? android)
    {
        if (android is { } value) Fakes.AddOrUpdate(top, new StrongBox<bool>(value));
        else Fakes.Remove(top);
    }

    /// <summary>Whether a key is Android's back key, not Escape: on Android, an Escape with no symbol and no Escape key.</summary>
    public static bool Is(KeyEventArgs e) =>
        e.Key == Key.Escape
        && string.IsNullOrEmpty(e.KeySymbol)
        && e.PhysicalKey is PhysicalKey.None or PhysicalKey.BrowserBack
        && OnAndroid(e.Source as Visual);

    private static bool OnAndroid(Visual? source)
    {
        var top = source is null ? null : TopLevel.GetTopLevel(source);
        return top is not null && Fakes.TryGetValue(top, out var fake) ? fake.Value : OperatingSystem.IsAndroid();
    }
}
