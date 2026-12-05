using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using TriKeyStudio.Models;

namespace TriKeyStudio.Services;

public sealed class RawInputMonitor : IDisposable
{
    private const int WmInput = 0x00FF;
    private const uint RidevInputsink = 0x00000100;
    private const uint RidInput = 0x10000003;
    private const uint RidiDeviceName = 0x20000007;

    private const uint RimTypeMouse = 0;
    private const uint RimTypeKeyboard = 1;
    private const uint RimTypeHid = 2;

    private const ushort RiKeyBreak = 0x0001;
    private const ushort RiMouseLeftDown = 0x0001;
    private const ushort RiMouseRightDown = 0x0004;
    private const ushort RiMouseMiddleDown = 0x0010;
    private const ushort RiMouseButton4Down = 0x0040;
    private const ushort RiMouseButton5Down = 0x0100;
    private const ushort RiMouseWheel = 0x0400;

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputDevice
    {
        public ushort usUsagePage;
        public ushort usUsage;
        public uint dwFlags;
        public IntPtr hwndTarget;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputHeader
    {
        public uint dwType;
        public uint dwSize;
        public IntPtr hDevice;
        public IntPtr wParam;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct RawMouse
    {
        [FieldOffset(0)] public ushort usFlags;
        [FieldOffset(4)] public ushort usButtonFlags;
        [FieldOffset(6)] public ushort usButtonData;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawKeyboard
    {
        public ushort MakeCode;
        public ushort Flags;
        public ushort Reserved;
        public ushort VKey;
        public uint Message;
        public uint ExtraInformation;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(RawInputDevice[] pRawInputDevices, uint uiNumDevices, int cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputData(IntPtr hRawInput, uint uiCommand, IntPtr pData, ref uint pcbSize, int cbSizeHeader);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetRawInputDeviceInfo(IntPtr hDevice, uint uiCommand, IntPtr pData, ref uint pcbSize);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private HwndSource? _hwndSource;
    private Func<ProfileLayer?>? _getActiveLayer;
    private Func<HostTriggerMapping>? _getTriggers;
    private Func<ushort>? _getTargetVid;
    private Action<MacropadInputId>? _onInputAnimated;
    private readonly Dictionary<IntPtr, bool> _macropadDeviceCache = new();
    private ushort _cachedVid;

    public void Attach(
        Window window,
        Func<ProfileLayer?> getActiveLayer,
        Func<HostTriggerMapping> getTriggers,
        Func<ushort> getTargetVid,
        Action<MacropadInputId> onInputAnimated)
    {
        _getActiveLayer = getActiveLayer;
        _getTriggers = getTriggers;
        _getTargetVid = getTargetVid;
        _onInputAnimated = onInputAnimated;

        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        _hwndSource = HwndSource.FromHwnd(hwnd);
        _hwndSource?.AddHook(WndProc);

        var devices = new[]
        {
            new RawInputDevice { usUsagePage = 0x01, usUsage = 0x06, dwFlags = RidevInputsink, hwndTarget = hwnd }, // Keyboard
            new RawInputDevice { usUsagePage = 0x01, usUsage = 0x02, dwFlags = RidevInputsink, hwndTarget = hwnd }, // Mouse
            new RawInputDevice { usUsagePage = 0x0C, usUsage = 0x01, dwFlags = RidevInputsink, hwndTarget = hwnd }  // Consumer Control
        };

        RegisterRawInputDevices(devices, (uint)devices.Length, Marshal.SizeOf<RawInputDevice>());
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmInput)
            ProcessRawInput(lParam);
        return IntPtr.Zero;
    }

    private void ProcessRawInput(IntPtr hRawInput)
    {
        uint size = 0;
        int headerSize = Marshal.SizeOf<RawInputHeader>();
        if (GetRawInputData(hRawInput, RidInput, IntPtr.Zero, ref size, headerSize) != 0 || size == 0)
            return;

        IntPtr buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (GetRawInputData(hRawInput, RidInput, buffer, ref size, headerSize) != size)
                return;

            var header = Marshal.PtrToStructure<RawInputHeader>(buffer);
            if (header.hDevice == IntPtr.Zero) return; // Ignore synthetic injected events

            var layer = _getActiveLayer?.Invoke();
            if (layer is null) return;

            bool fromMacropad = IsFromTargetMacropad(header.hDevice);

            switch (header.dwType)
            {
                case RimTypeKeyboard:
                    var kb = Marshal.PtrToStructure<RawKeyboard>(IntPtr.Add(buffer, headerSize));
                    if ((kb.Flags & RiKeyBreak) == 0)
                        HandleKeyboard(kb.VKey, layer, fromMacropad);
                    break;

                case RimTypeMouse:
                    if (fromMacropad)
                    {
                        var mouse = Marshal.PtrToStructure<RawMouse>(IntPtr.Add(buffer, headerSize));
                        HandleMacropadMouse(mouse, layer);
                    }
                    break;

                case RimTypeHid:
                    HandleConsumerHid(buffer, headerSize, (int)size, layer);
                    break;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private void HandleKeyboard(ushort vk, ProfileLayer layer, bool fromMacropad)
    {
        // Ignore standalone modifier key presses
        if (vk is 0x10 or 0x11 or 0x12 or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5 or 0x5B or 0x5C)
            return;

        // 1. Check Media virtual keys (Volume/Play/Next/Prev)
        foreach (MacropadInputId id in Enum.GetValues<MacropadInputId>())
        {
            var binding = layer.GetBinding(id);
            if (binding.Kind == ActionKind.Media &&
                KeyCodeCatalog.GetMediaVirtualKey(binding.MediaCommand) == vk)
            {
                _onInputAnimated?.Invoke(id);
                return;
            }
        }

        if (vk == 0xAE) { _onInputAnimated?.Invoke(MacropadInputId.KnobCcw); return; }
        if (vk == 0xAD) { _onInputAnimated?.Invoke(MacropadInputId.KnobPress); return; }
        if (vk == 0xAF) { _onInputAnimated?.Invoke(MacropadInputId.KnobCw); return; }

        var keyDef = KeyCodeCatalog.FindByVirtualKey(vk);
        if (keyDef is null) return;

        // 2. Check Host Trigger keys (F13-F18)
        if (_getTriggers is not null)
        {
            var triggers = _getTriggers();
            foreach (MacropadInputId id in Enum.GetValues<MacropadInputId>())
            {
                if (string.Equals(triggers.GetTrigger(id), keyDef.Name, StringComparison.OrdinalIgnoreCase))
                {
                    _onInputAnimated?.Invoke(id);
                    return;
                }
            }
        }

        // 3. Match bound Shortcut on current layer (only if modifiers match or event came from macropad)
        var currentMods = GetCurrentModifiers();
        foreach (MacropadInputId id in Enum.GetValues<MacropadInputId>())
        {
            var binding = layer.GetBinding(id);
            if (binding.Kind != ActionKind.Shortcut) continue;
            if (!string.Equals(binding.KeyName, keyDef.Name, StringComparison.OrdinalIgnoreCase)) continue;

            if (binding.Modifiers == currentMods || (fromMacropad && binding.Modifiers != KeyModifiers.None))
            {
                _onInputAnimated?.Invoke(id);
                return;
            }
        }
    }

    private void HandleMacropadMouse(RawMouse mouse, ProfileLayer layer)
    {
        ushort flags = mouse.usButtonFlags;
        if ((flags & RiMouseWheel) != 0)
        {
            short wheelDelta = unchecked((short)mouse.usButtonData);
            if (wheelDelta > 0)
            {
                var match = FindMouseBinding(layer, "ScrollUp") ?? MacropadInputId.KnobCw;
                _onInputAnimated?.Invoke(match);
            }
            else if (wheelDelta < 0)
            {
                var match = FindMouseBinding(layer, "ScrollDown") ?? MacropadInputId.KnobCcw;
                _onInputAnimated?.Invoke(match);
            }
            return;
        }

        if ((flags & RiMouseLeftDown) != 0)
            _onInputAnimated?.Invoke(FindMouseBinding(layer, "LeftClick") ?? MacropadInputId.Key1);
        else if ((flags & RiMouseRightDown) != 0)
            _onInputAnimated?.Invoke(FindMouseBinding(layer, "RightClick") ?? MacropadInputId.Key2);
        else if ((flags & RiMouseMiddleDown) != 0)
            _onInputAnimated?.Invoke(FindMouseBinding(layer, "MiddleClick") ?? MacropadInputId.KnobPress);
        else if ((flags & RiMouseButton4Down) != 0)
            _onInputAnimated?.Invoke(FindMouseBinding(layer, "MouseBack") ?? MacropadInputId.Key1);
        else if ((flags & RiMouseButton5Down) != 0)
            _onInputAnimated?.Invoke(FindMouseBinding(layer, "MouseForward") ?? MacropadInputId.Key3);
    }

    private void HandleConsumerHid(IntPtr buffer, int headerSize, int totalSize, ProfileLayer layer)
    {
        // RAWHID: dwSizeHid (4 bytes), dwCount (4 bytes), bRawData[dwSizeHid * dwCount]
        if (totalSize < headerSize + 8 + 2) return;
        int sizeHid = Marshal.ReadInt32(buffer, headerSize);
        int count = Marshal.ReadInt32(buffer, headerSize + 4);
        if (sizeHid < 2 || count < 1 || totalSize < headerSize + 8 + sizeHid) return;

        int dataOffset = headerSize + 8;
        ushort usage = 0;

        // Consumer HID reports are either [reportId, usageLo, usageHi] (3+ bytes) or [usageLo, usageHi] (2 bytes)
        if (sizeHid >= 3)
        {
            byte b0 = Marshal.ReadByte(buffer, dataOffset);
            byte b1 = Marshal.ReadByte(buffer, dataOffset + 1);
            byte b2 = Marshal.ReadByte(buffer, dataOffset + 2);
            usage = b0 is 0x01 or 0x02 or 0x03 or 0x04
                ? (ushort)(b1 | (b2 << 8))
                : (ushort)(b0 | (b1 << 8));
        }
        else
        {
            byte b0 = Marshal.ReadByte(buffer, dataOffset);
            byte b1 = Marshal.ReadByte(buffer, dataOffset + 1);
            usage = (ushort)(b0 | (b1 << 8));
        }

        if (usage == 0) return; // Ignore key-up release report

        foreach (MacropadInputId id in Enum.GetValues<MacropadInputId>())
        {
            var binding = layer.GetBinding(id);
            if (binding.Kind == ActionKind.Media &&
                KeyCodeCatalog.GetMediaConsumerUsage(binding.MediaCommand) == usage)
            {
                _onInputAnimated?.Invoke(id);
                return;
            }
        }

        // Default fallback for standard volume consumer usages
        if (usage == 0x00EA) _onInputAnimated?.Invoke(MacropadInputId.KnobCcw);
        else if (usage == 0x00E2) _onInputAnimated?.Invoke(MacropadInputId.KnobPress);
        else if (usage == 0x00E9) _onInputAnimated?.Invoke(MacropadInputId.KnobCw);
    }

    private static MacropadInputId? FindMouseBinding(ProfileLayer layer, string cmd)
    {
        foreach (MacropadInputId id in Enum.GetValues<MacropadInputId>())
        {
            var b = layer.GetBinding(id);
            if (b.Kind == ActionKind.Mouse && b.MouseCommand == cmd)
                return id;
        }
        return null;
    }

    private bool IsFromTargetMacropad(IntPtr hDevice)
    {
        ushort vid = _getTargetVid?.Invoke() ?? 0x1189;
        if (_cachedVid != vid)
        {
            _macropadDeviceCache.Clear();
            _cachedVid = vid;
        }

        if (_macropadDeviceCache.TryGetValue(hDevice, out bool cached))
            return cached;

        bool match = false;
        uint charCount = 0;
        if (GetRawInputDeviceInfo(hDevice, RidiDeviceName, IntPtr.Zero, ref charCount) == 0 && charCount > 0)
        {
            IntPtr strPtr = Marshal.AllocHGlobal((int)charCount * 2);
            try
            {
                if (GetRawInputDeviceInfo(hDevice, RidiDeviceName, strPtr, ref charCount) > 0)
                {
                    string? name = Marshal.PtrToStringUni(strPtr);
                    if (!string.IsNullOrEmpty(name))
                    {
                        match = name.Contains($"VID_{vid:X4}", StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(strPtr);
            }
        }

        _macropadDeviceCache[hDevice] = match;
        return match;
    }

    private static KeyModifiers GetCurrentModifiers()
    {
        var mods = KeyModifiers.None;
        if ((GetAsyncKeyState(0x11) & 0x8000) != 0) mods |= KeyModifiers.Ctrl;
        if ((GetAsyncKeyState(0x10) & 0x8000) != 0) mods |= KeyModifiers.Shift;
        if ((GetAsyncKeyState(0x12) & 0x8000) != 0) mods |= KeyModifiers.Alt;
        if (((GetAsyncKeyState(0x5B) | GetAsyncKeyState(0x5C)) & 0x8000) != 0) mods |= KeyModifiers.Win;
        return mods;
    }

    public void Dispose()
    {
        _hwndSource?.RemoveHook(WndProc);
        _hwndSource = null;
    }
}
