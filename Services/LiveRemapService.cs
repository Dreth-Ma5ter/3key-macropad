using System.Diagnostics;
using System.Runtime.InteropServices;
using TriKeyStudio.Models;

namespace TriKeyStudio.Services;

public sealed class LiveRemapService : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeydown = 0x0100;
    private const int WmSyskeydown = 0x0104;
    private const uint LlkfInjected = 0x10;

    private const uint InputMouse = 0;
    private const uint InputKeyboard = 1;
    private const uint KeyeventfKeyup = 0x0002;
    private const uint KeyeventfUnicode = 0x0004;
    private const uint KeyeventfExtendedkey = 0x0001;

    private const uint MouseeventfLeftdown = 0x0002;
    private const uint MouseeventfLeftup = 0x0004;
    private const uint MouseeventfRightdown = 0x0008;
    private const uint MouseeventfRightup = 0x0010;
    private const uint MouseeventfMiddledown = 0x0020;
    private const uint MouseeventfMiddleup = 0x0040;
    private const uint MouseeventfWheel = 0x0800;
    private const uint MouseeventfXdown = 0x0080;
    private const uint MouseeventfXup = 0x0100;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KbdLlHookStruct
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint type;
        public InputUnion u;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput mi;
        [FieldOffset(0)] public KeybdInput ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeybdInput
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);

    private IntPtr _hookHandle = IntPtr.Zero;
    private LowLevelKeyboardProc? _hookDelegate;
    private bool _isInjecting;

    private Func<ProfileLayer?>? _getActiveLayer;
    private Func<HostTriggerMapping>? _getTriggers;
    private Action<MacropadInputId>? _onInputTriggered;
    private Action<int>? _onSwitchLayer;

    public bool IsRunning => _hookHandle != IntPtr.Zero;
    public bool IsRemapEnabled { get; set; }

    public void Start(
        Func<ProfileLayer?> getActiveLayer,
        Func<HostTriggerMapping> getTriggers,
        Action<MacropadInputId> onInputTriggered,
        Action<int> onSwitchLayer,
        bool enableRemap = true)
    {
        _getActiveLayer = getActiveLayer;
        _getTriggers = getTriggers;
        _onInputTriggered = onInputTriggered;
        _onSwitchLayer = onSwitchLayer;
        IsRemapEnabled = enableRemap;

        if (IsRunning) return;

        _hookDelegate = HookCallback;
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        IntPtr modHandle = curModule is not null ? GetModuleHandle(curModule.ModuleName) : IntPtr.Zero;
        _hookHandle = SetWindowsHookEx(WhKeyboardLl, _hookDelegate, modHandle, 0);
    }

    public void Stop()
    {
        if (_hookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }
        _hookDelegate = null;
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !_isInjecting && (wParam == (IntPtr)WmKeydown || wParam == (IntPtr)WmSyskeydown))
        {
            var hookStruct = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
            if ((hookStruct.flags & LlkfInjected) == 0 && _getTriggers is not null && _getActiveLayer is not null)
            {
                ushort vk = (ushort)hookStruct.vkCode;
                var layer = _getActiveLayer();

                // 1. Check Host Trigger keys (F13-F18 etc.)
                var keyDef = KeyCodeCatalog.FindByVirtualKey(vk);
                if (keyDef is not null && layer is not null)
                {
                    var triggers = _getTriggers();
                    foreach (MacropadInputId id in Enum.GetValues<MacropadInputId>())
                    {
                        if (string.Equals(triggers.GetTrigger(id), keyDef.Name, StringComparison.OrdinalIgnoreCase))
                        {
                            _onInputTriggered?.Invoke(id);
                            if (IsRemapEnabled)
                            {
                                var action = layer.GetBinding(id);
                                if (action.Kind != ActionKind.Disabled)
                                {
                                    ExecuteAction(action, _onSwitchLayer);
                                    return (IntPtr)1; // Swallow raw trigger key
                                }
                            }
                            break;
                        }
                    }
                }

                // 2. Passive Media/Knob visualizer (animates knob/keys when hardware sends Media keys directly)
                if (layer is not null)
                {
                    foreach (MacropadInputId id in Enum.GetValues<MacropadInputId>())
                    {
                        var binding = layer.GetBinding(id);
                        if (binding.Kind == ActionKind.Media &&
                            KeyCodeCatalog.GetMediaVirtualKey(binding.MediaCommand) == vk)
                        {
                            _onInputTriggered?.Invoke(id);
                            break;
                        }
                    }

                    // Also animate knob if standard Volume keys are received directly
                    if (vk == 0xAE) _onInputTriggered?.Invoke(MacropadInputId.KnobCcw);
                    else if (vk == 0xAD) _onInputTriggered?.Invoke(MacropadInputId.KnobPress);
                    else if (vk == 0xAF) _onInputTriggered?.Invoke(MacropadInputId.KnobCw);
                }
            }
        }

        return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    public void ExecuteAction(MacroAction action, Action<int>? switchLayerCallback)
    {
        switch (action.Kind)
        {
            case ActionKind.Shortcut:
                SendShortcut(action.Modifiers, action.KeyName);
                break;

            case ActionKind.Media:
                ushort mediaVk = KeyCodeCatalog.GetMediaVirtualKey(action.MediaCommand);
                SendVirtualKey(mediaVk, extended: true);
                break;

            case ActionKind.Mouse:
                SendMouseCommand(action.MouseCommand);
                break;

            case ActionKind.TextSnippet:
                if (!string.IsNullOrEmpty(action.TextPayload))
                    SendUnicodeText(action.TextPayload);
                break;

            case ActionKind.LaunchApp:
                if (!string.IsNullOrWhiteSpace(action.LaunchTarget))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo(action.LaunchTarget.Trim()) { UseShellExecute = true });
                    }
                    catch
                    {
                        // Ignore invalid launch targets in runtime hook
                    }
                }
                break;

            case ActionKind.SwitchLayer:
                switchLayerCallback?.Invoke(action.TargetLayerIndex);
                break;
        }
    }

    private void SendShortcut(KeyModifiers mods, string keyName)
    {
        var keyDef = KeyCodeCatalog.FindByName(keyName);
        if (keyDef is null && mods == KeyModifiers.None) return;

        var inputs = new List<Input>(10);
        if (mods.HasFlag(KeyModifiers.Ctrl)) inputs.Add(KeyInput(0xA2, false));
        if (mods.HasFlag(KeyModifiers.Shift)) inputs.Add(KeyInput(0xA0, false));
        if (mods.HasFlag(KeyModifiers.Alt)) inputs.Add(KeyInput(0xA4, false));
        if (mods.HasFlag(KeyModifiers.Win)) inputs.Add(KeyInput(0x5B, false, extended: true));

        if (keyDef is not null)
        {
            bool ext = IsExtendedKey(keyDef.VirtualKey);
            inputs.Add(KeyInput(keyDef.VirtualKey, false, ext));
            inputs.Add(KeyInput(keyDef.VirtualKey, true, ext));
        }

        if (mods.HasFlag(KeyModifiers.Win)) inputs.Add(KeyInput(0x5B, true, extended: true));
        if (mods.HasFlag(KeyModifiers.Alt)) inputs.Add(KeyInput(0xA4, true));
        if (mods.HasFlag(KeyModifiers.Shift)) inputs.Add(KeyInput(0xA0, true));
        if (mods.HasFlag(KeyModifiers.Ctrl)) inputs.Add(KeyInput(0xA2, true));

        DispatchInputs(inputs.ToArray());
    }

    private void SendVirtualKey(ushort vk, bool extended = false)
    {
        DispatchInputs(new[]
        {
            KeyInput(vk, false, extended),
            KeyInput(vk, true, extended)
        });
    }

    private void SendUnicodeText(string text)
    {
        var inputs = new List<Input>(text.Length * 2);
        foreach (char ch in text)
        {
            inputs.Add(new Input
            {
                type = InputKeyboard,
                u = new InputUnion { ki = new KeybdInput { wVk = 0, wScan = ch, dwFlags = KeyeventfUnicode } }
            });
            inputs.Add(new Input
            {
                type = InputKeyboard,
                u = new InputUnion { ki = new KeybdInput { wVk = 0, wScan = ch, dwFlags = KeyeventfUnicode | KeyeventfKeyup } }
            });
        }
        DispatchInputs(inputs.ToArray());
    }

    private void SendMouseCommand(string cmd)
    {
        Input[] inputs = cmd switch
        {
            "ScrollUp" => new[] { MouseInputEvent(MouseeventfWheel, 120) },
            "ScrollDown" => new[] { MouseInputEvent(MouseeventfWheel, unchecked((uint)-120)) },
            "LeftClick" => new[] { MouseInputEvent(MouseeventfLeftdown), MouseInputEvent(MouseeventfLeftup) },
            "RightClick" => new[] { MouseInputEvent(MouseeventfRightdown), MouseInputEvent(MouseeventfRightup) },
            "MiddleClick" => new[] { MouseInputEvent(MouseeventfMiddledown), MouseInputEvent(MouseeventfMiddleup) },
            "MouseBack" => new[] { MouseInputEvent(MouseeventfXdown, 1), MouseInputEvent(MouseeventfXup, 1) },
            "MouseForward" => new[] { MouseInputEvent(MouseeventfXdown, 2), MouseInputEvent(MouseeventfXup, 2) },
            _ => Array.Empty<Input>()
        };

        if (inputs.Length > 0)
            DispatchInputs(inputs);
    }

    private void DispatchInputs(Input[] inputs)
    {
        if (inputs.Length == 0) return;
        _isInjecting = true;
        try
        {
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
        }
        finally
        {
            _isInjecting = false;
        }
    }

    private static Input KeyInput(ushort vk, bool keyUp, bool extended = false) => new()
    {
        type = InputKeyboard,
        u = new InputUnion
        {
            ki = new KeybdInput
            {
                wVk = vk,
                dwFlags = (keyUp ? KeyeventfKeyup : 0u) | (extended ? KeyeventfExtendedkey : 0u)
            }
        }
    };

    private static Input MouseInputEvent(uint flags, uint mouseData = 0) => new()
    {
        type = InputMouse,
        u = new InputUnion
        {
            mi = new MouseInput { dwFlags = flags, mouseData = mouseData }
        }
    };

    private static bool IsExtendedKey(ushort vk) =>
        vk is 0x21 or 0x22 or 0x23 or 0x24 or 0x25 or 0x26 or 0x27 or 0x28 or 0x2D or 0x2E;

    public void Dispose() => Stop();
}
