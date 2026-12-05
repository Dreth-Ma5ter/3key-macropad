using System.Text.Json.Serialization;

namespace TriKeyStudio.Models;

public enum MacropadInputId
{
    Key1 = 0,
    Key2 = 1,
    Key3 = 2,
    KnobCcw = 3,
    KnobPress = 4,
    KnobCw = 5
}

public enum ActionKind
{
    Shortcut = 0,
    Media = 1,
    Mouse = 2,
    TextSnippet = 3,
    LaunchApp = 4,
    SwitchLayer = 5,
    Disabled = 6
}

[Flags]
public enum KeyModifiers
{
    None = 0,
    Ctrl = 1,
    Shift = 2,
    Alt = 4,
    Win = 8
}

public enum ThemeKind
{
    ObsidianDark = 0,
    Cyberpunk = 1,
    Gta6 = 2,
    Fallout = 3,
    Gta5 = 4,
    Fortnite = 5,
    RedDeadRedemption = 6
}

public enum HardwareLedMode
{
    Off = 0,
    Static = 1,
    Breathing = 2,
    Reactive = 3,
    Rainbow = 4
}

public sealed class MacroAction
{
    public ActionKind Kind { get; set; } = ActionKind.Shortcut;
    public KeyModifiers Modifiers { get; set; } = KeyModifiers.None;
    public string KeyName { get; set; } = "C";
    public string MediaCommand { get; set; } = "PlayPause";
    public string MouseCommand { get; set; } = "ScrollUp";
    public string TextPayload { get; set; } = string.Empty;
    public string LaunchTarget { get; set; } = string.Empty;
    public int TargetLayerIndex { get; set; } = -1; // -1 = cycle next layer
    public string CustomLabel { get; set; } = string.Empty;

    public MacroAction Clone() => new()
    {
        Kind = Kind,
        Modifiers = Modifiers,
        KeyName = KeyName,
        MediaCommand = MediaCommand,
        MouseCommand = MouseCommand,
        TextPayload = TextPayload,
        LaunchTarget = LaunchTarget,
        TargetLayerIndex = TargetLayerIndex,
        CustomLabel = CustomLabel
    };

    public string GetDisplayLabel()
    {
        if (!string.IsNullOrWhiteSpace(CustomLabel))
            return CustomLabel;

        return Kind switch
        {
            ActionKind.Disabled => "No Key",
            ActionKind.Media => MediaCommand switch
            {
                "VolumeUp" => "Vol +",
                "VolumeDown" => "Vol -",
                "VolumeMute" => "Mute",
                "PlayPause" => "Play/Pause",
                "NextTrack" => "Next",
                "PrevTrack" => "Prev",
                "Stop" => "Stop",
                _ => MediaCommand
            },
            ActionKind.Mouse => MouseCommand switch
            {
                "ScrollUp" => "Scroll ↑",
                "ScrollDown" => "Scroll ↓",
                "LeftClick" => "L-Click",
                "RightClick" => "R-Click",
                "MiddleClick" => "M-Click",
                "MouseBack" => "Back",
                "MouseForward" => "Forward",
                _ => MouseCommand
            },
            ActionKind.TextSnippet => string.IsNullOrEmpty(TextPayload)
                ? "Text"
                : (TextPayload.Length > 10 ? TextPayload[..10] + "…" : TextPayload),
            ActionKind.LaunchApp => string.IsNullOrEmpty(LaunchTarget)
                ? "Launch"
                : System.IO.Path.GetFileNameWithoutExtension(LaunchTarget) is { Length: > 0 } name
                    ? (name.Length > 10 ? name[..10] + "…" : name)
                    : "URL",
            ActionKind.SwitchLayer => TargetLayerIndex < 0 ? "Next Layer" : $"Layer {TargetLayerIndex + 1}",
            ActionKind.Shortcut => FormatShortcut(Modifiers, KeyName),
            _ => "No Key"
        };
    }

    public static string FormatShortcut(KeyModifiers mods, string keyName)
    {
        var parts = new List<string>(5);
        if (mods.HasFlag(KeyModifiers.Ctrl)) parts.Add("Ctrl");
        if (mods.HasFlag(KeyModifiers.Shift)) parts.Add("Shift");
        if (mods.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
        if (mods.HasFlag(KeyModifiers.Win)) parts.Add("Win");
        if (!string.IsNullOrWhiteSpace(keyName) &&
            !string.Equals(keyName, "(None)", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(keyName, "None", StringComparison.OrdinalIgnoreCase))
        {
            parts.Add(keyName);
        }
        return parts.Count > 0 ? string.Join("+", parts) : "No Key";
    }
}

public sealed class ProfileLayer
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Layer";
    public string Tag { get; set; } = "WORK";
    public HardwareLedMode LedMode { get; set; } = HardwareLedMode.Reactive;
    public string RgbColorHex { get; set; } = "#4F8CFF";
    public int RgbBrightness { get; set; } = 80;
    public int RgbSpeed { get; set; } = 5;
    public Dictionary<MacropadInputId, MacroAction> Bindings { get; set; } = CreateDefaultBindings();

    public static Dictionary<MacropadInputId, MacroAction> CreateDefaultBindings() => new()
    {
        [MacropadInputId.Key1] = new MacroAction(),
        [MacropadInputId.Key2] = new MacroAction(),
        [MacropadInputId.Key3] = new MacroAction(),
        [MacropadInputId.KnobCcw] = new MacroAction { Kind = ActionKind.Media, MediaCommand = "VolumeDown" },
        [MacropadInputId.KnobPress] = new MacroAction { Kind = ActionKind.Media, MediaCommand = "VolumeMute" },
        [MacropadInputId.KnobCw] = new MacroAction { Kind = ActionKind.Media, MediaCommand = "VolumeUp" }
    };

    public MacroAction GetBinding(MacropadInputId id)
    {
        if (!Bindings.TryGetValue(id, out var action))
        {
            action = new MacroAction();
            Bindings[id] = action;
        }
        return action;
    }

    public ProfileLayer Clone(string newName)
    {
        var copy = new ProfileLayer
        {
            Id = Guid.NewGuid().ToString("N")[..8],
            Name = newName,
            Tag = Tag,
            LedMode = LedMode,
            RgbColorHex = RgbColorHex,
            RgbBrightness = RgbBrightness,
            RgbSpeed = RgbSpeed,
            Bindings = new Dictionary<MacropadInputId, MacroAction>()
        };
        foreach (var kv in Bindings)
            copy.Bindings[kv.Key] = kv.Value.Clone();
        return copy;
    }
}

public sealed class HostTriggerMapping
{
    public string Key1Trigger { get; set; } = "F13";
    public string Key2Trigger { get; set; } = "F14";
    public string Key3Trigger { get; set; } = "F15";
    public string KnobCcwTrigger { get; set; } = "F16";
    public string KnobPressTrigger { get; set; } = "F17";
    public string KnobCwTrigger { get; set; } = "F18";

    public string GetTrigger(MacropadInputId id) => id switch
    {
        MacropadInputId.Key1 => Key1Trigger,
        MacropadInputId.Key2 => Key2Trigger,
        MacropadInputId.Key3 => Key3Trigger,
        MacropadInputId.KnobCcw => KnobCcwTrigger,
        MacropadInputId.KnobPress => KnobPressTrigger,
        MacropadInputId.KnobCw => KnobCwTrigger,
        _ => string.Empty
    };
}

public sealed class AppConfig
{
    public ThemeKind Theme { get; set; } = ThemeKind.ObsidianDark;
    public int ActiveLayerIndex { get; set; } = 0;
    public ushort VendorId { get; set; } = 0x1189;
    public ushort ProductId { get; set; } = 0x8890;
    public bool LiveEngineEnabled { get; set; } = false;
    public bool AnimationsEnabled { get; set; } = true;
    public bool DottedBackgroundEnabled { get; set; } = true;
    public bool FlashAllLayers { get; set; } = false;
    public string BoundDeviceHandleName { get; set; } = string.Empty;
    public HostTriggerMapping HostTriggers { get; set; } = new();
    public List<ProfileLayer> Layers { get; set; } = new();
}

public sealed class HidDeviceInfo
{
    public string DevicePath { get; init; } = string.Empty;
    public ushort VendorId { get; init; }
    public ushort ProductId { get; init; }
    public ushort UsagePage { get; init; }
    public ushort Usage { get; init; }
    public ushort OutputReportLength { get; init; }
    public ushort InputReportLength { get; init; }
    public string ProductName { get; init; } = "USB HID Device";
    public bool IsKnownMacropad => VendorId == 0x1189 && ProductId is 0x8890 or 0x8840 or 0x8842 or 0x8832;
    public bool IsVendorConfigInterface => UsagePage >= 0xFF00 && OutputReportLength >= 64;

    [JsonIgnore]
    public string DisplayTitle =>
        $"{ProductName}  [{VendorId:X4}:{ProductId:X4} | UP:{UsagePage:X4} Out:{OutputReportLength}]";
}
