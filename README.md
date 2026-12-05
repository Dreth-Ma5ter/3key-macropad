<p align="center">
  <img src="docs/icon.png" alt="3key macropad icon" width="84" />
</p>

<h1 align="center">3key macropad</h1>

<p align="center">
  Open-source Windows &amp; WebHID configuration software, HID flasher, &amp; live visualizer for <strong>3-Key + 1-Rotary-Knob USB-C mini macropads</strong> (<code>VID 0x1189 / PID 0x8890</code> · CH57x / <code>MINI_KB</code>).<br/>
  <sub>Built by Dreth · Clean open-source alternative to vendor mini-keyboard tools · Single-file <code>.exe</code> (~444 KB) · Zero external NuGet dependencies</sub>
</p>

<p align="center">
  <a href="https://dreth-ma5ter.github.io/3key-macropad/"><strong>🌐 Open Web Configurator (No Download · Chrome / Edge)</strong></a> &nbsp;·&nbsp;
  <a href="https://github.com/Dreth-Ma5ter/3key-macropad/releases/latest"><strong>⬇ Download Windows App (.exe)</strong></a>
</p>

<p align="center">
  <img src="docs/app-preview.png" alt="3key macropad UI preview" width="860" />
</p>

---

## Features

- **Zero External Dependencies:** Pure `.NET 10` WPF + native Win32 P/Invoke (`hid.dll`, `setupapi.dll`, `user32.dll`, `dwmapi.dll`). No Electron, no Chromium, no bloated installers.
- **7 Built-in Dark Themes** *(via `☰ Menu ▾`)*:
  - **Obsidian Dark**
  - **Cyberpunk 2077**
  - **GTA 6 · Vice**
  - **GTA V · Los Santos**
  - **Fallout · Pip-Boy**
  - **Fortnite · Storm**
  - **Red Dead Redemption**
- **Multi-Layer Key & Knob Profiles:** Pre-configured with **Productivity**, **Media & Audio**, and **Code & Dev** layers—plus **+ Layer**, **Duplicate**, **Rename**, **Delete**, and **Import / Export JSON**.
- **Interactive Diagram & Live Animations:** Real-time key plunge, glowing directional knob arcs (`Knob Left` / `Knob Press` / `Knob Right`), and gradual `0°` spring-back powered by Win32 Raw Input (`WM_INPUT`). Toggleable **Live Animations** and **Dotted Background** inside `☰ Menu ▾`.
- **Dual Modes:**
  1. **Direct USB HID Flash:** Writes shortcuts, media controls, and mouse/scroll actions directly to your `1189:8890` macropad's onboard flash memory.
  2. **Live Software Engine:** Optional host-side remapper (`WH_KEYBOARD_LL` + `SendInput`) for Text Snippets, App/URL Launches, and Layer Cycling via `F13`–`F18` triggers.

---

## Screenshots & Themes

| Cyberpunk 2077 · Media & Audio Layer | GTA 6 · Code & Dev Layer |
| :---: | :---: |
| <img src="docs/theme-cyberpunk.png" alt="Cyberpunk 2077 theme and Media layer" width="420" /> | <img src="docs/theme-gta6.png" alt="GTA 6 theme and Code & Dev layer" width="420" /> |

| Fallout · Pip-Boy | Red Dead Redemption |
| :---: | :---: |
| <img src="docs/theme-fallout.png" alt="Fallout Pip-Boy theme" width="420" /> | <img src="docs/theme-rdr.png" alt="Red Dead Redemption theme" width="420" /> |

---

## Quick Start Guide

### 1. Option A — Browser Version (No Download)
1. Open the [**Web Configurator**](https://dreth-ma5ter.github.io/3key-macropad/) in **Google Chrome** or **Microsoft Edge**.
2. Plug in your macropad via USB, click **Connect 1189:8890**, pick your device, edit keys/knob, and click **⚡ Flash to Macropad**. *(Shortcuts, Media, Mouse, No Key, LED modes, and JSON import/export all work directly from the browser via WebHID.)*

### 2. Option B — Windows Desktop App
1. Download **`3Key Macropad.exe`** from the [**Releases**](../../releases) page (or run `dist\3Key Macropad.exe`).
2. Requires the **.NET 10 Desktop Runtime** on Windows 10/11 (installed on most modern dev setups; if prompted, Windows will link directly to Microsoft's official runtime installer).
3. Plug in your 3-key + 1-knob macropad via USB—the header pill will show **`Connected · 1189:8890`**.

### 2. Program Keys & Knob
1. Choose a profile tab at the top (**L1 · Productivity**, **L2 · Media & Audio**, **L3 · Code & Dev**, or click **+ Layer**).
2. Click **K1**, **K2**, **K3**, **KNOB** (press), **Knob Left**, or **Knob Right** on the macropad diagram *(click the background anytime to deselect)*.
3. Pick an **Action Type** on the right panel:
   - **Shortcut:** Toggle modifiers (`Ctrl`, `Shift`, `Alt`, `Win`) and choose a key—or click **⏺ Record** and press any key combo.
   - **Media:** `PlayPause`, `VolumeUp`, `VolumeDown`, `VolumeMute`, `NextTrack`, `PrevTrack`, `Stop`.
   - **Mouse:** `ScrollUp`, `ScrollDown`, `LeftClick`, `RightClick`, `MiddleClick`, `MouseBack`, `MouseForward`.
   - **Text / Launch / Layer:** Host-handled actions for **Live Software Engine**.
4. Click **▶ Test Selected Action** (or scroll your mouse wheel directly over the knob on screen) to test before flashing.
5. Click the big **⚡ Flash to Macropad** button on the bottom-right to save your mappings to the hardware.

### 3. Hardware Layers & LED Notes (`1189:8890`)
- **Active Layer vs. All 3 Layers:** By default (`☰ Menu ▾ → Flash: Active Layer Only`), flashing writes the selected tab directly to hardware Layer 1—ideal for 3-key + 1-knob units without a physical layer button. If your PCB has a small side/back layer button, switch to **Flash: All 3 Layers** in `☰ Menu ▾`.
- **Pad LED Modes:** `1189:8890` firmware supports 3 hardware LED states: **Off (HW 0)**, **Follow Key (HW 1)**, and **Sequential Cycle (HW 2)**. Custom per-key RGB hex colors are not supported by the `1189:8890` microcontroller firmware.

---

## Supported Hardware & Device IDs

Designed as a clean, open-source Windows 10/11 replacement for bundled vendor utilities (`MINI KEYBOARD` / `MINI_KB`) on common 3-key + 1-knob macro keypads sold on Amazon, AliExpress, and Temu:

| Property | Value |
| :--- | :--- |
| **USB Vendor / Product ID** | `1189:8890` (`VID_1189&PID_8890`) |
| **Controller Family** | CH57x (`HID` protocol, 3 onboard layers) |
| **Supported Layout** | 3 Mechanical Keys (`K1`–`K3`) + 1 Clickable Rotary Encoder (`Knob Left`, `Knob Press`, `Knob Right`) |
| **Platform** | Windows 10 / 11 (`x64`, `.NET 10` Desktop Runtime) |

---

## Build From Source

```powershell
dotnet publish TriKeyStudio.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
```

Profiles and settings are automatically saved to `%AppData%\TriKeyStudio\profiles.json` (with a portable `profiles.json` fallback beside the executable if `%AppData%` is restricted).

---

## Contributors

- **reludy**
