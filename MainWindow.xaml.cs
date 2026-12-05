using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using TriKeyStudio.Models;
using TriKeyStudio.Services;

namespace TriKeyStudio;

public partial class MainWindow : Window
{
    private readonly AppConfig _config;
    private readonly HidMacropadService _hidService = new();
    private readonly LiveRemapService _liveEngine = new();
    private readonly RawInputMonitor _rawMonitor = new();
    private readonly DispatcherTimer _rgbTimer;
    private readonly DispatcherTimer _knobResetTimer;
    private readonly SolidColorBrush _rgbBrush = new(Color.FromRgb(0x4F, 0x8C, 0xFF));

    private MacropadInputId? _selectedInput = MacropadInputId.Key1;
    private HidDeviceInfo? _detectedMacropad;
    private bool _isLoadingUi;
    private bool _isRecordingShortcut;
    private double _rgbPhase;
    private MacropadInputId? _lastAnimatedInput;
    private long _lastAnimatedTick;

    public MainWindow()
    {
        _config = ConfigService.LoadOrCreateDefault();
        _isLoadingUi = true;
        InitializeComponent();
        _isLoadingUi = false;

        _rgbTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(50)
        };
        _rgbTimer.Tick += RgbTimer_Tick;

        PadRgbRim.BorderBrush = _rgbBrush;
        Key1LedBar.Background = _rgbBrush;
        Key2LedBar.Background = _rgbBrush;
        Key3LedBar.Background = _rgbBrush;
        Key1Flash.BorderBrush = _rgbBrush;
        Key2Flash.BorderBrush = _rgbBrush;
        Key3Flash.BorderBrush = _rgbBrush;

        _knobResetTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(550)
        };
        _knobResetTimer.Tick += KnobResetTimer_Tick;

        PopulateStaticPickers();
        SourceInitialized += (_, _) =>
        {
            ApplyCurrentTheme();
            _rawMonitor.Attach(
                this,
                getActiveLayer: () => CurrentLayer,
                getTriggers: () => _config.HostTriggers,
                getTargetVid: () => _config.VendorId,
                onInputAnimated: id => Dispatcher.BeginInvoke(() => AnimatePadInput(id)));
        };
        Closed += (_, _) =>
        {
            _rgbTimer.Stop();
            _knobResetTimer.Stop();
            _rawMonitor.Dispose();
            _liveEngine.Dispose();
        };

        ApplyCurrentTheme();
        RefreshAllUi();
        ScanHidDevices();

        // Keep passive input visualizer active so physical key/knob events animate on screen,
        // and enable full host remapping if LiveEngineEnabled is true.
        StartHookService(_config.LiveEngineEnabled);
    }

    private ProfileLayer CurrentLayer =>
        _config.Layers[Math.Clamp(_config.ActiveLayerIndex, 0, _config.Layers.Count - 1)];

    private void PopulateStaticPickers()
    {
        var keyNames = KeyCodeCatalog.AllKeys.Select(k => k.Name).ToList();
        CmbKeySelect.ItemsSource = new[] { "(None)" }.Concat(keyNames).ToList();
        CmbHostTrigger.ItemsSource = keyNames;
        CmbMediaSelect.ItemsSource = KeyCodeCatalog.MediaCommands;
        CmbMouseSelect.ItemsSource = KeyCodeCatalog.MouseCommands;
    }

    private void ApplyCurrentTheme()
    {
        ThemeService.ApplyTheme(_config.Theme, this);
        BtnThemeDark.IsChecked = _config.Theme == ThemeKind.ObsidianDark;
        BtnThemeCyberpunk.IsChecked = _config.Theme == ThemeKind.Cyberpunk;
        BtnThemeGta6.IsChecked = _config.Theme == ThemeKind.Gta6;
        BtnThemeGta5.IsChecked = _config.Theme == ThemeKind.Gta5;
        BtnThemeFallout.IsChecked = _config.Theme == ThemeKind.Fallout;
        BtnThemeFortnite.IsChecked = _config.Theme == ThemeKind.Fortnite;
        BtnThemeRdr.IsChecked = _config.Theme == ThemeKind.RedDeadRedemption;
        BtnToggleAnimations.IsChecked = _config.AnimationsEnabled;
        BtnToggleBackground.IsChecked = _config.DottedBackgroundEnabled;
        DottedBackdrop.Visibility = _config.DottedBackgroundEnabled ? Visibility.Visible : Visibility.Collapsed;
        BtnScopeActiveLayer.IsChecked = !_config.FlashAllLayers;
        BtnScopeAllLayers.IsChecked = _config.FlashAllLayers;
        UpdateSelectionHighlights();
        ApplyRgbFrame(_rgbPhase);
    }

    private void RefreshAllUi()
    {
        RebuildLayerTabs();
        RefreshPadVisuals();
        RefreshRgbControls();
        RefreshTargetLayerDropdown();
        RefreshInspector();
    }

    private void RebuildLayerTabs()
    {
        LayerTabsPanel.Children.Clear();
        for (int i = 0; i < _config.Layers.Count; i++)
        {
            int idx = i;
            var layer = _config.Layers[i];
            bool active = i == _config.ActiveLayerIndex;

            var btn = new ToggleButton
            {
                Content = $"L{i + 1} · {layer.Name}",
                IsChecked = active,
                Style = (Style)FindResource("PillToggle"),
                Margin = new Thickness(0, 0, 6, 0),
                Padding = new Thickness(12, 5, 12, 5)
            };
            btn.Click += (_, _) =>
            {
                _config.ActiveLayerIndex = idx;
                SaveConfig();
                RefreshAllUi();
            };
            LayerTabsPanel.Children.Add(btn);
        }

        BtnDeleteLayer.IsEnabled = _config.Layers.Count > 1;
    }

    private void RefreshPadVisuals()
    {
        var layer = CurrentLayer;
        TxtLayerBadge.Text = $"LAYER {_config.ActiveLayerIndex + 1} / {_config.Layers.Count}";
        TxtActiveLayerTitle.Text = layer.Name;

        TxtPadKey1.Text = layer.GetBinding(MacropadInputId.Key1).GetDisplayLabel();
        TxtPadKey2.Text = layer.GetBinding(MacropadInputId.Key2).GetDisplayLabel();
        TxtPadKey3.Text = layer.GetBinding(MacropadInputId.Key3).GetDisplayLabel();
        TxtPadKnobCcw.Text = layer.GetBinding(MacropadInputId.KnobCcw).GetDisplayLabel();
        TxtPadKnobPress.Text = layer.GetBinding(MacropadInputId.KnobPress).GetDisplayLabel();
        TxtPadKnobCw.Text = layer.GetBinding(MacropadInputId.KnobCw).GetDisplayLabel();

        UpdateSelectionHighlights();
        ApplyRgbFrame(0.0);
    }

    private void RefreshRgbControls()
    {
        _isLoadingUi = true;
        var layer = CurrentLayer;

        foreach (ComboBoxItem item in CmbLedMode.Items)
        {
            if (item.Tag?.ToString() == layer.LedMode.ToString())
            {
                CmbLedMode.SelectedItem = item;
                break;
            }
        }
        if (CmbLedMode.SelectedItem is null)
            CmbLedMode.SelectedIndex = 1; // Default to Follow Key (HW 1)

        _isLoadingUi = false;
        ApplyRgbFrame(0.0);
    }

    private void UpdateSelectionHighlights()
    {
        var accent = (Brush)FindResource("AccentPrimaryBrush");
        var subtle = (Brush)FindResource("BorderSubtleBrush");

        PadKey1Outer.BorderBrush = _selectedInput == MacropadInputId.Key1 ? accent : subtle;
        PadKey2Outer.BorderBrush = _selectedInput == MacropadInputId.Key2 ? accent : subtle;
        PadKey3Outer.BorderBrush = _selectedInput == MacropadInputId.Key3 ? accent : subtle;
        PadKnobPressOuter.BorderBrush = _selectedInput == MacropadInputId.KnobPress ? accent : subtle;
        PadKnobCcwOuter.BorderBrush = _selectedInput == MacropadInputId.KnobCcw ? accent : subtle;
        PadKnobCwOuter.BorderBrush = _selectedInput == MacropadInputId.KnobCw ? accent : subtle;
    }

    private void RefreshTargetLayerDropdown()
    {
        _isLoadingUi = true;
        var items = new List<ComboBoxItem>
        {
            new() { Content = "Cycle Next Layer", Tag = -1 }
        };
        for (int i = 0; i < _config.Layers.Count; i++)
        {
            items.Add(new ComboBoxItem { Content = $"Layer {i + 1}: {_config.Layers[i].Name}", Tag = i });
        }
        CmbTargetLayer.ItemsSource = items;
        _isLoadingUi = false;
    }

    private void RefreshInspector()
    {
        if (_selectedInput is not { } selectedId)
        {
            PanelNoSelection.Visibility = Visibility.Visible;
            PanelInspectorEditor.Visibility = Visibility.Collapsed;
            BtnTestAction.IsEnabled = false;
            return;
        }

        PanelNoSelection.Visibility = Visibility.Collapsed;
        PanelInspectorEditor.Visibility = Visibility.Visible;
        BtnTestAction.IsEnabled = true;

        _isLoadingUi = true;
        var action = CurrentLayer.GetBinding(selectedId);

        TxtSelectedInputTitle.Text = selectedId switch
        {
            MacropadInputId.Key1 => "Key 1 (Left)",
            MacropadInputId.Key2 => "Key 2 (Center)",
            MacropadInputId.Key3 => "Key 3 (Right)",
            MacropadInputId.KnobCcw => "Knob Left",
            MacropadInputId.KnobPress => "Knob Press",
            MacropadInputId.KnobCw => "Knob Right",
            _ => "Input"
        };

        TypeShortcut.IsChecked = action.Kind == ActionKind.Shortcut;
        TypeMedia.IsChecked = action.Kind == ActionKind.Media;
        TypeMouse.IsChecked = action.Kind == ActionKind.Mouse;
        TypeText.IsChecked = action.Kind == ActionKind.TextSnippet;
        TypeLaunch.IsChecked = action.Kind == ActionKind.LaunchApp;
        TypeLayer.IsChecked = action.Kind == ActionKind.SwitchLayer;
        TypeDisabled.IsChecked = action.Kind == ActionKind.Disabled;

        PanelShortcut.Visibility = action.Kind == ActionKind.Shortcut ? Visibility.Visible : Visibility.Collapsed;
        PanelMedia.Visibility = action.Kind == ActionKind.Media ? Visibility.Visible : Visibility.Collapsed;
        PanelMouse.Visibility = action.Kind == ActionKind.Mouse ? Visibility.Visible : Visibility.Collapsed;
        PanelText.Visibility = action.Kind == ActionKind.TextSnippet ? Visibility.Visible : Visibility.Collapsed;
        PanelLaunch.Visibility = action.Kind == ActionKind.LaunchApp ? Visibility.Visible : Visibility.Collapsed;
        PanelLayer.Visibility = action.Kind == ActionKind.SwitchLayer ? Visibility.Visible : Visibility.Collapsed;

        ModCtrl.IsChecked = action.Modifiers.HasFlag(KeyModifiers.Ctrl);
        ModShift.IsChecked = action.Modifiers.HasFlag(KeyModifiers.Shift);
        ModAlt.IsChecked = action.Modifiers.HasFlag(KeyModifiers.Alt);
        ModWin.IsChecked = action.Modifiers.HasFlag(KeyModifiers.Win);

        CmbKeySelect.SelectedItem = string.IsNullOrWhiteSpace(action.KeyName) ||
                                     string.Equals(action.KeyName, "(None)", StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(action.KeyName, "None", StringComparison.OrdinalIgnoreCase)
            ? "(None)"
            : KeyCodeCatalog.FindByName(action.KeyName)?.Name ?? "C";
        CmbMediaSelect.SelectedItem = action.MediaCommand;
        CmbMouseSelect.SelectedItem = action.MouseCommand;
        TxtSnippet.Text = action.TextPayload;
        TxtLaunchTarget.Text = action.LaunchTarget;
        TxtCustomLabel.Text = action.CustomLabel;

        foreach (ComboBoxItem item in CmbTargetLayer.Items)
        {
            if (item.Tag is int idx && idx == action.TargetLayerIndex)
            {
                CmbTargetLayer.SelectedItem = item;
                break;
            }
        }

        CmbHostTrigger.SelectedItem = _config.HostTriggers.GetTrigger(selectedId);
        _isLoadingUi = false;
    }

    private void SaveConfig() => ConfigService.Save(_config);

    // ────────────────────────── RGB CONTROL & LIVE LIGHTING ──────────────────────────

    private void RgbTimer_Tick(object? sender, EventArgs e)
    {
        var mode = CurrentLayer.LedMode;
        if (mode is HardwareLedMode.Breathing or HardwareLedMode.Rainbow)
        {
            _rgbPhase += 0.085;
            if (_rgbPhase > Math.PI * 200) _rgbPhase = 0;
            ApplyRgbFrame(_rgbPhase);
        }
        else
        {
            _rgbTimer.Stop();
        }
    }

    private void ApplyRgbFrame(double phase)
    {
        var layer = CurrentLayer;
        bool showUiGlow = layer.LedMode != HardwareLedMode.Off;
        bool needsTimer = showUiGlow && layer.LedMode is HardwareLedMode.Breathing or HardwareLedMode.Rainbow;

        if (needsTimer && !_rgbTimer.IsEnabled)
            _rgbTimer.Start();
        else if (!needsTimer && _rgbTimer.IsEnabled)
            _rgbTimer.Stop();

        Color themeAccent = ThemeService.GetPalette(_config.Theme).AccentPrimary;
        Color activeColor = themeAccent;
        double glowAlpha = 0.0;
        double rimAlpha = 0.08;

        if (showUiGlow)
        {
            if (layer.LedMode == HardwareLedMode.Rainbow)
            {
                double hue = (phase * 38.0) % 360.0;
                activeColor = HsvToColor(hue, 0.90, 1.0);
                glowAlpha = 0.72;
                rimAlpha = 0.88;
            }
            else
            {
                glowAlpha = 0.55;
                rimAlpha = 0.75;
            }
        }

        _rgbBrush.Color = activeColor;
        UnderglowInnerStop.Color = Color.FromArgb(0x99, activeColor.R, activeColor.G, activeColor.B);

        PadRgbUnderglow.BeginAnimation(OpacityProperty, null);
        PadRgbUnderglow.Opacity = glowAlpha;
        PadRgbRim.Opacity = rimAlpha;

        double keyBarAlpha = showUiGlow ? Math.Max(0.25, rimAlpha) : 0.0;
        Key1LedBar.Opacity = keyBarAlpha;
        Key2LedBar.Opacity = keyBarAlpha;
        Key3LedBar.Opacity = keyBarAlpha;
    }

    private void CmbLedMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || !IsLoaded) return;
        if (CmbLedMode.SelectedItem is ComboBoxItem item &&
            Enum.TryParse<HardwareLedMode>(item.Tag?.ToString(), out var mode))
        {
            CurrentLayer.LedMode = mode;
            SaveConfig();
            ApplyRgbFrame(_rgbPhase);

            if (_detectedMacropad is null)
                ScanHidDevices();

            if (_detectedMacropad is not null)
            {
                byte hwMode = HidMacropadService.MapLedModeIndex(mode);
                var (ok, msg) = _hidService.SendLedMode(_detectedMacropad, hwMode);
                SetStatus(ok ? $"Pad LED -> HW Mode {hwMode}" : msg);
            }
            else
            {
                SetStatus($"Pad LED mode set to {item.Content}");
            }
        }
    }

    private static Color HsvToColor(double h, double s, double v)
    {
        int hi = Convert.ToInt32(Math.Floor(h / 60)) % 6;
        double f = h / 60 - Math.Floor(h / 60);
        byte val = (byte)(v * 255);
        byte p = (byte)(v * (1 - s) * 255);
        byte q = (byte)(v * (1 - f * s) * 255);
        byte t = (byte)(v * (1 - (1 - f) * s) * 255);
        return hi switch
        {
            0 => Color.FromRgb(val, t, p),
            1 => Color.FromRgb(q, val, p),
            2 => Color.FromRgb(p, val, t),
            3 => Color.FromRgb(p, q, val),
            4 => Color.FromRgb(t, p, val),
            _ => Color.FromRgb(val, p, q)
        };
    }

    // ────────────────────────── LIVE PRESS & ROTATION ANIMATIONS ──────────────────────────

    private void AnimatePadInput(MacropadInputId id)
    {
        if (!_config.AnimationsEnabled) return;

        long now = Environment.TickCount64;
        if (_lastAnimatedInput == id && now - _lastAnimatedTick < 30)
            return;
        _lastAnimatedInput = id;
        _lastAnimatedTick = now;

        var easeOut = new QuadraticEase { EasingMode = EasingMode.EaseOut };

        switch (id)
        {
            case MacropadInputId.Key1:
                AnimateKeycap(Key1Scale, Key1Lift, Key1Flash, "KEY 1 PRESSED");
                break;
            case MacropadInputId.Key2:
                AnimateKeycap(Key2Scale, Key2Lift, Key2Flash, "KEY 2 PRESSED");
                break;
            case MacropadInputId.Key3:
                AnimateKeycap(Key3Scale, Key3Lift, Key3Flash, "KEY 3 PRESSED");
                break;
            case MacropadInputId.KnobPress:
                AnimateKnobPress();
                break;
            case MacropadInputId.KnobCcw:
                AnimateKnobRotation(isClockwise: false, easeOut);
                break;
            case MacropadInputId.KnobCw:
                AnimateKnobRotation(isClockwise: true, easeOut);
                break;
        }

        // Reactive RGB burst on keypress/rotation
        if (CurrentLayer.LedMode == HardwareLedMode.Reactive)
        {
            double peak = Math.Clamp(CurrentLayer.RgbBrightness / 100.0, 0.2, 1.0) * 0.65;
            var burst = new DoubleAnimation(peak, 0.16 * (CurrentLayer.RgbBrightness / 100.0), TimeSpan.FromMilliseconds(360))
            {
                EasingFunction = easeOut,
                FillBehavior = FillBehavior.Stop
            };
            PadRgbUnderglow.BeginAnimation(OpacityProperty, burst);
        }
    }

    private void AnimateKeycap(ScaleTransform scale, TranslateTransform lift, Border flashBorder, string badgeText)
    {
        var downScale = new DoubleAnimation(1.0, 0.94, TimeSpan.FromMilliseconds(75)) { AutoReverse = true };
        var downLift = new DoubleAnimation(0.0, 4.5, TimeSpan.FromMilliseconds(75)) { AutoReverse = true };
        var flash = new DoubleAnimation(0.95, 0.0, TimeSpan.FromMilliseconds(260));

        scale.BeginAnimation(ScaleTransform.ScaleXProperty, downScale);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, downScale);
        lift.BeginAnimation(TranslateTransform.YProperty, downLift);
        flashBorder.BeginAnimation(OpacityProperty, flash);

        ShowActivityBadge(badgeText);
    }

    private void AnimateKnobPress()
    {
        var pressScale = new DoubleAnimation(1.0, 0.91, TimeSpan.FromMilliseconds(85)) { AutoReverse = true };
        KnobDialScale.BeginAnimation(ScaleTransform.ScaleXProperty, pressScale);
        KnobDialScale.BeginAnimation(ScaleTransform.ScaleYProperty, pressScale);

        PulseBorder(PadKnobPressOuter);
        ShowActivityBadge("● KNOB PRESS");
    }

    private void AnimateKnobRotation(bool isClockwise, IEasingFunction ease)
    {
        double targetAngle = isClockwise ? 36.0 : -36.0;

        var rotateAnim = new DoubleAnimation(targetAngle, TimeSpan.FromMilliseconds(95))
        {
            EasingFunction = ease
        };
        KnobDialRotate.BeginAnimation(RotateTransform.AngleProperty, rotateAnim);

        _knobResetTimer.Stop();
        _knobResetTimer.Start();

        if (isClockwise)
        {
            var arcFlash = new DoubleAnimation(1.0, 0.18, TimeSpan.FromMilliseconds(420));
            var glyphFlash = new DoubleAnimation(1.0, 0.35, TimeSpan.FromMilliseconds(420));
            KnobCwArc.BeginAnimation(OpacityProperty, arcFlash);
            KnobCwGlyph.BeginAnimation(OpacityProperty, glyphFlash);
            PulseBorder(PadKnobCwOuter);
            ShowActivityBadge("KNOB RIGHT ⟳");
        }
        else
        {
            var arcFlash = new DoubleAnimation(1.0, 0.18, TimeSpan.FromMilliseconds(420));
            var glyphFlash = new DoubleAnimation(1.0, 0.35, TimeSpan.FromMilliseconds(420));
            KnobCcwArc.BeginAnimation(OpacityProperty, arcFlash);
            KnobCcwGlyph.BeginAnimation(OpacityProperty, glyphFlash);
            PulseBorder(PadKnobCcwOuter);
            ShowActivityBadge("⟲ KNOB LEFT");
        }
    }

    private void KnobResetTimer_Tick(object? sender, EventArgs e)
    {
        _knobResetTimer.Stop();
        var gradualReturn = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(1050))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        KnobDialRotate.BeginAnimation(RotateTransform.AngleProperty, gradualReturn);
    }

    private void BtnFlashScope_Click(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton btn)
        {
            _config.FlashAllLayers = btn.Tag?.ToString() == "All";
            BtnScopeActiveLayer.IsChecked = !_config.FlashAllLayers;
            BtnScopeAllLayers.IsChecked = _config.FlashAllLayers;
            SaveConfig();
            SetStatus(_config.FlashAllLayers
                ? "Flash scope set to All 3 Layers."
                : "Flash scope set to Active Layer Only.");
        }
    }

    private async void PulseBorder(Border border)
    {
        border.BorderBrush = (Brush)FindResource("AccentSecondaryBrush");
        await Task.Delay(210);
        UpdateSelectionHighlights();
    }

    private void ShowActivityBadge(string text)
    {
        TxtKnobActivity.Text = text;
        var fade = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(950))
        {
            BeginTime = TimeSpan.FromMilliseconds(450)
        };
        ActivityBadge.BeginAnimation(OpacityProperty, fade);
    }

    private void PadKnob_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        var id = e.Delta > 0 ? MacropadInputId.KnobCw : MacropadInputId.KnobCcw;
        _selectedInput = id;
        UpdateSelectionHighlights();
        RefreshInspector();
        AnimatePadInput(id);
        _liveEngine.ExecuteAction(CurrentLayer.GetBinding(id), SwitchLayerFromAction);
        e.Handled = true;
    }

    // ────────────────────────── THEME & DEVICE SCAN ──────────────────────────

    private void BtnTheme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton btn && Enum.TryParse<ThemeKind>(btn.Tag?.ToString(), out var theme))
        {
            _config.Theme = theme;
            ApplyCurrentTheme();
            SaveConfig();
            HeaderMenuPopup.IsOpen = false;
            SetStatus($"Theme switched to {ThemeService.GetPalette(theme).DisplayName}");
        }
    }

    private void BtnToggleAnimations_Click(object sender, RoutedEventArgs e)
    {
        _config.AnimationsEnabled = BtnToggleAnimations.IsChecked == true;
        SaveConfig();
        SetStatus(_config.AnimationsEnabled
            ? "Live key & knob animations enabled."
            : "Live key & knob animations disabled.");
    }

    private void BtnToggleBackground_Click(object sender, RoutedEventArgs e)
    {
        _config.DottedBackgroundEnabled = BtnToggleBackground.IsChecked == true;
        DottedBackdrop.Visibility = _config.DottedBackgroundEnabled ? Visibility.Visible : Visibility.Collapsed;
        SaveConfig();
        SetStatus(_config.DottedBackgroundEnabled
            ? "Dotted background enabled."
            : "Dotted background disabled.");
    }

    private void ScanHidDevices()
    {
        _detectedMacropad = _hidService.FindTargetMacropad(_config.VendorId, _config.ProductId);
        if (_detectedMacropad is not null)
        {
            DeviceDot.Fill = (Brush)FindResource("StatusSuccessBrush");
            TxtDeviceStatus.Text = $"Connected · {_detectedMacropad.VendorId:X4}:{_detectedMacropad.ProductId:X4}";
        }
        else
        {
            DeviceDot.Fill = (Brush)FindResource("TextMutedBrush");
            TxtDeviceStatus.Text = $"No USB Pad ({_config.VendorId:X4}:{_config.ProductId:X4}) · Host Mode";
        }
    }

    private void BtnScanDevices_Click(object sender, RoutedEventArgs e)
    {
        ScanHidDevices();
        SetStatus(_detectedMacropad is not null
            ? $"Detected {_detectedMacropad.DisplayTitle}"
            : "No CH57x HID vendor interface found — Live Software Engine works with any pad.");
    }

    // ────────────────────────── LAYER MANAGEMENT ──────────────────────────

    private void BtnAddLayer_Click(object sender, RoutedEventArgs e)
    {
        var layer = new ProfileLayer
        {
            Name = $"Layer {_config.Layers.Count + 1}",
            Tag = $"L{_config.Layers.Count + 1}"
        };
        _config.Layers.Add(layer);
        _config.ActiveLayerIndex = _config.Layers.Count - 1;
        SaveConfig();
        RefreshAllUi();
        SetStatus($"Added '{layer.Name}'");
    }

    private void BtnDuplicateLayer_Click(object sender, RoutedEventArgs e)
    {
        var copy = CurrentLayer.Clone($"{CurrentLayer.Name} Copy");
        _config.Layers.Add(copy);
        _config.ActiveLayerIndex = _config.Layers.Count - 1;
        SaveConfig();
        RefreshAllUi();
        SetStatus($"Duplicated layer as '{copy.Name}'");
    }

    private void BtnRenameLayer_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Window
        {
            Title = "Rename Layer",
            Width = 340,
            Height = 155,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this,
            ResizeMode = ResizeMode.NoResize,
            Background = (Brush)FindResource("BgSurfaceBrush"),
            Foreground = (Brush)FindResource("TextPrimaryBrush")
        };
        ThemeService.ApplyWindowTitleBar(dialog, ThemeService.GetPalette(_config.Theme).BgSurface);

        var stack = new StackPanel { Margin = new Thickness(16) };
        var box = new TextBox { Text = CurrentLayer.Name, Margin = new Thickness(0, 0, 0, 12) };
        var okBtn = new Button { Content = "Save", Style = (Style)FindResource("PrimaryButton"), Width = 80, HorizontalAlignment = HorizontalAlignment.Right };
        okBtn.Click += (_, _) => { dialog.DialogResult = true; dialog.Close(); };
        stack.Children.Add(new TextBlock { Text = "Layer Name", Margin = new Thickness(0, 0, 0, 6), FontSize = 12 });
        stack.Children.Add(box);
        stack.Children.Add(okBtn);
        dialog.Content = stack;
        box.SelectAll();
        box.Focus();

        if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(box.Text))
        {
            CurrentLayer.Name = box.Text.Trim();
            SaveConfig();
            RefreshAllUi();
        }
    }

    private void BtnDeleteLayer_Click(object sender, RoutedEventArgs e)
    {
        if (_config.Layers.Count <= 1) return;
        string removed = CurrentLayer.Name;
        _config.Layers.RemoveAt(_config.ActiveLayerIndex);
        _config.ActiveLayerIndex = Math.Clamp(_config.ActiveLayerIndex, 0, _config.Layers.Count - 1);
        SaveConfig();
        RefreshAllUi();
        SetStatus($"Deleted layer '{removed}'");
    }

    // ────────────────────────── PAD INTERACTION & EDITING ──────────────────────────

    private void StageBackground_Click(object sender, MouseButtonEventArgs e)
    {
        _selectedInput = null;
        _isRecordingShortcut = false;
        BtnRecordKey.IsChecked = false;
        BtnRecordKey.Content = "⏺ Record";
        UpdateSelectionHighlights();
        RefreshInspector();
    }

    private void ControlBar_MouseDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

    private void PadInput_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement el && Enum.TryParse<MacropadInputId>(el.Tag?.ToString(), out var id))
        {
            _selectedInput = id;
            _isRecordingShortcut = false;
            BtnRecordKey.IsChecked = false;
            BtnRecordKey.Content = "⏺ Record";
            UpdateSelectionHighlights();
            RefreshInspector();
            AnimatePadInput(id);
            e.Handled = true;
        }
    }

    private void ActionType_Click(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId) return;
        if (sender is ToggleButton btn && Enum.TryParse<ActionKind>(btn.Tag?.ToString(), out var kind))
        {
            CurrentLayer.GetBinding(selectedId).Kind = kind;
            SaveConfig();
            RefreshPadVisuals();
            RefreshInspector();
        }
    }

    private void Modifier_Click(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId) return;
        var mods = KeyModifiers.None;
        if (ModCtrl.IsChecked == true) mods |= KeyModifiers.Ctrl;
        if (ModShift.IsChecked == true) mods |= KeyModifiers.Shift;
        if (ModAlt.IsChecked == true) mods |= KeyModifiers.Alt;
        if (ModWin.IsChecked == true) mods |= KeyModifiers.Win;

        CurrentLayer.GetBinding(selectedId).Modifiers = mods;
        SaveConfig();
        RefreshPadVisuals();
    }

    private void CmbKeySelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId || CmbKeySelect.SelectedItem is not string keyName) return;
        CurrentLayer.GetBinding(selectedId).KeyName = keyName == "(None)" ? string.Empty : keyName;
        SaveConfig();
        RefreshPadVisuals();
    }

    private void BtnRecordKey_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedInput is null)
        {
            BtnRecordKey.IsChecked = false;
            return;
        }
        _isRecordingShortcut = BtnRecordKey.IsChecked == true;
        BtnRecordKey.Content = _isRecordingShortcut ? "Press Key…" : "⏺ Record";
        if (_isRecordingShortcut)
            SetStatus("Press any modifier + key combination now...");
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_isRecordingShortcut || _selectedInput is not { } selectedId) return;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
        {
            return;
        }

        string? keyName = KeyCodeCatalog.NameFromWpfKey(key);
        if (keyName is not null)
        {
            var mods = KeyModifiers.None;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) mods |= KeyModifiers.Ctrl;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) mods |= KeyModifiers.Shift;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) mods |= KeyModifiers.Alt;
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows)) mods |= KeyModifiers.Win;

            var action = CurrentLayer.GetBinding(selectedId);
            action.Kind = ActionKind.Shortcut;
            action.Modifiers = mods;
            action.KeyName = keyName;

            _isRecordingShortcut = false;
            BtnRecordKey.IsChecked = false;
            BtnRecordKey.Content = "⏺ Record";

            SaveConfig();
            RefreshPadVisuals();
            RefreshInspector();
            SetStatus($"Recorded {MacroAction.FormatShortcut(mods, keyName)}");
            e.Handled = true;
        }
    }

    private void CmbMediaSelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId || CmbMediaSelect.SelectedItem is not string cmd) return;
        CurrentLayer.GetBinding(selectedId).MediaCommand = cmd;
        SaveConfig();
        RefreshPadVisuals();
    }

    private void CmbMouseSelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId || CmbMouseSelect.SelectedItem is not string cmd) return;
        CurrentLayer.GetBinding(selectedId).MouseCommand = cmd;
        SaveConfig();
        RefreshPadVisuals();
    }

    private void TxtSnippet_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId) return;
        CurrentLayer.GetBinding(selectedId).TextPayload = TxtSnippet.Text;
        SaveConfig();
        RefreshPadVisuals();
    }

    private void TxtLaunchTarget_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId) return;
        CurrentLayer.GetBinding(selectedId).LaunchTarget = TxtLaunchTarget.Text;
        SaveConfig();
        RefreshPadVisuals();
    }

    private void BtnBrowseApp_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Title = "Select Application or Script", Filter = "Executables & All Files|*.*" };
        if (dlg.ShowDialog() == true)
            TxtLaunchTarget.Text = dlg.FileName;
    }

    private void CmbTargetLayer_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId || CmbTargetLayer.SelectedItem is not ComboBoxItem item || item.Tag is not int idx) return;
        CurrentLayer.GetBinding(selectedId).TargetLayerIndex = idx;
        SaveConfig();
        RefreshPadVisuals();
    }

    private void TxtCustomLabel_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId) return;
        CurrentLayer.GetBinding(selectedId).CustomLabel = TxtCustomLabel.Text;
        SaveConfig();
        RefreshPadVisuals();
    }

    private void CmbHostTrigger_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || _selectedInput is not { } selectedId || CmbHostTrigger.SelectedItem is not string triggerKey) return;
        switch (selectedId)
        {
            case MacropadInputId.Key1: _config.HostTriggers.Key1Trigger = triggerKey; break;
            case MacropadInputId.Key2: _config.HostTriggers.Key2Trigger = triggerKey; break;
            case MacropadInputId.Key3: _config.HostTriggers.Key3Trigger = triggerKey; break;
            case MacropadInputId.KnobCcw: _config.HostTriggers.KnobCcwTrigger = triggerKey; break;
            case MacropadInputId.KnobPress: _config.HostTriggers.KnobPressTrigger = triggerKey; break;
            case MacropadInputId.KnobCw: _config.HostTriggers.KnobCwTrigger = triggerKey; break;
        }
        SaveConfig();
    }

    private void BtnClearAction_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedInput is not { } selectedId) return;
        var action = CurrentLayer.GetBinding(selectedId);
        action.Kind = ActionKind.Disabled;
        action.Modifiers = KeyModifiers.None;
        action.KeyName = string.Empty;
        action.CustomLabel = string.Empty;
        SaveConfig();
        RefreshPadVisuals();
        RefreshInspector();
    }

    // ────────────────────────── LIVE ENGINE & TEST ──────────────────────────

    private void BtnLiveEngine_Click(object sender, RoutedEventArgs e) =>
        SetLiveEngine(BtnLiveEngine.IsChecked == true);

    private void StartHookService(bool enableRemap)
    {
        _liveEngine.Start(
            getActiveLayer: () => CurrentLayer,
            getTriggers: () => _config.HostTriggers,
            onInputTriggered: id => Dispatcher.BeginInvoke(() => AnimatePadInput(id)),
            onSwitchLayer: targetIdx => Dispatcher.BeginInvoke(() => SwitchLayerFromAction(targetIdx)),
            enableRemap: enableRemap);

        UpdateLiveEngineUi(enableRemap);
    }

    private void SetLiveEngine(bool enable)
    {
        if (!_liveEngine.IsRunning)
            StartHookService(enable);
        else
            _liveEngine.IsRemapEnabled = enable;

        UpdateLiveEngineUi(enable);
        _config.LiveEngineEnabled = enable;
        SaveConfig();
        SetStatus(enable
            ? "Live Engine active — intercepting trigger keys & animating macropad."
            : "Live Engine OFF — passive input animations remain active.");
    }

    private void UpdateLiveEngineUi(bool remapEnabled)
    {
        BtnLiveEngine.IsChecked = remapEnabled;
        LiveDot.Fill = remapEnabled
            ? (Brush)FindResource("StatusSuccessBrush")
            : (Brush)FindResource("TextMutedBrush");
        TxtLiveEngine.Text = remapEnabled ? "Live Software Engine: ON" : "Live Software Engine: OFF";
    }

    private void SwitchLayerFromAction(int targetIdx)
    {
        if (targetIdx < 0)
            _config.ActiveLayerIndex = (_config.ActiveLayerIndex + 1) % _config.Layers.Count;
        else if (targetIdx < _config.Layers.Count)
            _config.ActiveLayerIndex = targetIdx;

        SaveConfig();
        RefreshAllUi();
        SetStatus($"Switched to Layer {_config.ActiveLayerIndex + 1}: {CurrentLayer.Name}");
    }

    private void BtnTestAction_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedInput is not { } selectedId) return;
        var action = CurrentLayer.GetBinding(selectedId);
        AnimatePadInput(selectedId);
        _liveEngine.ExecuteAction(action, SwitchLayerFromAction);
        SetStatus($"Tested {selectedId}: {action.GetDisplayLabel()}");
    }

    // ────────────────────────── USB HID FLASH & INSPECTOR ──────────────────────────

    private IReadOnlyList<ProfileLayer> GetLayersToFlash() =>
        _config.FlashAllLayers ? _config.Layers : new[] { CurrentLayer };

    private void BtnFlashPad_Click(object sender, RoutedEventArgs e)
    {
        ScanHidDevices();
        if (_detectedMacropad is null)
        {
            SetStatus("No CH57x USB macropad found. Check Inspect USB HID or toggle Live Software Engine.");
            OpenHidModal();
            return;
        }

        var targetLayers = GetLayersToFlash();
        var (ok, msg) = _hidService.FlashToDevice(
            _detectedMacropad,
            targetLayers,
            _config.HostTriggers,
            targetLayers.Count);
        SetStatus(targetLayers.Count == 1 && ok
            ? $"Flashed '{CurrentLayer.Name}' to macropad ({msg})"
            : msg);
        if (!ok)
            MessageBox.Show(msg, "USB HID Flash", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void BtnInspectHid_Click(object sender, RoutedEventArgs e)
    {
        HeaderMenuPopup.IsOpen = false;
        OpenHidModal();
    }

    private void OpenHidModal()
    {
        TxtVidHex.Text = _config.VendorId.ToString("X4");
        TxtPidHex.Text = _config.ProductId.ToString("X4");
        RefreshHidDiagnosticsText();
        HidModalOverlay.Visibility = Visibility.Visible;
    }

    private void BtnRefreshHidModal_Click(object sender, RoutedEventArgs e)
    {
        if (ushort.TryParse(TxtVidHex.Text.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var vid))
            _config.VendorId = vid;
        if (ushort.TryParse(TxtPidHex.Text.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var pid))
            _config.ProductId = pid;
        SaveConfig();
        ScanHidDevices();
        RefreshHidDiagnosticsText();
    }

    private void RefreshHidDiagnosticsText()
    {
        var sb = new StringBuilder();
        var devices = _hidService.EnumerateDevices();
        sb.AppendLine($"=== DETECTED USB HID INTERFACES ({devices.Count}) ===");
        if (devices.Count == 0)
        {
            sb.AppendLine("  (None detected or blocked by current session permissions)");
        }
        else
        {
            foreach (var d in devices)
            {
                string marker = d.IsKnownMacropad && d.IsVendorConfigInterface ? "[MACROPAD CONFIG] " : "  ";
                sb.AppendLine($"{marker}{d.DisplayTitle}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("=== CH57x ONBOARD FLASH PACKET PREVIEW (65-BYTE REPORTS) ===");
        var targetLayers = GetLayersToFlash();
        var packets = _hidService.BuildCh57xPackets(
            targetLayers,
            _config.HostTriggers,
            targetLayers.Count);
        sb.AppendLine(HidMacropadService.FormatPacketsHex(packets));
        TxtHidDiagnostics.Text = sb.ToString();
    }

    private void BtnCloseHidModal_Click(object sender, RoutedEventArgs e) => HidModalOverlay.Visibility = Visibility.Collapsed;
    private void HidModalOverlay_MouseDown(object sender, MouseButtonEventArgs e) => HidModalOverlay.Visibility = Visibility.Collapsed;
    private void ModalCard_MouseDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

    // ────────────────────────── IMPORT / EXPORT ──────────────────────────

    private void BtnExport_Click(object sender, RoutedEventArgs e)
    {
        HeaderMenuPopup.IsOpen = false;
        var dlg = new SaveFileDialog { Filter = "3key Macropad Profile|*.json", FileName = "3key-macropad-profile.json" };
        if (dlg.ShowDialog() == true)
        {
            ConfigService.ExportTo(dlg.FileName, _config);
            SetStatus($"Exported profile to {System.IO.Path.GetFileName(dlg.FileName)}");
        }
    }

    private void BtnImport_Click(object sender, RoutedEventArgs e)
    {
        HeaderMenuPopup.IsOpen = false;
        var dlg = new OpenFileDialog { Filter = "3key Macropad Profile|*.json" };
        if (dlg.ShowDialog() == true)
        {
            var imported = ConfigService.ImportFrom(dlg.FileName);
            if (imported is not null)
            {
                _config.Layers = imported.Layers;
                _config.ActiveLayerIndex = imported.ActiveLayerIndex;
                _config.HostTriggers = imported.HostTriggers;
                _config.Theme = imported.Theme;
                SaveConfig();
                ApplyCurrentTheme();
                RefreshAllUi();
                SetStatus($"Imported {imported.Layers.Count} layer(s).");
            }
        }
    }

    private void SetStatus(string text) => TxtFooterMessage.Text = text;
}
