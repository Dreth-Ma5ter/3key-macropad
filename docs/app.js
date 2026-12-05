(() => {
  "use strict";

  const STORAGE_KEY = "trikey_macropad_web_config_v1";
  const VENDOR_ID = 0x1189;
  const KNOWN_PIDS = new Set([0x8890, 0x8840, 0x8842, 0x8832]);

  // Exact CH57x slot map (0x0D = Knob Left, 0x0E = Knob Press, 0x0F = Knob Right)
  const INPUT_ORDER = ["Key1", "Key2", "Key3", "KnobCcw", "KnobPress", "KnobCw"];
  const INPUT_META = {
    Key1: { title: "Key 1 (Left)", slot: 0x01 },
    Key2: { title: "Key 2 (Center)", slot: 0x02 },
    Key3: { title: "Key 3 (Right)", slot: 0x03 },
    KnobCcw: { title: "Knob Left", slot: 0x0D },
    KnobPress: { title: "Knob Press", slot: 0x0E },
    KnobCw: { title: "Knob Right", slot: 0x0F }
  };

  const THEMES = {
    ObsidianDark: {
      name: "Obsidian Dark",
      vars: {
        "--bg-window": "#0C0E14", "--bg-surface": "#131720", "--bg-card": "#1A202C",
        "--bg-input": "#0F131B", "--bg-hover": "#232B3A", "--border-subtle": "#262E3E",
        "--border-strong": "#4F8CFF", "--text-primary": "#F1F5F9", "--text-secondary": "#94A3B8",
        "--text-muted": "#64748B", "--accent-primary": "#4F8CFF", "--accent-primary-text": "#FFFFFF",
        "--accent-secondary": "#38BDF8", "--accent-glow": "#6366F1", "--status-success": "#22C55E",
        "--status-danger": "#EF4444", "--pad-body": "#11151E", "--pad-bezel": "#2B3445",
        "--keycap-top": "#1E2533", "--keycap-edge": "#0B0E14", "--knob-rim": "#2A3242", "--knob-center": "#141923"
      }
    },
    Cyberpunk: {
      name: "Cyberpunk 2077",
      vars: {
        "--bg-window": "#08090E", "--bg-surface": "#10121C", "--bg-card": "#161927",
        "--bg-input": "#0C0E17", "--bg-hover": "#20253A", "--border-subtle": "#262B42",
        "--border-strong": "#FCEE0A", "--text-primary": "#F4F6FF", "--text-secondary": "#00F0FF",
        "--text-muted": "#7A84A8", "--accent-primary": "#FCEE0A", "--accent-primary-text": "#090A0F",
        "--accent-secondary": "#00F0FF", "--accent-glow": "#FF2A6D", "--status-success": "#00F0FF",
        "--status-danger": "#FF2A6D", "--pad-body": "#0E1019", "--pad-bezel": "#232942",
        "--keycap-top": "#191D2D", "--keycap-edge": "#0A0C14", "--knob-rim": "#252B42", "--knob-center": "#111420"
      }
    },
    Gta6: {
      name: "GTA 6 · Vice",
      vars: {
        "--bg-window": "#100A16", "--bg-surface": "#191024", "--bg-card": "#221630",
        "--bg-input": "#130C1C", "--bg-hover": "#2D1E3F", "--border-subtle": "#39244F",
        "--border-strong": "#FF4FD8", "--text-primary": "#FFF7FC", "--text-secondary": "#2DE2E6",
        "--text-muted": "#A58CB8", "--accent-primary": "#FF4FD8", "--accent-primary-text": "#110A16",
        "--accent-secondary": "#2DE2E6", "--accent-glow": "#FF9E5E", "--status-success": "#2DE2E6",
        "--status-danger": "#FF5470", "--pad-body": "#160E21", "--pad-bezel": "#3F2657",
        "--keycap-top": "#261836", "--keycap-edge": "#110A1A", "--knob-rim": "#3A2452", "--knob-center": "#1A1026"
      }
    },
    Fallout: {
      name: "Fallout · Pip-Boy",
      vars: {
        "--bg-window": "#060E08", "--bg-surface": "#0B180E", "--bg-card": "#102415",
        "--bg-input": "#08120A", "--bg-hover": "#183520", "--border-subtle": "#1F4729",
        "--border-strong": "#45FF79", "--text-primary": "#D8FFE2", "--text-secondary": "#FFD23F",
        "--text-muted": "#5EA370", "--accent-primary": "#45FF79", "--accent-primary-text": "#051108",
        "--accent-secondary": "#FFD23F", "--accent-glow": "#28C75A", "--status-success": "#45FF79",
        "--status-danger": "#FF5C5C", "--pad-body": "#09140C", "--pad-bezel": "#245230",
        "--keycap-top": "#122918", "--keycap-edge": "#060D08", "--knob-rim": "#1F4729", "--knob-center": "#0C1C10"
      }
    },
    Gta5: {
      name: "GTA V · Los Santos",
      vars: {
        "--bg-window": "#0B0E13", "--bg-surface": "#121720", "--bg-card": "#19202B",
        "--bg-input": "#0E1219", "--bg-hover": "#222C3B", "--border-subtle": "#293547",
        "--border-strong": "#4CD964", "--text-primary": "#F2F6FA", "--text-secondary": "#F5A623",
        "--text-muted": "#7F8EA3", "--accent-primary": "#4CD964", "--accent-primary-text": "#08120B",
        "--accent-secondary": "#F5A623", "--accent-glow": "#38B2AC", "--status-success": "#4CD964",
        "--status-danger": "#EF4444", "--pad-body": "#10151D", "--pad-bezel": "#2E3B4E",
        "--keycap-top": "#1C2430", "--keycap-edge": "#090C10", "--knob-rim": "#2B3748", "--knob-center": "#141A24"
      }
    },
    Fortnite: {
      name: "Fortnite · Storm",
      vars: {
        "--bg-window": "#0C0818", "--bg-surface": "#140E28", "--bg-card": "#1D1538",
        "--bg-input": "#100B20", "--bg-hover": "#291E4E", "--border-subtle": "#372869",
        "--border-strong": "#00D4FF", "--text-primary": "#F6F4FF", "--text-secondary": "#FFE600",
        "--text-muted": "#9888C7", "--accent-primary": "#00D4FF", "--accent-primary-text": "#08111E",
        "--accent-secondary": "#FFE600", "--accent-glow": "#B84DFF", "--status-success": "#00D4FF",
        "--status-danger": "#FF4A6E", "--pad-body": "#120C24", "--pad-bezel": "#402E78",
        "--keycap-top": "#211840", "--keycap-edge": "#0B0717", "--knob-rim": "#38286B", "--knob-center": "#16102B"
      }
    },
    RedDeadRedemption: {
      name: "Red Dead Redemption",
      vars: {
        "--bg-window": "#100A09", "--bg-surface": "#19100E", "--bg-card": "#241714",
        "--bg-input": "#130C0B", "--bg-hover": "#33201C", "--border-subtle": "#452A24",
        "--border-strong": "#E03131", "--text-primary": "#FAF3EB", "--text-secondary": "#E8C574",
        "--text-muted": "#A8877E", "--accent-primary": "#E03131", "--accent-primary-text": "#FFFFFF",
        "--accent-secondary": "#E8C574", "--accent-glow": "#B8251E", "--status-success": "#E8C574",
        "--status-danger": "#FF4D4D", "--pad-body": "#160E0D", "--pad-bezel": "#4D2E28",
        "--keycap-top": "#281916", "--keycap-edge": "#0D0706", "--knob-rim": "#452A24", "--knob-center": "#1B110F"
      }
    }
  };

  // Build USB HID key usage table matching KeyCodeCatalog.cs
  const KEYS = (() => {
    const arr = [];
    for (let i = 0; i < 26; i++) arr.push({ name: String.fromCharCode(65 + i), hid: 0x04 + i });
    for (let i = 1; i <= 9; i++) arr.push({ name: String(i), hid: 0x1E + i - 1 });
    arr.push({ name: "0", hid: 0x27 });
    for (let i = 1; i <= 24; i++) {
      arr.push({ name: `F${i}`, hid: i <= 12 ? 0x3A + i - 1 : 0x68 + i - 13 });
    }
    arr.push(
      { name: "Enter", hid: 0x28 },
      { name: "Esc", hid: 0x29 },
      { name: "Backspace", hid: 0x2A },
      { name: "Tab", hid: 0x2B },
      { name: "Space", hid: 0x2C },
      { name: "-", hid: 0x2D },
      { name: "=", hid: 0x2E },
      { name: "[", hid: 0x2F },
      { name: "]", hid: 0x30 },
      { name: "\\", hid: 0x31 },
      { name: ";", hid: 0x33 },
      { name: "'", hid: 0x34 },
      { name: "`", hid: 0x35 },
      { name: ",", hid: 0x36 },
      { name: ".", hid: 0x37 },
      { name: "/", hid: 0x38 },
      { name: "PrintScreen", hid: 0x46 },
      { name: "Insert", hid: 0x49 },
      { name: "Home", hid: 0x4A },
      { name: "PageUp", hid: 0x4B },
      { name: "Delete", hid: 0x4C },
      { name: "End", hid: 0x4D },
      { name: "PageDown", hid: 0x4E },
      { name: "Right", hid: 0x4F },
      { name: "Left", hid: 0x50 },
      { name: "Down", hid: 0x51 },
      { name: "Up", hid: 0x52 }
    );
    return arr;
  })();

  const KEY_BY_NAME = new Map(KEYS.map(k => [k.name.toLowerCase(), k]));

  const MEDIA_COMMANDS = [
    { id: "PlayPause", label: "Play / Pause", short: "Play/Pause", usage: 0x00CD },
    { id: "VolumeUp", label: "Volume Up", short: "Vol +", usage: 0x00E9 },
    { id: "VolumeDown", label: "Volume Down", short: "Vol -", usage: 0x00EA },
    { id: "VolumeMute", label: "Volume Mute", short: "Mute", usage: 0x00E2 },
    { id: "NextTrack", label: "Next Track", short: "Next", usage: 0x00B5 },
    { id: "PrevTrack", label: "Previous Track", short: "Prev", usage: 0x00B6 },
    { id: "Stop", label: "Stop Media", short: "Stop", usage: 0x00B7 }
  ];

  const MOUSE_COMMANDS = [
    { id: "ScrollUp", label: "Scroll Up", short: "Scroll ↑", btn: 0x00, scroll: 0x01 },
    { id: "ScrollDown", label: "Scroll Down", short: "Scroll ↓", btn: 0x00, scroll: 0xFF },
    { id: "LeftClick", label: "Left Click", short: "L-Click", btn: 0x01, scroll: 0x00 },
    { id: "RightClick", label: "Right Click", short: "R-Click", btn: 0x02, scroll: 0x00 },
    { id: "MiddleClick", label: "Middle Click", short: "M-Click", btn: 0x04, scroll: 0x00 },
    { id: "MouseBack", label: "Mouse Back", short: "Back", btn: 0x08, scroll: 0x00 },
    { id: "MouseForward", label: "Mouse Forward", short: "Forward", btn: 0x10, scroll: 0x00 }
  ];

  function emptyAction() {
    return {
      Kind: "Shortcut",
      Modifiers: [],
      KeyName: "C",
      MediaCommand: "PlayPause",
      MouseCommand: "ScrollUp",
      CustomLabel: ""
    };
  }

  function createDefaultConfig() {
    return {
      Theme: "ObsidianDark",
      ActiveLayerIndex: 0,
      AnimationsEnabled: true,
      DottedBackgroundEnabled: true,
      FlashAllLayers: false,
      Layers: [
        {
          Id: "l1",
          Name: "Productivity",
          LedMode: "Reactive",
          Bindings: {
            Key1: { Kind: "Shortcut", Modifiers: ["Ctrl"], KeyName: "C", MediaCommand: "PlayPause", MouseCommand: "ScrollUp", CustomLabel: "Copy" },
            Key2: { Kind: "Shortcut", Modifiers: ["Ctrl"], KeyName: "V", MediaCommand: "PlayPause", MouseCommand: "ScrollUp", CustomLabel: "Paste" },
            Key3: { Kind: "Shortcut", Modifiers: ["Ctrl"], KeyName: "Z", MediaCommand: "PlayPause", MouseCommand: "ScrollUp", CustomLabel: "Undo" },
            KnobCcw: { Kind: "Mouse", Modifiers: [], KeyName: "", MediaCommand: "VolumeDown", MouseCommand: "ScrollDown", CustomLabel: "" },
            KnobPress: { Kind: "Media", Modifiers: [], KeyName: "", MediaCommand: "VolumeMute", MouseCommand: "LeftClick", CustomLabel: "" },
            KnobCw: { Kind: "Mouse", Modifiers: [], KeyName: "", MediaCommand: "VolumeUp", MouseCommand: "ScrollUp", CustomLabel: "" }
          }
        },
        {
          Id: "l2",
          Name: "Media & Audio",
          LedMode: "Rainbow",
          Bindings: {
            Key1: { Kind: "Media", Modifiers: [], KeyName: "", MediaCommand: "PrevTrack", MouseCommand: "ScrollUp", CustomLabel: "" },
            Key2: { Kind: "Media", Modifiers: [], KeyName: "", MediaCommand: "PlayPause", MouseCommand: "ScrollUp", CustomLabel: "" },
            Key3: { Kind: "Media", Modifiers: [], KeyName: "", MediaCommand: "NextTrack", MouseCommand: "ScrollUp", CustomLabel: "" },
            KnobCcw: { Kind: "Media", Modifiers: [], KeyName: "", MediaCommand: "VolumeDown", MouseCommand: "ScrollDown", CustomLabel: "" },
            KnobPress: { Kind: "Media", Modifiers: [], KeyName: "", MediaCommand: "VolumeMute", MouseCommand: "MiddleClick", CustomLabel: "" },
            KnobCw: { Kind: "Media", Modifiers: [], KeyName: "", MediaCommand: "VolumeUp", MouseCommand: "ScrollUp", CustomLabel: "" }
          }
        },
        {
          Id: "l3",
          Name: "Code & Dev",
          LedMode: "Reactive",
          Bindings: {
            Key1: { Kind: "Shortcut", Modifiers: ["Ctrl"], KeyName: "/", MediaCommand: "PlayPause", MouseCommand: "ScrollUp", CustomLabel: "Comment" },
            Key2: { Kind: "Shortcut", Modifiers: ["Ctrl"], KeyName: "S", MediaCommand: "PlayPause", MouseCommand: "ScrollUp", CustomLabel: "Save" },
            Key3: { Kind: "Shortcut", Modifiers: ["Ctrl", "Shift"], KeyName: "P", MediaCommand: "PlayPause", MouseCommand: "ScrollUp", CustomLabel: "Palette" },
            KnobCcw: { Kind: "Shortcut", Modifiers: ["Ctrl"], KeyName: "-", MediaCommand: "VolumeDown", MouseCommand: "ScrollDown", CustomLabel: "Zoom -" },
            KnobPress: { Kind: "Shortcut", Modifiers: ["Ctrl"], KeyName: "0", MediaCommand: "VolumeMute", MouseCommand: "LeftClick", CustomLabel: "Reset" },
            KnobCw: { Kind: "Shortcut", Modifiers: ["Ctrl"], KeyName: "=", MediaCommand: "VolumeUp", MouseCommand: "ScrollUp", CustomLabel: "Zoom +" }
          }
        }
      ]
    };
  }

  function normalizeModifiers(mods) {
    if (Array.isArray(mods)) return mods.filter(Boolean);
    if (typeof mods === "string") {
      return mods.split(",").map(s => s.trim()).filter(s => s && s !== "None");
    }
    if (typeof mods === "number") {
      const out = [];
      if (mods & 1) out.push("Ctrl");
      if (mods & 2) out.push("Shift");
      if (mods & 4) out.push("Alt");
      if (mods & 8) out.push("Win");
      return out;
    }
    return [];
  }

  function normalizeKind(kind) {
    const map = { 0: "Shortcut", 1: "Media", 2: "Mouse", 3: "Disabled", 4: "Disabled", 5: "Disabled", 6: "Disabled" };
    if (typeof kind === "number") return map[kind] || "Shortcut";
    if (kind === "TextSnippet" || kind === "LaunchApp" || kind === "SwitchLayer") return "Disabled";
    if (["Shortcut", "Media", "Mouse", "Disabled"].includes(kind)) return kind;
    return "Shortcut";
  }

  function normalizeConfig(raw) {
    if (!raw || !Array.isArray(raw.Layers) || raw.Layers.length === 0) return createDefaultConfig();
    const themeKey = typeof raw.Theme === "number"
      ? (Object.keys(THEMES)[raw.Theme] || "ObsidianDark")
      : (THEMES[raw.Theme] ? raw.Theme : "ObsidianDark");

    const layers = raw.Layers.map((layer, idx) => {
      const bindings = {};
      for (const id of INPUT_ORDER) {
        const src = (layer.Bindings && layer.Bindings[id]) || emptyAction();
        bindings[id] = {
          Kind: normalizeKind(src.Kind),
          Modifiers: normalizeModifiers(src.Modifiers),
          KeyName: typeof src.KeyName === "string" ? src.KeyName : "",
          MediaCommand: src.MediaCommand || "PlayPause",
          MouseCommand: src.MouseCommand || "ScrollUp",
          CustomLabel: src.CustomLabel || ""
        };
      }
      let led = layer.LedMode;
      if (typeof led === "number") led = led === 0 ? "Off" : led === 4 ? "Rainbow" : "Reactive";
      if (!["Off", "Reactive", "Rainbow"].includes(led)) led = "Reactive";
      return {
        Id: layer.Id || `layer-${idx + 1}`,
        Name: layer.Name || `Layer ${idx + 1}`,
        LedMode: led,
        Bindings: bindings
      };
    });

    return {
      Theme: themeKey,
      ActiveLayerIndex: Math.max(0, Math.min(Number(raw.ActiveLayerIndex) || 0, layers.length - 1)),
      AnimationsEnabled: raw.AnimationsEnabled !== false,
      DottedBackgroundEnabled: raw.DottedBackgroundEnabled !== false,
      FlashAllLayers: Boolean(raw.FlashAllLayers),
      Layers: layers
    };
  }

  function loadConfig() {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      if (saved) return normalizeConfig(JSON.parse(saved));
    } catch {
      // Ignore invalid local storage
    }
    return createDefaultConfig();
  }

  // ── App State ──
  let config = loadConfig();
  let selectedInput = null;
  let isRecording = false;
  let hidDevice = null;
  let knobAngle = 0;
  let knobResetTimer = null;
  const flashTimers = new Map();

  // ── DOM Cache ──
  const $ = id => document.getElementById(id);
  const el = {
    btnHidPill: $("btnHidPill"),
    txtHidStatus: $("txtHidStatus"),
    btnMenu: $("btnMenu"),
    menuPopup: $("menuPopup"),
    themeMenuList: $("themeMenuList"),
    btnToggleFlashMode: $("btnToggleFlashMode"),
    txtFlashMode: $("txtFlashMode"),
    btnToggleAnimations: $("btnToggleAnimations"),
    chkAnimations: $("chkAnimations"),
    btnToggleDots: $("btnToggleDots"),
    chkDots: $("chkDots"),
    btnImportJson: $("btnImportJson"),
    btnExportJson: $("btnExportJson"),
    btnScanAllHid: $("btnScanAllHid"),
    fileImportJson: $("fileImportJson"),
    compatBanner: $("compatBanner"),
    compatMessage: $("compatMessage"),
    layerTabs: $("layerTabs"),
    btnAddLayer: $("btnAddLayer"),
    btnDupLayer: $("btnDupLayer"),
    btnRenameLayer: $("btnRenameLayer"),
    btnDeleteLayer: $("btnDeleteLayer"),
    stageBg: $("stageBg"),
    padDiagramWrap: $("padDiagramWrap"),
    padChassis: $("padChassis"),
    padUnderglow: $("padUnderglow"),
    ledBar: $("ledBar"),
    txtLayerBadge: $("txtLayerBadge"),
    txtActiveLayerTag: $("txtActiveLayerTag"),
    activityBadge: $("activityBadge"),
    txtActivityBadge: $("txtActivityBadge"),
    padLedStrip: $("padLedStrip"),
    knobWheelZone: $("knobWheelZone"),
    knobDialArm: $("knobDialArm"),
    arcKnobCcw: $("arcKnobCcw"),
    arcKnobCw: $("arcKnobCw"),
    glyphKnobCcw: $("glyphKnobCcw"),
    glyphKnobCw: $("glyphKnobCw"),
    panelNoSelection: $("panelNoSelection"),
    panelInspectorEditor: $("panelInspectorEditor"),
    txtSelectedInput: $("txtSelectedInput"),
    btnClearAction: $("btnClearAction"),
    panelShortcut: $("panelShortcut"),
    panelMedia: $("panelMedia"),
    panelMouse: $("panelMouse"),
    panelDisabled: $("panelDisabled"),
    cmbKeySelect: $("cmbKeySelect"),
    btnRecordKey: $("btnRecordKey"),
    cmbMediaSelect: $("cmbMediaSelect"),
    cmbMouseSelect: $("cmbMouseSelect"),
    txtCustomLabel: $("txtCustomLabel"),
    btnFlashPad: $("btnFlashPad"),
    txtPacketSummary: $("txtPacketSummary"),
    btnToggleLog: $("btnToggleLog"),
    packetLog: $("packetLog"),
    txtStatus: $("txtStatus"),
    renameModal: $("renameModal"),
    txtRenameLayer: $("txtRenameLayer"),
    btnCancelRename: $("btnCancelRename"),
    btnConfirmRename: $("btnConfirmRename")
  };

  function currentLayer() {
    return config.Layers[Math.max(0, Math.min(config.ActiveLayerIndex, config.Layers.length - 1))];
  }

  function saveConfig() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(config));
    } catch {
      // Storage disabled
    }
  }

  function setStatus(msg) {
    el.txtStatus.textContent = msg;
  }

  function appendLog(line) {
    const ts = new Date().toLocaleTimeString([], { hour12: false });
    const prev = el.packetLog.textContent ? el.packetLog.textContent + "\n" : "";
    const lines = (prev + `[${ts}] ${line}`).split("\n");
    el.packetLog.textContent = lines.slice(-60).join("\n");
    el.packetLog.scrollTop = el.packetLog.scrollHeight;
  }

  function formatActionLabel(action) {
    if (action.CustomLabel && action.CustomLabel.trim()) return action.CustomLabel.trim();
    switch (action.Kind) {
      case "Disabled":
        return "No Key";
      case "Media": {
        const m = MEDIA_COMMANDS.find(x => x.id === action.MediaCommand);
        return m ? m.short : action.MediaCommand;
      }
      case "Mouse": {
        const m = MOUSE_COMMANDS.find(x => x.id === action.MouseCommand);
        return m ? m.short : action.MouseCommand;
      }
      case "Shortcut": {
        const parts = [...(action.Modifiers || [])];
        if (action.KeyName && action.KeyName !== "(None)" && action.KeyName !== "None") {
          parts.push(action.KeyName);
        }
        return parts.length > 0 ? parts.join("+") : "No Key";
      }
      default:
        return "No Key";
    }
  }

  function formatActionSubLabel(action) {
    if (action.Kind === "Disabled") return "No Key";
    if (action.Kind === "Shortcut") {
      const hasKey = action.KeyName && action.KeyName !== "(None)" && action.KeyName !== "None";
      if (!hasKey && (!action.Modifiers || action.Modifiers.length === 0)) return "No Key";
      return "Shortcut";
    }
    return action.Kind;
  }

  // ── Themes & Visuals ──
  function applyTheme(themeKey) {
    const theme = THEMES[themeKey] || THEMES.ObsidianDark;
    const root = document.documentElement;
    for (const [k, v] of Object.entries(theme.vars)) {
      root.style.setProperty(k, v);
    }
    renderThemeMenu();
  }

  function renderThemeMenu() {
    el.themeMenuList.innerHTML = "";
    for (const [key, theme] of Object.entries(THEMES)) {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = `menu-item${config.Theme === key ? " active" : ""}`;
      btn.innerHTML = `<span>${theme.name}</span><span class="menu-item-check">${config.Theme === key ? "✓" : ""}</span>`;
      btn.addEventListener("click", () => {
        config.Theme = key;
        saveConfig();
        applyTheme(key);
        setStatus(`Theme set to ${theme.name}`);
      });
      el.themeMenuList.appendChild(btn);
    }
  }

  function populatePickers() {
    el.cmbKeySelect.innerHTML = "";
    const noneOpt = document.createElement("option");
    noneOpt.value = "";
    noneOpt.textContent = "(None)";
    el.cmbKeySelect.appendChild(noneOpt);
    for (const k of KEYS) {
      const opt = document.createElement("option");
      opt.value = k.name;
      opt.textContent = k.name;
      el.cmbKeySelect.appendChild(opt);
    }

    el.cmbMediaSelect.innerHTML = "";
    for (const m of MEDIA_COMMANDS) {
      const opt = document.createElement("option");
      opt.value = m.id;
      opt.textContent = m.label;
      el.cmbMediaSelect.appendChild(opt);
    }

    el.cmbMouseSelect.innerHTML = "";
    for (const m of MOUSE_COMMANDS) {
      const opt = document.createElement("option");
      opt.value = m.id;
      opt.textContent = m.label;
      el.cmbMouseSelect.appendChild(opt);
    }
  }

  function renderLayers() {
    el.layerTabs.innerHTML = "";
    config.Layers.forEach((layer, idx) => {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = `layer-tab${idx === config.ActiveLayerIndex ? " active" : ""}`;
      btn.textContent = `L${idx + 1} · ${layer.Name}`;
      btn.addEventListener("click", () => {
        config.ActiveLayerIndex = idx;
        saveConfig();
        renderAll();
      });
      el.layerTabs.appendChild(btn);
    });
    el.btnDeleteLayer.disabled = config.Layers.length <= 1;
  }

  function renderPad() {
    const layer = currentLayer();
    el.txtLayerBadge.textContent = `LAYER ${config.ActiveLayerIndex + 1} / ${config.Layers.length}`;
    el.txtActiveLayerTag.textContent = layer.Name;

    for (const id of INPUT_ORDER) {
      const action = layer.Bindings[id];
      const lbl = $(`lbl${id}`);
      if (lbl) lbl.textContent = formatActionLabel(action);
    }

    document.querySelectorAll("[data-input]").forEach(node => {
      node.classList.toggle("selected", node.dataset.input === selectedInput);
    });

    // LED mode
    document.querySelectorAll(".led-pill").forEach(btn => {
      btn.classList.toggle("active", btn.dataset.led === layer.LedMode);
    });
    const acrylic = el.padChassis.querySelector(".acrylic-chassis");
    el.padLedStrip.classList.remove("off", "rainbow");
    el.padUnderglow.classList.remove("off");
    if (acrylic) acrylic.classList.remove("led-off");
    if (layer.LedMode === "Off") {
      el.padLedStrip.classList.add("off");
      el.padUnderglow.classList.add("off");
      if (acrylic) acrylic.classList.add("led-off");
    } else if (layer.LedMode === "Rainbow") {
      el.padLedStrip.classList.add("rainbow");
    }
  }

  function renderInspector() {
    if (!selectedInput) {
      el.panelNoSelection.hidden = false;
      el.panelInspectorEditor.hidden = true;
      return;
    }

    el.panelNoSelection.hidden = true;
    el.panelInspectorEditor.hidden = false;

    const layer = currentLayer();
    const action = layer.Bindings[selectedInput];
    el.txtSelectedInput.textContent = INPUT_META[selectedInput].title;

    document.querySelectorAll(".type-pill").forEach(btn => {
      btn.classList.toggle("active", btn.dataset.kind === action.Kind);
    });

    el.panelShortcut.hidden = action.Kind !== "Shortcut";
    el.panelMedia.hidden = action.Kind !== "Media";
    el.panelMouse.hidden = action.Kind !== "Mouse";
    el.panelDisabled.hidden = action.Kind !== "Disabled";

    document.querySelectorAll(".mod-pill").forEach(btn => {
      btn.classList.toggle("active", (action.Modifiers || []).includes(btn.dataset.mod));
    });

    el.cmbKeySelect.value = action.KeyName || "";
    el.cmbMediaSelect.value = action.MediaCommand || "PlayPause";
    el.cmbMouseSelect.value = action.MouseCommand || "ScrollUp";
    el.txtCustomLabel.value = action.CustomLabel || "";
  }

  function renderMenuPreferences() {
    el.txtFlashMode.textContent = config.FlashAllLayers ? "Flash: All 3 Layers" : "Flash: Active Layer Only";
    el.chkAnimations.textContent = config.AnimationsEnabled ? "✓" : "";
    el.chkDots.textContent = config.DottedBackgroundEnabled ? "✓" : "";
    el.stageBg.classList.toggle("dotted", config.DottedBackgroundEnabled);
  }

  function renderAll() {
    renderLayers();
    renderPad();
    renderInspector();
    renderMenuPreferences();
  }

  // ── Animations ──
  function animateInput(inputId) {
    if (!config.AnimationsEnabled) return;

    const badgeText = {
      Key1: "K1 · Press", Key2: "K2 · Press", Key3: "K3 · Press",
      KnobCcw: "⟲ CCW", KnobPress: "KNOB · Click", KnobCw: "⟳ CW"
    }[inputId] || inputId;
    el.txtActivityBadge.textContent = badgeText;
    el.activityBadge.classList.add("visible");
    clearTimeout(flashTimers.get("activity"));
    flashTimers.set("activity", setTimeout(() => el.activityBadge.classList.remove("visible"), 750));

    const target = document.querySelector(`[data-input="${inputId}"]`);
    if (target) {
      const cls = inputId === "KnobCcw" || inputId === "KnobCw" ? "flash" : "pressed";
      target.classList.add(cls);
      clearTimeout(flashTimers.get(inputId));
      flashTimers.set(inputId, setTimeout(() => target.classList.remove(cls), 180));
    }

    if (inputId === "KnobCcw" || inputId === "KnobCw") {
      const delta = inputId === "KnobCw" ? 28 : -28;
      knobAngle = Math.max(-72, Math.min(72, knobAngle + delta));
      el.knobDialArm.style.transition = "transform 85ms ease-out";
      el.knobDialArm.style.transform = `rotate(${knobAngle}deg)`;

      const arc = inputId === "KnobCw" ? el.arcKnobCw : el.arcKnobCcw;
      const glyph = inputId === "KnobCw" ? el.glyphKnobCw : el.glyphKnobCcw;
      arc.classList.add("flash");
      glyph.classList.add("flash");
      clearTimeout(flashTimers.get(`arc_${inputId}`));
      flashTimers.set(`arc_${inputId}`, setTimeout(() => {
        arc.classList.remove("flash");
        glyph.classList.remove("flash");
      }, 280));

      clearTimeout(knobResetTimer);
      knobResetTimer = setTimeout(() => {
        knobAngle = 0;
        el.knobDialArm.style.transition = "transform 1050ms cubic-bezier(0.22, 1, 0.36, 1)";
        el.knobDialArm.style.transform = "rotate(0deg)";
      }, 220);
    }
  }

  // ── WebHID Protocol (CH57x 1189:8890) ──
  function isVendorConfigCollection(col) {
    return col && col.usagePage >= 0xFF00;
  }

  function scoreHidDevice(dev) {
    let score = 0;
    if (dev.vendorId === VENDOR_ID) score += 20;
    if (KNOWN_PIDS.has(dev.productId)) score += 10;
    const cols = dev.collections || [];
    if (cols.some(isVendorConfigCollection)) score += 50;
    const has64Out = cols.some(c =>
      (c.outputReports || []).some(r => r.reportId === 3 || getReportByteLength(r) >= 64)
    );
    const has64Feat = cols.some(c =>
      (c.featureReports || []).some(r => r.reportId === 3 || getReportByteLength(r) >= 64)
    );
    if (has64Out) score += 15;
    if (has64Feat) score += 5;
    return score;
  }

  function getReportByteLength(report) {
    if (!report || !Array.isArray(report.items) || report.items.length === 0) return 64;
    let totalBits = 0;
    for (const item of report.items) {
      totalBits += (item.reportSize || 0) * (item.reportCount || 0);
    }
    return Math.max(64, Math.ceil(totalBits / 8));
  }

  function resolveReportTarget(dev) {
    const cols = dev.collections || [];
    const orderedCols = [
      ...cols.filter(isVendorConfigCollection),
      ...cols.filter(c => !isVendorConfigCollection(c))
    ];

    for (const col of orderedCols) {
      const out3 = (col.outputReports || []).find(r => r.reportId === 3);
      if (out3) return { kind: "output", reportId: 3, length: getReportByteLength(out3) };
      const outAny = (col.outputReports || []).find(r => getReportByteLength(r) >= 64);
      if (outAny) return { kind: "output", reportId: outAny.reportId ?? 0, length: getReportByteLength(outAny) };
    }

    for (const col of orderedCols) {
      const feat3 = (col.featureReports || []).find(r => r.reportId === 3);
      if (feat3) return { kind: "feature", reportId: 3, length: getReportByteLength(feat3) };
      const featAny = (col.featureReports || []).find(r => getReportByteLength(r) >= 64);
      if (featAny) return { kind: "feature", reportId: featAny.reportId ?? 0, length: getReportByteLength(featAny) };
    }

    return { kind: "output", reportId: 0x03, length: 64 };
  }

  function updateConnectionUi() {
    const connected = Boolean(hidDevice && hidDevice.opened);
    el.btnHidPill.classList.toggle("connected", connected);
    if (connected) {
      const vid = hidDevice.vendorId.toString(16).toUpperCase().padStart(4, "0");
      const pid = hidDevice.productId.toString(16).toUpperCase().padStart(4, "0");
      el.txtHidStatus.textContent = `Connected · ${vid}:${pid}`;
    } else {
      el.txtHidStatus.textContent = "Connect 1189:8890";
    }
  }

  async function openSelectedDevice(dev) {
    if (!dev) return false;
    if (hidDevice && hidDevice !== dev && hidDevice.opened) {
      try { await hidDevice.close(); } catch {}
    }
    hidDevice = dev;
    if (!hidDevice.opened) {
      await hidDevice.open();
    }
    hidDevice.oninputreport = evt => {
      if (!evt || !evt.data) return;
      const bytes = Array.from(new Uint8Array(evt.data.buffer, evt.data.byteOffset, Math.min(8, evt.data.byteLength)))
        .map(b => b.toString(16).padStart(2, "0")).join(" ");
      appendLog(`IN r${evt.reportId}: ${bytes}`);
    };
    const colsInfo = (hidDevice.collections || []).map(c =>
      `UP=0x${c.usagePage.toString(16)} U=0x${c.usage.toString(16)} out=${(c.outputReports || []).length} feat=${(c.featureReports || []).length}`
    ).join(" | ");
    appendLog(`Opened "${hidDevice.productName || "USB HID"}" [${colsInfo}]`);
    updateConnectionUi();
    setStatus(`Connected to ${hidDevice.productName || "macropad"} via WebHID.`);
    return true;
  }

  async function connectWebHid(scanAll = false) {
    if (!("hid" in navigator)) {
      setStatus("WebHID is not supported in this browser. Open in Chrome or Edge over HTTPS.");
      return false;
    }
    try {
      const filters = scanAll ? [] : [{ vendorId: VENDOR_ID }];
      const picked = await navigator.hid.requestDevice({ filters });
      if (!picked || picked.length === 0) {
        setStatus("Device selection cancelled.");
        return false;
      }
      // Prefer the vendor config interface (UsagePage >= 0xFF00) if multiple collections are returned
      const sorted = [...picked].sort((a, b) => scoreHidDevice(b) - scoreHidDevice(a));
      return await openSelectedDevice(sorted[0]);
    } catch (err) {
      appendLog(`Connect error: ${err.message || err}`);
      setStatus(`WebHID connect failed: ${err.message || err}`);
      return false;
    }
  }

  function toHidModMask(modifiers) {
    let mask = 0;
    const set = new Set(modifiers || []);
    if (set.has("Ctrl")) mask |= 0x01;
    if (set.has("Shift")) mask |= 0x02;
    if (set.has("Alt")) mask |= 0x04;
    if (set.has("Win")) mask |= 0x08;
    return mask;
  }

  function buildPayload(...bytes) {
    const buf = new Uint8Array(64);
    for (let i = 0; i < Math.min(bytes.length, 64); i++) buf[i] = bytes[i] & 0xFF;
    return buf;
  }

  function buildSlotPayloads(slot, action) {
    switch (action.Kind) {
      case "Shortcut": {
        const mod = toHidModMask(action.Modifiers);
        const def = action.KeyName ? KEY_BY_NAME.get(action.KeyName.toLowerCase()) : null;
        const code = def ? def.hid : 0x00;
        return [
          buildPayload(slot, 0x01, 0x01, 0x00, mod, 0x00),
          buildPayload(slot, 0x01, 0x01, 0x01, mod, code)
        ];
      }
      case "Media": {
        const m = MEDIA_COMMANDS.find(x => x.id === action.MediaCommand) || MEDIA_COMMANDS[0];
        return [
          buildPayload(slot, 0x02, m.usage & 0xFF, (m.usage >> 8) & 0xFF)
        ];
      }
      case "Mouse": {
        const m = MOUSE_COMMANDS.find(x => x.id === action.MouseCommand) || MOUSE_COMMANDS[0];
        return [
          buildPayload(slot, 0x03, m.btn, 0x00, 0x00, m.scroll, 0x00)
        ];
      }
      default:
        // Disabled / No Key
        return [
          buildPayload(slot, 0x01, 0x01, 0x00, 0x00, 0x00),
          buildPayload(slot, 0x01, 0x01, 0x01, 0x00, 0x00)
        ];
    }
  }

  function mapLedIndex(mode) {
    if (mode === "Off") return 0x00;
    if (mode === "Rainbow") return 0x02;
    return 0x01;
  }

  function buildCh57xPayloads() {
    const targetLayers = config.FlashAllLayers
      ? config.Layers.slice(0, 3)
      : [currentLayer()];

    const packets = [];
    targetLayers.forEach((layer, idx) => {
      const hwLayer = idx + 1;
      packets.push(buildPayload(0xA1, hwLayer));
      for (const id of INPUT_ORDER) {
        packets.push(...buildSlotPayloads(INPUT_META[id].slot, layer.Bindings[id]));
      }
      packets.push(buildPayload(0xAA, 0xAA));
    });

    const ledMode = mapLedIndex(targetLayers[0].LedMode);
    packets.push(buildPayload(0xA1, 0x01));
    packets.push(buildPayload(0xB0, 0x08, ledMode));
    packets.push(buildPayload(0xAA, 0xAA));
    return { packets, layerCount: targetLayers.length };
  }

  async function sendSinglePayload(dev, target, payload64) {
    let data = payload64;
    let reportId = target.reportId;

    if (reportId === 0) {
      // Unnumbered report fallback: prepend 0x03 command ID
      const full = new Uint8Array(Math.max(65, target.length));
      full[0] = 0x03;
      full.set(payload64.subarray(0, full.length - 1), 1);
      data = full;
    } else if (target.length !== payload64.length) {
      data = new Uint8Array(target.length);
      data.set(payload64.subarray(0, target.length));
    }

    if (target.kind === "feature") {
      await dev.sendFeatureReport(reportId, data);
    } else {
      try {
        await dev.sendReport(reportId, data);
      } catch (err) {
        // Fallback to feature report if output report fails
        await dev.sendFeatureReport(reportId, data);
      }
    }
  }

  const sleep = ms => new Promise(res => setTimeout(res, ms));

  async function flashToMacropad() {
    if (!("hid" in navigator)) {
      setStatus("WebHID unavailable here — open in Chrome or Edge over HTTPS.");
      return;
    }
    if (!hidDevice || !hidDevice.opened) {
      const ok = await connectWebHid(false);
      if (!ok) return;
    }

    const { packets, layerCount } = buildCh57xPayloads();
    const target = resolveReportTarget(hidDevice);

    el.btnFlashPad.disabled = true;
    el.btnFlashPad.textContent = "⏳ Flashing…";
    el.txtPacketSummary.textContent = `Flashing ${packets.length} packets…`;
    appendLog(`Starting flash (${layerCount} layer(s), ${packets.length} packets, r${target.reportId} ${target.kind})`);

    try {
      for (let i = 0; i < packets.length; i++) {
        const pkt = packets[i];
        await sendSinglePayload(hidDevice, target, pkt);
        const hex = Array.from(pkt.slice(0, 8)).map(b => b.toString(16).padStart(2, "0").toUpperCase()).join(" ");
        appendLog(`[${String(i + 1).padStart(2, "0")}] 03 ${hex}`);
        await sleep(pkt[0] === 0xAA ? 30 : 8);
      }
      el.txtPacketSummary.textContent = `Flashed ${layerCount} layer(s) (${packets.length} packets)`;
      setStatus(`Flashed ${layerCount} layer(s) to ${hidDevice.productName || "macropad"} successfully!`);
    } catch (err) {
      appendLog(`Flash error: ${err.message || err}`);
      el.txtPacketSummary.textContent = "Flash failed — check HID Log";
      setStatus(`Flash failed: ${err.message || err}. If Chrome picked Keyboard/Mouse instead of Vendor 0xFF00, reconnect and pick the other 1189:8890 entry.`);
    } finally {
      el.btnFlashPad.disabled = false;
      el.btnFlashPad.textContent = "⚡ Flash to Macropad";
    }
  }

  // ── Key Recording ──
  function browserKeyToCatalogName(e) {
    if (/^[a-zA-Z]$/.test(e.key)) return e.key.toUpperCase();
    if (/^[0-9]$/.test(e.key)) return e.key;
    if (/^F([1-9]|1[0-9]|2[0-4])$/.test(e.key)) return e.key;
    const direct = {
      Enter: "Enter", Escape: "Esc", Backspace: "Backspace", Tab: "Tab", " ": "Space",
      "-": "-", "_": "-", "=": "=", "+": "=", "[": "[", "{": "[", "]": "]", "}": "]",
      "\\": "\\", "|": "\\", ";": ";", ":": ";", "'": "'", "\"": "'", "`": "`", "~": "`",
      ",": ",", "<": ",", ".": ".", ">": ".", "/": "/", "?": "/",
      PrintScreen: "PrintScreen", Insert: "Insert", Home: "Home", PageUp: "PageUp",
      Delete: "Delete", End: "End", PageDown: "PageDown",
      ArrowRight: "Right", ArrowLeft: "Left", ArrowDown: "Down", ArrowUp: "Up"
    };
    return direct[e.key] || null;
  }

  // ── Event Wiring ──
  function wireEvents() {
    el.btnHidPill.addEventListener("click", () => connectWebHid(false));
    el.btnScanAllHid.addEventListener("click", () => {
      el.menuPopup.hidden = true;
      connectWebHid(true);
    });

    el.btnMenu.addEventListener("click", e => {
      e.stopPropagation();
      const willShow = el.menuPopup.hidden;
      el.menuPopup.hidden = !willShow;
      el.btnMenu.setAttribute("aria-expanded", String(willShow));
    });

    document.addEventListener("click", e => {
      if (!el.menuPopup.hidden && !el.menuPopup.contains(e.target) && e.target !== el.btnMenu) {
        el.menuPopup.hidden = true;
        el.btnMenu.setAttribute("aria-expanded", "false");
      }
    });

    el.btnToggleFlashMode.addEventListener("click", () => {
      config.FlashAllLayers = !config.FlashAllLayers;
      saveConfig();
      renderMenuPreferences();
      setStatus(config.FlashAllLayers ? "Will flash up to 3 layers to hardware." : "Will flash active layer directly to Layer 1.");
    });

    el.btnToggleAnimations.addEventListener("click", () => {
      config.AnimationsEnabled = !config.AnimationsEnabled;
      saveConfig();
      renderMenuPreferences();
    });

    el.btnToggleDots.addEventListener("click", () => {
      config.DottedBackgroundEnabled = !config.DottedBackgroundEnabled;
      saveConfig();
      renderMenuPreferences();
    });

    // Layer management
    el.btnAddLayer.addEventListener("click", () => {
      const num = config.Layers.length + 1;
      const layer = createDefaultConfig().Layers[0];
      layer.Id = `layer-${Date.now()}`;
      layer.Name = `Layer ${num}`;
      config.Layers.push(layer);
      config.ActiveLayerIndex = config.Layers.length - 1;
      saveConfig();
      renderAll();
    });

    el.btnDupLayer.addEventListener("click", () => {
      const clone = JSON.parse(JSON.stringify(currentLayer()));
      clone.Id = `layer-${Date.now()}`;
      clone.Name = `${clone.Name} Copy`;
      config.Layers.push(clone);
      config.ActiveLayerIndex = config.Layers.length - 1;
      saveConfig();
      renderAll();
    });

    el.btnRenameLayer.addEventListener("click", () => {
      el.txtRenameLayer.value = currentLayer().Name;
      el.renameModal.hidden = false;
      el.txtRenameLayer.focus();
      el.txtRenameLayer.select();
    });

    el.btnCancelRename.addEventListener("click", () => { el.renameModal.hidden = true; });
    el.btnConfirmRename.addEventListener("click", () => {
      const val = el.txtRenameLayer.value.trim();
      if (val) {
        currentLayer().Name = val;
        saveConfig();
        renderAll();
      }
      el.renameModal.hidden = true;
    });
    el.txtRenameLayer.addEventListener("keydown", e => {
      if (e.key === "Enter") el.btnConfirmRename.click();
      if (e.key === "Escape") el.renameModal.hidden = true;
    });

    el.btnDeleteLayer.addEventListener("click", () => {
      if (config.Layers.length <= 1) return;
      config.Layers.splice(config.ActiveLayerIndex, 1);
      config.ActiveLayerIndex = Math.max(0, Math.min(config.ActiveLayerIndex, config.Layers.length - 1));
      saveConfig();
      renderAll();
    });

    // Diagram clicks + background deselect
    el.stageBg.addEventListener("click", e => {
      if (e.target.closest("[data-input], #ledBar, .acrylic-chassis")) return;
      selectedInput = null;
      isRecording = false;
      el.btnRecordKey.classList.remove("recording");
      el.btnRecordKey.textContent = "⏺ Record";
      renderPad();
      renderInspector();
    });

    document.querySelectorAll("[data-input]").forEach(node => {
      node.addEventListener("click", e => {
        e.stopPropagation();
        selectedInput = node.dataset.input;
        isRecording = false;
        el.btnRecordKey.classList.remove("recording");
        el.btnRecordKey.textContent = "⏺ Record";
        renderPad();
        renderInspector();
        animateInput(selectedInput);
      });
    });

    el.knobWheelZone.addEventListener("wheel", e => {
      e.preventDefault();
      animateInput(e.deltaY < 0 ? "KnobCw" : "KnobCcw");
    }, { passive: false });

    // LED pills
    document.querySelectorAll(".led-pill").forEach(btn => {
      btn.addEventListener("click", () => {
        currentLayer().LedMode = btn.dataset.led;
        saveConfig();
        renderPad();
      });
    });

    // Inspector actions
    document.querySelectorAll(".type-pill").forEach(btn => {
      btn.addEventListener("click", () => {
        if (!selectedInput) return;
        currentLayer().Bindings[selectedInput].Kind = btn.dataset.kind;
        saveConfig();
        renderPad();
        renderInspector();
      });
    });

    document.querySelectorAll(".mod-pill").forEach(btn => {
      btn.addEventListener("click", () => {
        if (!selectedInput) return;
        const action = currentLayer().Bindings[selectedInput];
        const mod = btn.dataset.mod;
        const set = new Set(action.Modifiers || []);
        if (set.has(mod)) set.delete(mod);
        else set.add(mod);
        action.Modifiers = ["Ctrl", "Shift", "Alt", "Win"].filter(m => set.has(m));
        saveConfig();
        renderPad();
        renderInspector();
      });
    });

    el.cmbKeySelect.addEventListener("change", () => {
      if (!selectedInput) return;
      currentLayer().Bindings[selectedInput].KeyName = el.cmbKeySelect.value;
      saveConfig();
      renderPad();
    });

    el.cmbMediaSelect.addEventListener("change", () => {
      if (!selectedInput) return;
      currentLayer().Bindings[selectedInput].MediaCommand = el.cmbMediaSelect.value;
      saveConfig();
      renderPad();
    });

    el.cmbMouseSelect.addEventListener("change", () => {
      if (!selectedInput) return;
      currentLayer().Bindings[selectedInput].MouseCommand = el.cmbMouseSelect.value;
      saveConfig();
      renderPad();
    });

    el.txtCustomLabel.addEventListener("input", () => {
      if (!selectedInput) return;
      currentLayer().Bindings[selectedInput].CustomLabel = el.txtCustomLabel.value;
      saveConfig();
      renderPad();
    });

    el.btnClearAction.addEventListener("click", () => {
      if (!selectedInput) return;
      const a = currentLayer().Bindings[selectedInput];
      a.Kind = "Disabled";
      a.Modifiers = [];
      a.KeyName = "";
      a.CustomLabel = "";
      saveConfig();
      renderPad();
      renderInspector();
    });

    el.btnRecordKey.addEventListener("click", () => {
      if (!selectedInput) return;
      isRecording = !isRecording;
      el.btnRecordKey.classList.toggle("recording", isRecording);
      el.btnRecordKey.textContent = isRecording ? "Press Key…" : "⏺ Record";
      if (isRecording) setStatus("Press any modifier + key combination now…");
    });

    window.addEventListener("keydown", e => {
      if (!isRecording || !selectedInput) return;
      if (["Control", "Shift", "Alt", "Meta"].includes(e.key)) return;
      const mapped = browserKeyToCatalogName(e);
      if (!mapped) return;
      e.preventDefault();
      const mods = [];
      if (e.ctrlKey) mods.push("Ctrl");
      if (e.shiftKey) mods.push("Shift");
      if (e.altKey) mods.push("Alt");
      if (e.metaKey) mods.push("Win");
      const a = currentLayer().Bindings[selectedInput];
      a.Kind = "Shortcut";
      a.Modifiers = mods;
      a.KeyName = mapped;
      isRecording = false;
      el.btnRecordKey.classList.remove("recording");
      el.btnRecordKey.textContent = "⏺ Record";
      saveConfig();
      renderPad();
      renderInspector();
      setStatus(`Recorded ${formatActionLabel(a)}`);
    });

    el.btnFlashPad.addEventListener("click", flashToMacropad);
    el.btnToggleLog.addEventListener("click", () => {
      el.packetLog.hidden = !el.packetLog.hidden;
    });

    // Import / Export JSON
    el.btnExportJson.addEventListener("click", () => {
      el.menuPopup.hidden = true;
      const blob = new Blob([JSON.stringify(config, null, 2)], { type: "application/json" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = "profiles.json";
      a.click();
      URL.revokeObjectURL(url);
      setStatus("Exported profiles.json");
    });

    el.btnImportJson.addEventListener("click", () => {
      el.menuPopup.hidden = true;
      el.fileImportJson.click();
    });

    el.fileImportJson.addEventListener("change", async () => {
      const file = el.fileImportJson.files?.[0];
      el.fileImportJson.value = "";
      if (!file) return;
      try {
        const text = await file.text();
        config = normalizeConfig(JSON.parse(text));
        saveConfig();
        applyTheme(config.Theme);
        renderAll();
        setStatus(`Imported profiles from ${file.name}`);
      } catch (err) {
        setStatus(`Import failed: ${err.message || err}`);
      }
    });

    if ("hid" in navigator) {
      navigator.hid.addEventListener("disconnect", e => {
        if (hidDevice && e.device === hidDevice) {
          hidDevice = null;
          updateConnectionUi();
          setStatus("Macropad disconnected.");
        }
      });
    }
  }

  // ── Init ──
  async function init() {
    populatePickers();
    applyTheme(config.Theme);
    renderAll();
    wireEvents();

    if (!("hid" in navigator)) {
      el.compatBanner.hidden = false;
      el.compatMessage.textContent = location.protocol === "file:"
        ? "WebHID is disabled over file://. Open the hosted GitHub Pages app or a local server in Chrome / Edge."
        : "Your current browser does not support WebHID. Use Google Chrome or Microsoft Edge on desktop to flash directly from the browser.";
      setStatus("WebHID unavailable in this browser/protocol.");
    } else {
      try {
        const alreadyGranted = await navigator.hid.getDevices();
        const match = [...alreadyGranted]
          .filter(d => d.vendorId === VENDOR_ID)
          .sort((a, b) => scoreHidDevice(b) - scoreHidDevice(a))[0];
        if (match) await openSelectedDevice(match);
      } catch {
        // Ignore auto-open errors
      }
    }
    updateConnectionUi();
  }

  init();
})();
