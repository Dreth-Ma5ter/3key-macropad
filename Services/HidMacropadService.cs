using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using TriKeyStudio.Models;

namespace TriKeyStudio.Services;

public sealed class HidMacropadService
{
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareRead = 0x00000001;
    private const uint FileShareWrite = 0x00000002;
    private const uint OpenExisting = 3;
    private const int DigcfPresent = 0x02;
    private const int DigcfDeviceInterface = 0x10;

    [StructLayout(LayoutKind.Sequential)]
    private struct SpDeviceInterfaceData
    {
        public int cbSize;
        public Guid InterfaceClassGuid;
        public int Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HiddAttributes
    {
        public int Size;
        public ushort VendorID;
        public ushort ProductID;
        public ushort VersionNumber;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HidpCaps
    {
        public ushort Usage;
        public ushort UsagePage;
        public ushort InputReportByteLength;
        public ushort OutputReportByteLength;
        public ushort FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
        public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes;
        public ushort NumberInputButtonCaps;
        public ushort NumberInputValueCaps;
        public ushort NumberInputDataIndices;
        public ushort NumberOutputButtonCaps;
        public ushort NumberOutputValueCaps;
        public ushort NumberOutputDataIndices;
        public ushort NumberFeatureButtonCaps;
        public ushort NumberFeatureValueCaps;
        public ushort NumberFeatureDataIndices;
    }

    [DllImport("hid.dll")]
    private static extern void HidD_GetHidGuid(out Guid hidGuid);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_GetAttributes(SafeFileHandle hidDeviceObject, ref HiddAttributes attributes);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_GetPreparsedData(SafeFileHandle hidDeviceObject, out IntPtr preparsedData);

    [DllImport("hid.dll")]
    private static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

    [DllImport("hid.dll")]
    private static extern int HidP_GetCaps(IntPtr preparsedData, out HidpCaps capabilities);

    [DllImport("hid.dll", CharSet = CharSet.Unicode)]
    private static extern bool HidD_GetProductString(SafeFileHandle hidDeviceObject, StringBuilder buffer, int bufferLength);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_SetOutputReport(SafeFileHandle hidDeviceObject, byte[] reportBuffer, int reportBufferLength);

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_SetFeature(SafeFileHandle hidDeviceObject, byte[] reportBuffer, int reportBufferLength);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(
        ref Guid classGuid, string? enumerator, IntPtr hwndParent, int flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInterfaces(
        IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid,
        int memberIndex, ref SpDeviceInterfaceData deviceInterfaceData);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(
        IntPtr deviceInfoSet, ref SpDeviceInterfaceData deviceInterfaceData,
        IntPtr deviceInterfaceDetailData, int deviceInterfaceDetailDataSize,
        out int requiredSize, IntPtr deviceInfoData);

    [DllImport("setupapi.dll")]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName, uint dwDesiredAccess, uint dwShareMode,
        IntPtr lpSecurityAttributes, uint dwCreationDisposition,
        uint dwFlagsAndAttributes, IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteFile(
        SafeFileHandle hFile, byte[] lpBuffer, uint nNumberOfBytesToWrite,
        out uint lpNumberOfBytesWritten, IntPtr lpOverlapped);

    public IReadOnlyList<HidDeviceInfo> EnumerateDevices()
    {
        var results = new List<HidDeviceInfo>();
        HidD_GetHidGuid(out var hidGuid);

        var devInfoSet = SetupDiGetClassDevs(ref hidGuid, null, IntPtr.Zero, DigcfPresent | DigcfDeviceInterface);
        if (devInfoSet == IntPtr.Zero || devInfoSet == new IntPtr(-1))
            return results;

        try
        {
            var ifaceData = new SpDeviceInterfaceData { cbSize = Marshal.SizeOf<SpDeviceInterfaceData>() };
            for (int index = 0; SetupDiEnumDeviceInterfaces(devInfoSet, IntPtr.Zero, ref hidGuid, index, ref ifaceData); index++)
            {
                SetupDiGetDeviceInterfaceDetail(devInfoSet, ref ifaceData, IntPtr.Zero, 0, out int requiredSize, IntPtr.Zero);
                if (requiredSize <= 0) continue;

                IntPtr detailBuf = Marshal.AllocHGlobal(requiredSize);
                try
                {
                    Marshal.WriteInt32(detailBuf, IntPtr.Size == 8 ? 8 : 6);
                    if (!SetupDiGetDeviceInterfaceDetail(devInfoSet, ref ifaceData, detailBuf, requiredSize, out _, IntPtr.Zero))
                        continue;

                    string? devicePath = Marshal.PtrToStringUni(IntPtr.Add(detailBuf, 4));
                    if (string.IsNullOrWhiteSpace(devicePath)) continue;

                    using var handle = CreateFile(
                        devicePath,
                        0, // query attributes without exclusive/write access
                        FileShareRead | FileShareWrite,
                        IntPtr.Zero,
                        OpenExisting,
                        0,
                        IntPtr.Zero);

                    if (handle.IsInvalid) continue;

                    var attrs = new HiddAttributes { Size = Marshal.SizeOf<HiddAttributes>() };
                    if (!HidD_GetAttributes(handle, ref attrs)) continue;

                    ushort usagePage = 0, usage = 0, outLen = 0, inLen = 0;
                    if (HidD_GetPreparsedData(handle, out var preparsed))
                    {
                        try
                        {
                            if (HidP_GetCaps(preparsed, out var caps) > 0)
                            {
                                usagePage = caps.UsagePage;
                                usage = caps.Usage;
                                outLen = caps.OutputReportByteLength;
                                inLen = caps.InputReportByteLength;
                            }
                        }
                        finally
                        {
                            HidD_FreePreparsedData(preparsed);
                        }
                    }

                    var sb = new StringBuilder(128);
                    string productName = HidD_GetProductString(handle, sb, sb.Capacity * 2) && sb.Length > 0
                        ? sb.ToString()
                        : $"HID {attrs.VendorID:X4}:{attrs.ProductID:X4}";

                    results.Add(new HidDeviceInfo
                    {
                        DevicePath = devicePath,
                        VendorId = attrs.VendorID,
                        ProductId = attrs.ProductID,
                        UsagePage = usagePage,
                        Usage = usage,
                        OutputReportLength = outLen,
                        InputReportLength = inLen,
                        ProductName = productName
                    });
                }
                finally
                {
                    Marshal.FreeHGlobal(detailBuf);
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(devInfoSet);
        }

        return results
            .OrderByDescending(d => d.IsKnownMacropad && d.IsVendorConfigInterface)
            .ThenByDescending(d => d.IsVendorConfigInterface)
            .ThenBy(d => d.ProductName)
            .ToList();
    }

    public HidDeviceInfo? FindTargetMacropad(ushort vendorId, ushort productId)
    {
        var all = EnumerateDevices();
        return all.FirstOrDefault(d => d.VendorId == vendorId && d.ProductId == productId && d.IsVendorConfigInterface)
               ?? all.FirstOrDefault(d => d.VendorId == vendorId && d.ProductId == productId && d.OutputReportLength >= 64)
               ?? all.FirstOrDefault(d => d.IsKnownMacropad && d.IsVendorConfigInterface);
    }

    /// <summary>
    /// Builds CH57x 3-Key + 1-Knob (0x1189:0x8890) HID configuration packets matching VMacropad.
    /// Each 65-byte report is [0x03, payload..., 0x00...].
    /// </summary>
    public List<byte[]> BuildCh57xPackets(
        IReadOnlyList<ProfileLayer> layers,
        HostTriggerMapping? hostTriggers = null,
        int maxHardwareLayers = 3)
    {
        var packets = new List<byte[]>();
        int layerCount = Math.Min(layers.Count, maxHardwareLayers);

        for (int layerIdx = 0; layerIdx < layerCount; layerIdx++)
        {
            byte hwLayer = (byte)(layerIdx + 1); // 1-based layer (1..3)
            var layer = layers[layerIdx];

            // Select layer: [0xA1, layer]
            packets.Add(BuildFixedPacket(0x03, 0xA1, hwLayer));

            foreach (MacropadInputId inputId in Enum.GetValues<MacropadInputId>())
            {
                var action = layer.GetBinding(inputId);
                byte slot = MapInputToCh57xSlot(inputId);
                packets.AddRange(BuildSlotPackets(slot, inputId, action, hostTriggers));
            }

            // Save layer to flash: [0xAA, 0xAA]
            packets.Add(BuildFixedPacket(0x03, 0xAA, 0xAA));
        }

        // Hardware LED mode command (VMacropad 0xB0 0x08 <mode> + save 0xAA 0xAA)
        byte ledModeIndex = layers.Count > 0 ? MapLedModeIndex(layers[0].LedMode) : (byte)0x01;
        packets.AddRange(BuildLedPackets(ledModeIndex));

        return packets;
    }

    public static byte MapLedModeIndex(HardwareLedMode mode) => mode switch
    {
        HardwareLedMode.Off => 0x00,
        HardwareLedMode.Rainbow => 0x02, // Color Cycle
        _ => 0x01                        // Static / Reactive
    };

    public static IEnumerable<byte[]> BuildLedPackets(byte ledModeIndex)
    {
        yield return BuildFixedPacket(0x03, 0xA1, 0x01);
        yield return BuildFixedPacket(0x03, 0xB0, 0x08, ledModeIndex);
        yield return BuildFixedPacket(0x03, 0xAA, 0xAA);
    }

    public (bool Success, string Message) SendLedMode(HidDeviceInfo device, byte ledModeIndex)
    {
        var packets = BuildLedPackets(ledModeIndex).ToList();
        return SendRawPackets(device, packets, $"Sent hardware LED mode {ledModeIndex} to {device.ProductName}.");
    }

    public (bool Success, string Message) FlashToDevice(
        HidDeviceInfo device,
        IReadOnlyList<ProfileLayer> layers,
        HostTriggerMapping? hostTriggers = null,
        int maxHardwareLayers = 3)
    {
        var packets = BuildCh57xPackets(layers, hostTriggers, maxHardwareLayers);
        return SendRawPackets(
            device,
            packets,
            $"Flashed {Math.Min(layers.Count, maxHardwareLayers)} layer(s) ({packets.Count} HID packets) to {device.ProductName}.");
    }

    private (bool Success, string Message) SendRawPackets(HidDeviceInfo device, IReadOnlyList<byte[]> packets, string successMessage)
    {
        int reportSize = Math.Max((int)device.OutputReportLength, 65);

        using var handle = CreateFile(
            device.DevicePath,
            GenericRead | GenericWrite,
            FileShareRead | FileShareWrite,
            IntPtr.Zero,
            OpenExisting,
            0,
            IntPtr.Zero);

        if (handle.IsInvalid)
        {
            int err = Marshal.GetLastWin32Error();
            return (false, $"Failed to open HID interface (Win32 error {err}). Ensure no vendor tool holds the device exclusively.");
        }

        int sent = 0;
        foreach (var pkt in packets)
        {
            var buf = pkt.Length == reportSize ? pkt : ResizePacket(pkt, reportSize);
            bool ok = WriteFile(handle, buf, (uint)buf.Length, out _, IntPtr.Zero)
                      || HidD_SetOutputReport(handle, buf, buf.Length)
                      || HidD_SetFeature(handle, buf, buf.Length);
            if (!ok)
            {
                int err = Marshal.GetLastWin32Error();
                return (false, $"HID write failed at packet {sent + 1}/{packets.Count} (Win32 error {err}).");
            }
            sent++;
            Thread.Sleep(pkt.Length > 2 && pkt[1] == 0xAA ? 30 : 8);
        }

        return (true, successMessage);
    }

    public static string FormatPacketsHex(IReadOnlyList<byte[]> packets)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < packets.Count; i++)
        {
            sb.Append($"[{i + 1:00}] ");
            sb.AppendLine(string.Join(" ", packets[i].Take(10).Select(b => b.ToString("X2"))));
        }
        return sb.ToString();
    }

    private static byte MapInputToCh57xSlot(MacropadInputId id) => id switch
    {
        MacropadInputId.Key1 => 0x01,
        MacropadInputId.Key2 => 0x02,
        MacropadInputId.Key3 => 0x03,
        MacropadInputId.KnobCcw => 0x0D,   // 13 = Knob Left
        MacropadInputId.KnobPress => 0x0E, // 14 = Knob Press
        MacropadInputId.KnobCw => 0x0F,    // 15 = Knob Right
        _ => 0x01
    };

    private static IEnumerable<byte[]> BuildSlotPackets(
        byte slot,
        MacropadInputId inputId,
        MacroAction action,
        HostTriggerMapping? hostTriggers)
    {
        // Host-only actions (Text, Launch, SwitchLayer) flash their Host Trigger key (F13..F18)
        // so Live Software Engine can intercept and execute them.
        if (action.Kind is ActionKind.TextSnippet or ActionKind.LaunchApp or ActionKind.SwitchLayer)
        {
            string triggerName = hostTriggers?.GetTrigger(inputId) ?? "F13";
            byte triggerHid = KeyCodeCatalog.FindByName(triggerName)?.HidUsageId ?? 0x68;
            foreach (var p in BuildKeyboardPackets(slot, 0x00, triggerHid))
                yield return p;
            yield break;
        }

        switch (action.Kind)
        {
            case ActionKind.Shortcut:
            {
                byte mod = KeyCodeCatalog.ToHidModifierMask(action.Modifiers);
                byte code = KeyCodeCatalog.FindByName(action.KeyName)?.HidUsageId ?? 0x00;
                foreach (var p in BuildKeyboardPackets(slot, mod, code))
                    yield return p;
                break;
            }

            case ActionKind.Media:
            {
                // [slot, 2, usageLo, usageHi]
                ushort usage = KeyCodeCatalog.GetMediaConsumerUsage(action.MediaCommand);
                yield return BuildFixedPacket(
                    0x03,
                    slot,
                    0x02,
                    (byte)(usage & 0xFF),
                    (byte)((usage >> 8) & 0xFF));
                break;
            }

            case ActionKind.Mouse:
            {
                // [slot, 3, btn, 0, 0, scroll, mod]
                byte btn = action.MouseCommand switch
                {
                    "LeftClick" => (byte)0x01,
                    "RightClick" => (byte)0x02,
                    "MiddleClick" => (byte)0x04,
                    "MouseBack" => (byte)0x08,
                    "MouseForward" => (byte)0x10,
                    _ => (byte)0x00
                };
                byte scroll = action.MouseCommand switch
                {
                    "ScrollUp" => (byte)0x01,
                    "ScrollDown" => (byte)0xFF,
                    _ => (byte)0x00
                };
                yield return BuildFixedPacket(0x03, slot, 0x03, btn, 0x00, 0x00, scroll, 0x00);
                break;
            }

            default:
            {
                foreach (var p in BuildKeyboardPackets(slot, 0x00, 0x00))
                    yield return p;
                break;
            }
        }
    }

    private static IEnumerable<byte[]> BuildKeyboardPackets(byte slot, byte mod, byte keycode)
    {
        // VMacropad set_key:
        // [slot, 1, 1, 0, mod, 0]
        // [slot, 1, 1, 1, mod, code]
        yield return BuildFixedPacket(0x03, slot, 0x01, 0x01, 0x00, mod, 0x00);
        yield return BuildFixedPacket(0x03, slot, 0x01, 0x01, 0x01, mod, keycode);
    }

    private static byte[] BuildFixedPacket(params byte[] header)
    {
        var pkt = new byte[65];
        Array.Copy(header, pkt, Math.Min(header.Length, pkt.Length));
        return pkt;
    }

    private static byte[] ResizePacket(byte[] src, int targetSize)
    {
        var dst = new byte[targetSize];
        Array.Copy(src, dst, Math.Min(src.Length, targetSize));
        return dst;
    }
}
