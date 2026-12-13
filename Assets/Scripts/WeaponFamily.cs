public enum WeaponFamily
{
    Sword,
    Gun,
    Staff,
    Other
}

public static class WeaponFamilies
{
    public static string Name(WeaponFamily family)
    {
        if (family == WeaponFamily.Gun)
            return "枪械";
        if (family == WeaponFamily.Staff)
            return "法杖";
        if (family == WeaponFamily.Other)
            return "其他";
        return "剑";
    }
}
