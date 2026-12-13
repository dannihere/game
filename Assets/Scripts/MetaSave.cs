using UnityEngine;

public static class MetaSave
{
    const string EmbersKey = "demo.embers";
    const string MusicKey = "demo.music";
    const string SfxKey = "demo.sfx";
    const string CharsKey = "demo.chars";
    const string ItemsKey = "demo.items";
    const string AutoKey = "demo.autostart";
    const string WeaponsKey = "demo.weapons";
    const string ChosenKey = "demo.chosenWeapon";

    public static readonly string[] StarterWeapons = { "扇刃", "双针", "爆弹", "环刃" };

    public static readonly string[] LockedItems = { "分叉", "熔核", "稳态", "爆心", "血契", "短打" };
    public static readonly int[] ItemCost = { 10, 10, 8, 8, 12, 10 };
    public const int CharacterCost = 16;

    public static int Embers => PlayerPrefs.GetInt(EmbersKey, 0);

    public static float Music => PlayerPrefs.GetFloat(MusicKey, 1f);

    public static float Sfx => PlayerPrefs.GetFloat(SfxKey, 1f);

    public static void AddEmbers(int amount)
    {
        if (amount <= 0)
            return;
        PlayerPrefs.SetInt(EmbersKey, Embers + amount);
        PlayerPrefs.Save();
    }

    public static bool TrySpend(int cost)
    {
        if (cost < 0 || Embers < cost)
            return false;
        PlayerPrefs.SetInt(EmbersKey, Embers - cost);
        PlayerPrefs.Save();
        return true;
    }

    public static void SetMusic(float value)
    {
        PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
    }

    public static void SetSfx(float value)
    {
        PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
    }

    public static bool CharacterUnlocked(int index)
    {
        if (index <= 0)
            return true;
        return ListHas(PlayerPrefs.GetString(CharsKey, ""), index.ToString());
    }

    public static bool TryUnlockCharacter(int index)
    {
        if (index <= 0 || CharacterUnlocked(index))
            return CharacterUnlocked(index);
        if (!TrySpend(CharacterCost))
            return false;
        var list = PlayerPrefs.GetString(CharsKey, "");
        PlayerPrefs.SetString(CharsKey, list.Length == 0 ? index.ToString() : list + "," + index);
        PlayerPrefs.Save();
        return true;
    }

    public static bool ItemInPool(string displayName)
    {
        var locked = LockedIndex(displayName);
        if (locked < 0)
            return true;
        return ListHas(PlayerPrefs.GetString(ItemsKey, ""), displayName);
    }

    public static bool TryUnlockItem(int index)
    {
        if (index < 0 || index >= LockedItems.Length)
            return false;
        var name = LockedItems[index];
        if (ItemInPool(name) && LockedIndex(name) >= 0 && ListHas(PlayerPrefs.GetString(ItemsKey, ""), name))
            return true;
        if (ListHas(PlayerPrefs.GetString(ItemsKey, ""), name))
            return true;
        if (!TrySpend(ItemCost[index]))
            return false;
        var list = PlayerPrefs.GetString(ItemsKey, "");
        PlayerPrefs.SetString(ItemsKey, list.Length == 0 ? name : list + "," + name);
        PlayerPrefs.Save();
        return true;
    }

    public static void RequestAutostart(int character)
    {
        PlayerPrefs.SetInt(AutoKey, character + 1);
        PlayerPrefs.Save();
    }

    public static int ConsumeAutostart()
    {
        var value = PlayerPrefs.GetInt(AutoKey, 0);
        if (value <= 0)
            return -1;
        PlayerPrefs.DeleteKey(AutoKey);
        PlayerPrefs.Save();
        return value - 1;
    }

    public static bool WeaponUnlocked(string displayName)
    {
        if (string.IsNullOrEmpty(displayName))
            return false;
        for (var i = 0; i < StarterWeapons.Length; i++)
        {
            if (StarterWeapons[i] == displayName)
                return true;
        }
        return ListHas(PlayerPrefs.GetString(WeaponsKey, ""), displayName);
    }

    public static void UnlockWeapon(string displayName)
    {
        if (string.IsNullOrEmpty(displayName) || WeaponUnlocked(displayName))
            return;
        var list = PlayerPrefs.GetString(WeaponsKey, "");
        PlayerPrefs.SetString(WeaponsKey, list.Length == 0 ? displayName : list + "," + displayName);
        PlayerPrefs.Save();
    }

    public static string ChosenWeapon => PlayerPrefs.GetString(ChosenKey, "");

    public static void SetChosenWeapon(string displayName)
    {
        if (string.IsNullOrEmpty(displayName))
            PlayerPrefs.DeleteKey(ChosenKey);
        else
            PlayerPrefs.SetString(ChosenKey, displayName);
        PlayerPrefs.Save();
    }

    public static int Reward(int room, int kills)
    {
        return Mathf.Max(0, room) * 3 + Mathf.Max(0, kills);
    }

    static int LockedIndex(string displayName)
    {
        for (var i = 0; i < LockedItems.Length; i++)
        {
            if (LockedItems[i] == displayName)
                return i;
        }
        return -1;
    }

    static bool ListHas(string list, string token)
    {
        if (string.IsNullOrEmpty(list) || string.IsNullOrEmpty(token))
            return false;
        var parts = list.Split(',');
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i] == token)
                return true;
        }
        return false;
    }
}
