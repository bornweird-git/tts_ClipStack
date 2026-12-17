using SharpHook;
using SharpHook.Data;

namespace ClipStack;

/// <summary>
/// Types text as individual key presses, for places where paste doesn't work, such as remote desktop
/// sessions. Remote desktop clients pass on physical keys, not text, so each character is sent as the key
/// that makes it on a US keyboard, with Shift where needed. Characters with no such key are sent as text,
/// which works in local apps but may not reach a remote session.
/// </summary>
public static class KeyTyper
{
    /// <summary>The longest text that can be typed. Longer items have to be pasted.</summary>
    public const int MaxLength = 255;

    /// <summary>Pause after each key press and release. Remote sessions drop keys that come faster.</summary>
    private static readonly TimeSpan KeyDelay = TimeSpan.FromMilliseconds(12);

    private static readonly Dictionary<char, (KeyCode Key, bool Shift)> UsKeys = BuildUsKeys();

    public static bool CanType(string text) => text.Length is > 0 and <= MaxLength;

    /// <summary>Types the text into whatever app has focus. Runs off the UI thread.</summary>
    public static Task TypeAsync(string text) => Task.Run(async () =>
    {
        await WaitForModifierRelease();
        var simulator = new EventSimulator();
        foreach (char c in text.Replace("\r\n", "\n"))
        {
            if (c == '\r') continue;
            if (UsKeys.TryGetValue(c, out var k))
            {
                if (k.Shift) { simulator.SimulateKeyPress(KeyCode.VcLeftShift); await Task.Delay(KeyDelay); }
                simulator.SimulateKeyPress(k.Key);
                await Task.Delay(KeyDelay);
                simulator.SimulateKeyRelease(k.Key);
                if (k.Shift) { await Task.Delay(KeyDelay); simulator.SimulateKeyRelease(KeyCode.VcLeftShift); }
            }
            else
            {
                simulator.SimulateTextEntry(c.ToString());
            }
            await Task.Delay(KeyDelay);
        }
    });

    /// <summary>
    /// The shortcut that started typing may still be held down. Typing while ⌘ or Ctrl is down would send
    /// shortcuts instead of characters, so wait (up to 3 seconds) until the keys are let go.
    /// </summary>
    private static async Task WaitForModifierRelease()
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (Native.ModifierKeysDown() && DateTime.UtcNow < deadline)
            await Task.Delay(30);
        await Task.Delay(50);
    }

    private static Dictionary<char, (KeyCode, bool)> BuildUsKeys()
    {
        var map = new Dictionary<char, (KeyCode, bool)>();
        for (char c = 'a'; c <= 'z'; c++)
        {
            var key = Enum.Parse<KeyCode>("Vc" + char.ToUpperInvariant(c));
            map[c] = (key, false);
            map[char.ToUpperInvariant(c)] = (key, true);
        }
        KeyCode[] digits = [KeyCode.Vc0, KeyCode.Vc1, KeyCode.Vc2, KeyCode.Vc3, KeyCode.Vc4,
                            KeyCode.Vc5, KeyCode.Vc6, KeyCode.Vc7, KeyCode.Vc8, KeyCode.Vc9];
        const string shiftedDigits = ")!@#$%^&*(";
        for (int i = 0; i < 10; i++)
        {
            map[(char)('0' + i)] = (digits[i], false);
            map[shiftedDigits[i]] = (digits[i], true);
        }
        void Pair(KeyCode key, char plain, char shifted)
        {
            map[plain] = (key, false);
            map[shifted] = (key, true);
        }
        Pair(KeyCode.VcBackQuote, '`', '~');
        Pair(KeyCode.VcMinus, '-', '_');
        Pair(KeyCode.VcEquals, '=', '+');
        Pair(KeyCode.VcOpenBracket, '[', '{');
        Pair(KeyCode.VcCloseBracket, ']', '}');
        Pair(KeyCode.VcBackslash, '\\', '|');
        Pair(KeyCode.VcSemicolon, ';', ':');
        Pair(KeyCode.VcQuote, '\'', '"');
        Pair(KeyCode.VcComma, ',', '<');
        Pair(KeyCode.VcPeriod, '.', '>');
        Pair(KeyCode.VcSlash, '/', '?');
        map[' '] = (KeyCode.VcSpace, false);
        map['\t'] = (KeyCode.VcTab, false);
        map['\n'] = (KeyCode.VcEnter, false);
        return map;
    }
}
