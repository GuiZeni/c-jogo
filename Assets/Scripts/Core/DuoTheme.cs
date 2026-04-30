using UnityEngine;

public static class DuoTheme
{
    public static readonly Color Green = Hex("#58cc02");
    public static readonly Color GreenDark = Hex("#46a302");
    public static readonly Color GreenLight = Hex("#89e219");
    public static readonly Color Blue = Hex("#1cb0f6");
    public static readonly Color BlueDark = Hex("#1899d6");
    public static readonly Color Red = Hex("#ff4b4b");
    public static readonly Color RedDark = Hex("#ea2b2b");
    public static readonly Color Orange = Hex("#ff9600");
    public static readonly Color Bg = Hex("#235390");
    public static readonly Color BgSoft = Hex("#f7f7f7");
    public static readonly Color Card = Color.white;
    public static readonly Color Border = Hex("#e5e5e5");
    public static readonly Color Text = Hex("#3c3c3c");

    public const float RadiusCard = 14f;
    public const float RadiusBtn = 16f;

    static Color Hex(string html)
    {
        return ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.white;
    }
}
