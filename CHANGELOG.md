# Changelog

All notable changes to **3key macropad** are documented in this file.

## [v1.0.1] - 2026-12-05

### Added
- **No Key Option (`(None)` / `No Key`):**
  - Added `(None)` to the shortcut **Key** dropdown (`CmbKeySelect`), allowing unbound slots or modifier-only shortcuts (e.g., `Ctrl` alone).
  - Renamed the disabled **Action Type** pill from `Off` to **No Key** and ensured `Clear` resets modifiers, key selection, and custom label cleanly.
  - Updated shortcut and keycap display formatting to show **No Key** (or active modifiers alone) instead of `Unbound` / `None`.
- **README Screenshots & Theme Gallery:** Added theme and multi-layer screenshots (`Cyberpunk 2077`, `GTA 6`, `Fallout`, `Red Dead Redemption`) and usage guide to `README.md`.

### Binary & Hardware Behavior
- Rebuilt single-file [3Key Macropad.exe](dist/3Key%20Macropad.exe) (`~454 KB`).
- Unbound / `No Key` slots flash HID usage `0x00` to CH57x (`1189:8890`) devices, while modifier-only bindings preserve the selected modifier mask.

---

## [v1.0.0] - 2026-12-05

### Initial Release
- Zero-dependency `.NET 10` WPF app for **3 Keys + 1 Rotary Knob** (`VID 0x1189, PID 0x8890`) USB HID macropads.
- 7 built-in dark themes (`Obsidian Dark`, `Cyberpunk 2077`, `GTA 6`, `GTA V`, `Fallout`, `Fortnite`, `Red Dead Redemption`).
- Direct USB HID flashing (Shortcuts, Media, Mouse/Scroll, and Hardware LED modes) + optional **Live Software Engine** (`Text`, `Launch`, `Layer` switching via `F13`–`F18`).
- Real-time Raw Input key plunge & gradual `0°` rotary knob animations, multi-layer management, and JSON import/export.
