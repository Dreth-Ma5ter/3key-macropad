using System.Windows.Input;
using TriKeyStudio.Models;

namespace TriKeyStudio.Services;

public sealed record KeyDefinition(string Name, ushort VirtualKey, byte HidUsageId);

public static class KeyCodeCatalog
{
    public static readonly IReadOnlyList<KeyDefinition> AllKeys = BuildKeys();

    public static readonly IReadOnlyList<string> MediaCommands = new[]
    {
        "PlayPause", "VolumeUp", "VolumeDown", "VolumeMute", "NextTrack", "PrevTrack", "Stop"
    };

    public static readonly IReadOnlyList<string> MouseCommands = new[]
    {
        "ScrollUp", "ScrollDown", "LeftClick", "RightClick", "MiddleClick", "MouseBack", "MouseForward"
    };

    private static readonly Dictionary<string, KeyDefinition> ByName =
        AllKeys.ToDictionary(k => k.Name, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<ushort, KeyDefinition> ByVk =
        AllKeys.GroupBy(k => k.VirtualKey).ToDictionary(g => g.Key, g => g.First());

    public static KeyDefinition? FindByName(string? name) =>
        string.IsNullOrWhiteSpace(name) ? null : (ByName.TryGetValue(name, out var def) ? def : null);

    public static KeyDefinition? FindByVirtualKey(ushort vk) =>
        ByVk.TryGetValue(vk, out var def) ? def : null;

    public static string? NameFromWpfKey(Key key)
    {
        var vk = (ushort)KeyInterop.VirtualKeyFromKey(key);
        return FindByVirtualKey(vk)?.Name;
    }

    public static byte ToHidModifierMask(KeyModifiers mods)
    {
        byte mask = 0;
        if (mods.HasFlag(KeyModifiers.Ctrl)) mask |= 0x01;  // Left Ctrl
        if (mods.HasFlag(KeyModifiers.Shift)) mask |= 0x02; // Left Shift
        if (mods.HasFlag(KeyModifiers.Alt)) mask |= 0x04;   // Left Alt
        if (mods.HasFlag(KeyModifiers.Win)) mask |= 0x08;   // Left GUI
        return mask;
    }

    public static ushort GetMediaConsumerUsage(string mediaCommand) => mediaCommand switch
    {
        "VolumeUp" => 0x00E9,
        "VolumeDown" => 0x00EA,
        "VolumeMute" => 0x00E2,
        "PlayPause" => 0x00CD,
        "NextTrack" => 0x00B5,
        "PrevTrack" => 0x00B6,
        "Stop" => 0x00B7,
        _ => 0x00CD
    };

    public static ushort GetMediaVirtualKey(string mediaCommand) => mediaCommand switch
    {
        "VolumeUp" => 0xAF,
        "VolumeDown" => 0xAE,
        "VolumeMute" => 0xAD,
        "PlayPause" => 0xB3,
        "NextTrack" => 0xB0,
        "PrevTrack" => 0xB1,
        "Stop" => 0xB2,
        _ => 0xB3
    };

    private static IReadOnlyList<KeyDefinition> BuildKeys()
    {
        var list = new List<KeyDefinition>(80);

        for (int i = 0; i < 26; i++)
        {
            var ch = (char)('A' + i);
            list.Add(new KeyDefinition(ch.ToString(), (ushort)(0x41 + i), (byte)(0x04 + i)));
        }

        // Top row numbers 1..9, 0
        for (int i = 1; i <= 9; i++)
            list.Add(new KeyDefinition(i.ToString(), (ushort)(0x30 + i), (byte)(0x1E + i - 1)));
        list.Add(new KeyDefinition("0", 0x30, 0x27));

        // Function keys F1..F24
        for (int i = 1; i <= 24; i++)
        {
            byte hid = i <= 12 ? (byte)(0x3A + i - 1) : (byte)(0x68 + i - 13);
            list.Add(new KeyDefinition($"F{i}", (ushort)(0x70 + i - 1), hid));
        }

        list.AddRange(new[]
        {
            new KeyDefinition("Enter", 0x0D, 0x28),
            new KeyDefinition("Esc", 0x1B, 0x29),
            new KeyDefinition("Backspace", 0x08, 0x2A),
            new KeyDefinition("Tab", 0x09, 0x2B),
            new KeyDefinition("Space", 0x20, 0x2C),
            new KeyDefinition("-", 0xBD, 0x2D),
            new KeyDefinition("=", 0xBB, 0x2E),
            new KeyDefinition("[", 0xDB, 0x2F),
            new KeyDefinition("]", 0xDD, 0x30),
            new KeyDefinition("\\", 0xDC, 0x31),
            new KeyDefinition(";", 0xBA, 0x33),
            new KeyDefinition("'", 0xDE, 0x34),
            new KeyDefinition("`", 0xC0, 0x35),
            new KeyDefinition(",", 0xBC, 0x36),
            new KeyDefinition(".", 0xBE, 0x37),
            new KeyDefinition("/", 0xBF, 0x38),
            new KeyDefinition("PrintScreen", 0x2C, 0x46),
            new KeyDefinition("Insert", 0x2D, 0x49),
            new KeyDefinition("Home", 0x24, 0x4A),
            new KeyDefinition("PageUp", 0x21, 0x4B),
            new KeyDefinition("Delete", 0x2E, 0x4C),
            new KeyDefinition("End", 0x23, 0x4D),
            new KeyDefinition("PageDown", 0x22, 0x4E),
            new KeyDefinition("Right", 0x27, 0x4F),
            new KeyDefinition("Left", 0x25, 0x50),
            new KeyDefinition("Down", 0x28, 0x51),
            new KeyDefinition("Up", 0x26, 0x52)
        });

        return list;
    }
}
