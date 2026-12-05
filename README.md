# 3key macropad (by Dreth)

A lightweight, **zero-dependency** native Windows WPF application (`.NET 10`) built to program 3-key + 1-rotary-knob macropads.

## Highlights
- **Zero External Dependencies:** Built on `.NET 10` Windows Desktop + native Win32 P/Invoke (`hid.dll`, `setupapi.dll`, `user32.dll`, `dwmapi.dll`).
- **3 Instant Themes:** **Obsidian Dark**, **Cyberpunk 2077**, and **GTA 6 · Vice** (inside `☰ Menu ▾`).
- **Multi-Layer Profiles:** Pre-loaded with 3 layers (*Productivity*, *Media & Audio*, *Code & Dev*), plus Add / Duplicate / Rename / Delete / Import / Export.
- **Live Animations & Visualizer:** Tactile keycap plunge + gradual knob return + toggleable dotted background & animations inside `☰ Menu ▾`.
- **Dual Modes:**
  1. **Direct USB HID Flash** (`0x1189:0x8890` CH57x VMacropad protocol).
  2. **Live Software Engine** (`WH_KEYBOARD_LL` + `SendInput`) for unlimited software layers, text snippets, app launches, and knob layer-cycling.

## Run
- Double-click `dist\3Key Macropad.exe`.
