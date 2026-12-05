using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using TriKeyStudio.Models;

namespace TriKeyStudio.Services;

public sealed record ThemePalette(
    string DisplayName,
    Color BgWindow,
    Color BgSurface,
    Color BgCard,
    Color BgInput,
    Color BgHover,
    Color BorderSubtle,
    Color BorderStrong,
    Color TextPrimary,
    Color TextSecondary,
    Color TextMuted,
    Color AccentPrimary,
    Color AccentPrimaryText,
    Color AccentSecondary,
    Color AccentGlow,
    Color StatusSuccess,
    Color StatusDanger,
    Color PadBody,
    Color PadBezel,
    Color KeycapTop,
    Color KeycapEdge,
    Color KnobRim,
    Color KnobCenter
);

public static class ThemeService
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaCaptionColor = 35;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static ThemePalette GetPalette(ThemeKind theme) => theme switch
    {
        ThemeKind.Cyberpunk => new ThemePalette(
            DisplayName: "Cyberpunk 2077",
            BgWindow: ColorFrom("#08090E"),
            BgSurface: ColorFrom("#10121C"),
            BgCard: ColorFrom("#161927"),
            BgInput: ColorFrom("#0C0E17"),
            BgHover: ColorFrom("#20253A"),
            BorderSubtle: ColorFrom("#262B42"),
            BorderStrong: ColorFrom("#FCEE0A"),
            TextPrimary: ColorFrom("#F4F6FF"),
            TextSecondary: ColorFrom("#00F0FF"),
            TextMuted: ColorFrom("#7A84A8"),
            AccentPrimary: ColorFrom("#FCEE0A"),      // Night City Cyber Yellow
            AccentPrimaryText: ColorFrom("#090A0F"),
            AccentSecondary: ColorFrom("#00F0FF"),    // Electric Cyan
            AccentGlow: ColorFrom("#FF2A6D"),         // Neon Crimson
            StatusSuccess: ColorFrom("#00F0FF"),
            StatusDanger: ColorFrom("#FF2A6D"),
            PadBody: ColorFrom("#0E1019"),
            PadBezel: ColorFrom("#232942"),
            KeycapTop: ColorFrom("#191D2D"),
            KeycapEdge: ColorFrom("#0A0C14"),
            KnobRim: ColorFrom("#252B42"),
            KnobCenter: ColorFrom("#111420")
        ),
        ThemeKind.Gta6 => new ThemePalette(
            DisplayName: "GTA 6 · Vice",
            BgWindow: ColorFrom("#100A16"),
            BgSurface: ColorFrom("#191024"),
            BgCard: ColorFrom("#221630"),
            BgInput: ColorFrom("#130C1C"),
            BgHover: ColorFrom("#2D1E3F"),
            BorderSubtle: ColorFrom("#39244F"),
            BorderStrong: ColorFrom("#FF4FD8"),
            TextPrimary: ColorFrom("#FFF7FC"),
            TextSecondary: ColorFrom("#2DE2E6"),
            TextMuted: ColorFrom("#A58CB8"),
            AccentPrimary: ColorFrom("#FF4FD8"),      // Vice Neon Magenta
            AccentPrimaryText: ColorFrom("#110A16"),
            AccentSecondary: ColorFrom("#2DE2E6"),    // Ocean Drive Cyan
            AccentGlow: ColorFrom("#FF9E5E"),         // Leonida Sunset Peach
            StatusSuccess: ColorFrom("#2DE2E6"),
            StatusDanger: ColorFrom("#FF5470"),
            PadBody: ColorFrom("#160E21"),
            PadBezel: ColorFrom("#3F2657"),
            KeycapTop: ColorFrom("#261836"),
            KeycapEdge: ColorFrom("#110A1A"),
            KnobRim: ColorFrom("#3A2452"),
            KnobCenter: ColorFrom("#1A1026")
        ),
        ThemeKind.Fallout => new ThemePalette(
            DisplayName: "Fallout · Pip-Boy",
            BgWindow: ColorFrom("#060E08"),
            BgSurface: ColorFrom("#0B180E"),
            BgCard: ColorFrom("#102415"),
            BgInput: ColorFrom("#08120A"),
            BgHover: ColorFrom("#183520"),
            BorderSubtle: ColorFrom("#1F4729"),
            BorderStrong: ColorFrom("#45FF79"),
            TextPrimary: ColorFrom("#D8FFE2"),
            TextSecondary: ColorFrom("#FFD23F"),
            TextMuted: ColorFrom("#5EA370"),
            AccentPrimary: ColorFrom("#45FF79"),      // Pip-Boy Phosphor Green
            AccentPrimaryText: ColorFrom("#051108"),
            AccentSecondary: ColorFrom("#FFD23F"),    // Vault-Tec Gold
            AccentGlow: ColorFrom("#28C75A"),
            StatusSuccess: ColorFrom("#45FF79"),
            StatusDanger: ColorFrom("#FF5C5C"),
            PadBody: ColorFrom("#09140C"),
            PadBezel: ColorFrom("#245230"),
            KeycapTop: ColorFrom("#122918"),
            KeycapEdge: ColorFrom("#060D08"),
            KnobRim: ColorFrom("#1F4729"),
            KnobCenter: ColorFrom("#0C1C10")
        ),
        ThemeKind.Gta5 => new ThemePalette(
            DisplayName: "GTA V · Los Santos",
            BgWindow: ColorFrom("#0B0E13"),
            BgSurface: ColorFrom("#121720"),
            BgCard: ColorFrom("#19202B"),
            BgInput: ColorFrom("#0E1219"),
            BgHover: ColorFrom("#222C3B"),
            BorderSubtle: ColorFrom("#293547"),
            BorderStrong: ColorFrom("#4CD964"),
            TextPrimary: ColorFrom("#F2F6FA"),
            TextSecondary: ColorFrom("#F5A623"),
            TextMuted: ColorFrom("#7F8EA3"),
            AccentPrimary: ColorFrom("#4CD964"),      // Los Santos Cash Green
            AccentPrimaryText: ColorFrom("#08120B"),
            AccentSecondary: ColorFrom("#F5A623"),    // LS Amber Gold
            AccentGlow: ColorFrom("#38B2AC"),
            StatusSuccess: ColorFrom("#4CD964"),
            StatusDanger: ColorFrom("#EF4444"),
            PadBody: ColorFrom("#10151D"),
            PadBezel: ColorFrom("#2E3B4E"),
            KeycapTop: ColorFrom("#1C2430"),
            KeycapEdge: ColorFrom("#090C10"),
            KnobRim: ColorFrom("#2B3748"),
            KnobCenter: ColorFrom("#141A24")
        ),
        ThemeKind.Fortnite => new ThemePalette(
            DisplayName: "Fortnite · Storm",
            BgWindow: ColorFrom("#0C0818"),
            BgSurface: ColorFrom("#140E28"),
            BgCard: ColorFrom("#1D1538"),
            BgInput: ColorFrom("#100B20"),
            BgHover: ColorFrom("#291E4E"),
            BorderSubtle: ColorFrom("#372869"),
            BorderStrong: ColorFrom("#00D4FF"),
            TextPrimary: ColorFrom("#F6F4FF"),
            TextSecondary: ColorFrom("#FFE600"),
            TextMuted: ColorFrom("#9888C7"),
            AccentPrimary: ColorFrom("#00D4FF"),      // Victory Royale Electric Blue
            AccentPrimaryText: ColorFrom("#08111E"),
            AccentSecondary: ColorFrom("#FFE600"),    // Fortnite Gold
            AccentGlow: ColorFrom("#B84DFF"),         // Storm Violet
            StatusSuccess: ColorFrom("#00D4FF"),
            StatusDanger: ColorFrom("#FF4A6E"),
            PadBody: ColorFrom("#120C24"),
            PadBezel: ColorFrom("#402E78"),
            KeycapTop: ColorFrom("#211840"),
            KeycapEdge: ColorFrom("#0B0717"),
            KnobRim: ColorFrom("#38286B"),
            KnobCenter: ColorFrom("#16102B")
        ),
        ThemeKind.RedDeadRedemption => new ThemePalette(
            DisplayName: "Red Dead Redemption",
            BgWindow: ColorFrom("#100A09"),
            BgSurface: ColorFrom("#19100E"),
            BgCard: ColorFrom("#241714"),
            BgInput: ColorFrom("#130C0B"),
            BgHover: ColorFrom("#33201C"),
            BorderSubtle: ColorFrom("#452A24"),
            BorderStrong: ColorFrom("#E03131"),
            TextPrimary: ColorFrom("#FAF3EB"),
            TextSecondary: ColorFrom("#E8C574"),
            TextMuted: ColorFrom("#A8877E"),
            AccentPrimary: ColorFrom("#E03131"),      // Rockstar Outlaw Crimson
            AccentPrimaryText: ColorFrom("#FFFFFF"),
            AccentSecondary: ColorFrom("#E8C574"),    // Frontier Gold
            AccentGlow: ColorFrom("#B8251E"),
            StatusSuccess: ColorFrom("#E8C574"),
            StatusDanger: ColorFrom("#FF4D4D"),
            PadBody: ColorFrom("#160E0D"),
            PadBezel: ColorFrom("#4D2E28"),
            KeycapTop: ColorFrom("#281916"),
            KeycapEdge: ColorFrom("#0D0706"),
            KnobRim: ColorFrom("#452A24"),
            KnobCenter: ColorFrom("#1B110F")
        ),
        _ => new ThemePalette(
            DisplayName: "Obsidian Dark",
            BgWindow: ColorFrom("#0C0E14"),
            BgSurface: ColorFrom("#131720"),
            BgCard: ColorFrom("#1A202C"),
            BgInput: ColorFrom("#0F131B"),
            BgHover: ColorFrom("#232B3A"),
            BorderSubtle: ColorFrom("#262E3E"),
            BorderStrong: ColorFrom("#4F8CFF"),
            TextPrimary: ColorFrom("#F1F5F9"),
            TextSecondary: ColorFrom("#94A3B8"),
            TextMuted: ColorFrom("#64748B"),
            AccentPrimary: ColorFrom("#4F8CFF"),
            AccentPrimaryText: ColorFrom("#FFFFFF"),
            AccentSecondary: ColorFrom("#38BDF8"),
            AccentGlow: ColorFrom("#6366F1"),
            StatusSuccess: ColorFrom("#22C55E"),
            StatusDanger: ColorFrom("#EF4444"),
            PadBody: ColorFrom("#11151E"),
            PadBezel: ColorFrom("#2B3445"),
            KeycapTop: ColorFrom("#1E2533"),
            KeycapEdge: ColorFrom("#0B0E14"),
            KnobRim: ColorFrom("#2A3242"),
            KnobCenter: ColorFrom("#141923")
        )
    };

    public static void ApplyTheme(ThemeKind theme, Window? window = null)
    {
        var p = GetPalette(theme);
        var res = Application.Current.Resources;

        SetBrush(res, "BgWindowBrush", p.BgWindow);
        SetBrush(res, "BgSurfaceBrush", p.BgSurface);
        SetBrush(res, "BgCardBrush", p.BgCard);
        SetBrush(res, "BgInputBrush", p.BgInput);
        SetBrush(res, "BgHoverBrush", p.BgHover);
        SetBrush(res, "BorderSubtleBrush", p.BorderSubtle);
        SetBrush(res, "BorderStrongBrush", p.BorderStrong);
        SetBrush(res, "TextPrimaryBrush", p.TextPrimary);
        SetBrush(res, "TextSecondaryBrush", p.TextSecondary);
        SetBrush(res, "TextMutedBrush", p.TextMuted);
        SetBrush(res, "AccentPrimaryBrush", p.AccentPrimary);
        SetBrush(res, "AccentPrimaryTextBrush", p.AccentPrimaryText);
        SetBrush(res, "AccentSecondaryBrush", p.AccentSecondary);
        SetBrush(res, "AccentGlowBrush", p.AccentGlow);
        SetBrush(res, "StatusSuccessBrush", p.StatusSuccess);
        SetBrush(res, "StatusDangerBrush", p.StatusDanger);
        SetBrush(res, "PadBodyBrush", p.PadBody);
        SetBrush(res, "PadBezelBrush", p.PadBezel);
        SetBrush(res, "KeycapTopBrush", p.KeycapTop);
        SetBrush(res, "KeycapEdgeBrush", p.KeycapEdge);
        SetBrush(res, "KnobRimBrush", p.KnobRim);
        SetBrush(res, "KnobCenterBrush", p.KnobCenter);

        res["AccentPrimaryColor"] = p.AccentPrimary;
        res["AccentSecondaryColor"] = p.AccentSecondary;
        res["AccentGlowColor"] = p.AccentGlow;

        if (window is not null)
            ApplyWindowTitleBar(window, p.BgWindow);
    }

    public static void ApplyWindowTitleBar(Window window, Color captionColor)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int darkMode = 1;
        _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref darkMode, sizeof(int));

        // COLORREF is 0x00BBGGRR
        int colorRef = captionColor.R | (captionColor.G << 8) | (captionColor.B << 16);
        _ = DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref colorRef, sizeof(int));
    }

    private static void SetBrush(ResourceDictionary res, string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        res[key] = brush;
    }

    private static Color ColorFrom(string hex) => (Color)ColorConverter.ConvertFromString(hex);
}
