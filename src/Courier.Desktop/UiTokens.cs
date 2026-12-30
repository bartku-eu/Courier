namespace Courier;
/// <summary>Restrained geometry shared by the flat chrome, cards, tabs and overlays.</summary>
public static class UiTokens
{
    // The outer window is rounded natively by Windows 11 DWM; Avalonia does not clip the window frame.
    public const double WindowRadius = 0;
    public const double HairlineRadius = 1;
    public const double DialogRadius = HairlineRadius;
    public const double TabRadius = HairlineRadius;
    public const double PanelRadius = 4;
    public const double CardPadding = 16;
    public const double CompactCardPadding = 12;
    public const double TitleBarHeight = 36;
    public const double TabStripHeight = 36;
    public const double TabWidth = 180;
}
