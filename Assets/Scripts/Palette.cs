using UnityEngine;

// 俯视暗底。人和怪是同一套墨线剪影，刀光是暖色弯弧，地板和墙是重复的石砖。
// 地板 #12161C，墙 #2C3544，人 #7EC8E3，人的标记 #E8F6FC，近战 #D64545，远程 #E08A3C，
// 暗部 #0B0E12，文字 #E7EEF5，强调 #F2C14E，法力 #598CF2。
// 没有阳光。冷色的人、暖色的刀光是画面上的光，地板保持安静。
public static class Palette
{
    public static readonly Color Floor = Hex("#12161C");
    public static readonly Color Wall = Hex("#2C3544");
    public static readonly Color Player = Hex("#7EC8E3");
    public static readonly Color PlayerMark = Hex("#E8F6FC");
    public static readonly Color Melee = Hex("#D64545");
    public static readonly Color Ranged = Hex("#E08A3C");
    public static readonly Color Shadow = Hex("#0B0E12");
    public static readonly Color Ink = Hex("#E7EEF5");
    public static readonly Color Accent = Hex("#F2C14E");
    public static readonly Color Mana = Hex("#598CF2");

    public static Color Hex(string html)
    {
        ColorUtility.TryParseHtmlString(html, out var color);
        return color;
    }
}
