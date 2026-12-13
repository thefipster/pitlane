using MudBlazor;

namespace Pitlane.Web.Theme;

/// <summary>
/// MudBlazor theme matching the Tachograph-board design (docs/DESIGN.md). MudBlazor only renders
/// inputs and widgets; the hex values mirror the CSS tokens in wwwroot/app.css.
/// </summary>
public static class PitlaneTheme
{
    public const string Bg = "#1C1B22";
    public const string Side = "#17161C";
    public const string Panel = "#23222B";
    public const string Raise = "#2C2A35";
    public const string Rule = "#34323E";
    public const string Text = "#ECE9F1";
    public const string Muted = "#9C98A9";
    public const string Faint = "#666274";
    public const string Trace = "#B8A8F5";
    public const string Repair = "#EE7B7B";
    public const string Maintenance = "#8CCB9B";
    public const string Inspection = "#EDD56A";
    public const string Fuel = "#7DB6E0";

    private static readonly string[] TextFont = ["Atkinson Hyperlegible Next", "Atkinson Hyperlegible", "system-ui", "sans-serif"];

    public static MudTheme Theme { get; } = new()
    {
        PaletteDark = new PaletteDark
        {
            Primary = Trace,
            PrimaryContrastText = Bg,
            Secondary = Muted,
            SecondaryContrastText = Bg,
            Tertiary = Trace,
            Info = Fuel,
            Success = Maintenance,
            Warning = Inspection,
            Error = Repair,
            Background = Bg,
            BackgroundGray = Side,
            Surface = Panel,
            DrawerBackground = Side,
            DrawerText = Muted,
            AppbarBackground = Side,
            AppbarText = Text,
            TextPrimary = Text,
            TextSecondary = Muted,
            TextDisabled = Faint,
            ActionDefault = Muted,
            ActionDisabled = Faint,
            ActionDisabledBackground = Raise,
            LinesDefault = Rule,
            LinesInputs = Rule,
            Divider = Rule,
            DividerLight = Rule,
            TableLines = Rule,
            TableHover = Raise,
            TableStriped = Panel,
            Skeleton = Raise,
            OverlayDark = "rgba(23,22,28,0.8)",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = TextFont, FontSize = "1rem", LineHeight = "1.5", LetterSpacing = "normal" },
            Button = new ButtonTypography { FontFamily = TextFont, FontWeight = "600", TextTransform = "none", LetterSpacing = "normal" },
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "10px",
        },
    };
}
