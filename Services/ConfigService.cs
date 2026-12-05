using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using TriKeyStudio.Models;

namespace TriKeyStudio.Services;

public static class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string? _resolvedConfigPath;

    public static string DefaultConfigPath => _resolvedConfigPath ??= ResolveConfigPath();

    private static string ResolveConfigPath()
    {
        string appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TriKeyStudio");
        try
        {
            Directory.CreateDirectory(appDataDir);
            string probe = Path.Combine(appDataDir, ".write_test");
            File.WriteAllText(probe, string.Empty);
            File.Delete(probe);
            return Path.Combine(appDataDir, "profiles.json");
        }
        catch
        {
            // Portable fallback next to the executable if %AppData% is restricted
            return Path.Combine(AppContext.BaseDirectory, "profiles.json");
        }
    }

    public static AppConfig LoadOrCreateDefault()
    {
        try
        {
            if (File.Exists(DefaultConfigPath))
            {
                var json = File.ReadAllText(DefaultConfigPath);
                var loaded = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
                if (loaded is { Layers.Count: > 0 })
                {
                    loaded.ActiveLayerIndex = Math.Clamp(loaded.ActiveLayerIndex, 0, loaded.Layers.Count - 1);
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to fresh default profile if config file is corrupted
        }

        var config = CreateDefaultConfig();
        Save(config);
        return config;
    }

    public static void Save(AppConfig config)
    {
        try
        {
            var dir = Path.GetDirectoryName(DefaultConfigPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(config, JsonOptions);
            File.WriteAllText(DefaultConfigPath, json);
        }
        catch
        {
            // Ignore write errors in restricted read-only directories
        }
    }

    public static void ExportTo(string filePath, AppConfig config)
    {
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    public static AppConfig? ImportFrom(string filePath)
    {
        var json = File.ReadAllText(filePath);
        var imported = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
        if (imported is { Layers.Count: > 0 })
        {
            imported.ActiveLayerIndex = Math.Clamp(imported.ActiveLayerIndex, 0, imported.Layers.Count - 1);
            return imported;
        }
        return null;
    }

    public static AppConfig CreateDefaultConfig()
    {
        return new AppConfig
        {
            Theme = ThemeKind.ObsidianDark,
            ActiveLayerIndex = 0,
            VendorId = 0x1189,
            ProductId = 0x8890,
            Layers = new List<ProfileLayer>
            {
                new()
                {
                    Name = "Productivity",
                    Tag = "L1 · WORK",
                    LedMode = HardwareLedMode.Reactive,
                    RgbColorHex = "#4F8CFF",
                    RgbBrightness = 85,
                    Bindings = new Dictionary<MacropadInputId, MacroAction>
                    {
                        [MacropadInputId.Key1] = new() { Kind = ActionKind.Shortcut, Modifiers = KeyModifiers.Ctrl, KeyName = "C", CustomLabel = "Copy" },
                        [MacropadInputId.Key2] = new() { Kind = ActionKind.Shortcut, Modifiers = KeyModifiers.Ctrl, KeyName = "V", CustomLabel = "Paste" },
                        [MacropadInputId.Key3] = new() { Kind = ActionKind.Shortcut, Modifiers = KeyModifiers.Ctrl, KeyName = "Z", CustomLabel = "Undo" },
                        [MacropadInputId.KnobCcw] = new() { Kind = ActionKind.Mouse, MouseCommand = "ScrollDown" },
                        [MacropadInputId.KnobPress] = new() { Kind = ActionKind.SwitchLayer, TargetLayerIndex = -1, CustomLabel = "Next Layer" },
                        [MacropadInputId.KnobCw] = new() { Kind = ActionKind.Mouse, MouseCommand = "ScrollUp" }
                    }
                },
                new()
                {
                    Name = "Media & Audio",
                    Tag = "L2 · MEDIA",
                    LedMode = HardwareLedMode.Breathing,
                    RgbColorHex = "#00F0FF",
                    RgbBrightness = 90,
                    Bindings = new Dictionary<MacropadInputId, MacroAction>
                    {
                        [MacropadInputId.Key1] = new() { Kind = ActionKind.Media, MediaCommand = "PrevTrack" },
                        [MacropadInputId.Key2] = new() { Kind = ActionKind.Media, MediaCommand = "PlayPause" },
                        [MacropadInputId.Key3] = new() { Kind = ActionKind.Media, MediaCommand = "NextTrack" },
                        [MacropadInputId.KnobCcw] = new() { Kind = ActionKind.Media, MediaCommand = "VolumeDown" },
                        [MacropadInputId.KnobPress] = new() { Kind = ActionKind.Media, MediaCommand = "VolumeMute" },
                        [MacropadInputId.KnobCw] = new() { Kind = ActionKind.Media, MediaCommand = "VolumeUp" }
                    }
                },
                new()
                {
                    Name = "Code & Dev",
                    Tag = "L3 · DEV",
                    LedMode = HardwareLedMode.Static,
                    RgbColorHex = "#FF4FD8",
                    RgbBrightness = 85,
                    Bindings = new Dictionary<MacropadInputId, MacroAction>
                    {
                        [MacropadInputId.Key1] = new() { Kind = ActionKind.Shortcut, Modifiers = KeyModifiers.Ctrl, KeyName = "/", CustomLabel = "Comment" },
                        [MacropadInputId.Key2] = new() { Kind = ActionKind.Shortcut, Modifiers = KeyModifiers.Ctrl, KeyName = "S", CustomLabel = "Save" },
                        [MacropadInputId.Key3] = new() { Kind = ActionKind.Shortcut, Modifiers = KeyModifiers.Ctrl | KeyModifiers.Shift, KeyName = "P", CustomLabel = "Palette" },
                        [MacropadInputId.KnobCcw] = new() { Kind = ActionKind.Shortcut, Modifiers = KeyModifiers.Ctrl, KeyName = "-", CustomLabel = "Zoom -" },
                        [MacropadInputId.KnobPress] = new() { Kind = ActionKind.Shortcut, Modifiers = KeyModifiers.Ctrl, KeyName = "0", CustomLabel = "Reset" },
                        [MacropadInputId.KnobCw] = new() { Kind = ActionKind.Shortcut, Modifiers = KeyModifiers.Ctrl, KeyName = "=", CustomLabel = "Zoom +" }
                    }
                }
            }
        };
    }
}
