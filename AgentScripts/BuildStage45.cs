using UnityEditor;
using UnityEngine;

public static class BuildStage45
{
    public static string All()
    {
        Item("Core", "挡住之后，下一击必暴击。", ItemEffect.NextCrit, 1f);
        Item("Bone", "每进一间房，回复 1 血。", ItemEffect.HealOnEnter, 1f);
        Item("Light", "闪避冲得更远。", ItemEffect.LongDodge, 1.45f);
        Item("Fang", "暴击会让那只怪变慢。", ItemEffect.CritSlow, 1f);
        Item("Snap", "击杀后，下一击立刻打出。", ItemEffect.ResetAttack, 1f);
        Item("Far", "精英再掉一枚金币。", ItemEffect.EliteCoin, 1f);
        Item("Blade", "每只怪的第一下 +2。", ItemEffect.FirstHit, 2f);
        Item("Hide", "血量过半以下，挡得更勤。", ItemEffect.LowGuard, 1f);
        Item("Heart", "爆炸会留下一块火。", ItemEffect.BurnPatch, 1f);
        Item("Fork", "打中的弹会折返回来。", ItemEffect.ReturnShot, 1f);
        Item("Sweep", "近战把怪推得更远。", ItemEffect.HeavyKnock, 0.8f);
        Item("Pact", "打死精英回复 2 血。", ItemEffect.EliteHeal, 2f);
        Item("Coin", "商店里的标价打八折。", ItemEffect.ShopCut, 0.8f);
        Item("Steady", "闪避残影会伤到怪。", ItemEffect.GhostHurt, 1f);
        Item("Melt", "炸死的怪再溅出一圈。", ItemEffect.KillSplash, 1f);

        Weapon("Fan", "面前宽砍一片。", 1f, false, false, false);
        Weapon("Needle", "又快又窄的一刺。", 1f, false, false, false);
        Weapon("Cleaver", "很慢，砍中把怪推开。", 1.8f, false, false, false);
        Weapon("Sword", "直线一剑，打中第一个。", 1f, false, false, false);
        Weapon("Twin", "并排飞出两根针。", 1f, false, false, false);
        Weapon("Pierce", "一剑穿过一排敌人。", 1f, false, false, false);
        Weapon("Spread", "三发张开的弹。", 1f, false, false, false);
        Weapon("Orbit", "绕身转，击杀后更快。", 1f, false, true, false);
        Weapon("Orbits", "两枚刃一起慢慢转。", 1f, false, false, false);
        Weapon("Bomb", "飞得慢，撞上就炸开。", 1f, false, false, false);
        Weapon("Zone", "在脚下炸开，还会再烧。", 1f, true, false, false);
        Weapon("Nova", "轰开一圈，把怪推出去。", 1f, false, false, true);

        AssetDatabase.SaveAssets();
        return "stage45 items=15 weapons=12";
    }

    static void Item(string file, string description, ItemEffect effect, float amount)
    {
        var asset = AssetDatabase.LoadAssetAtPath<ItemDef>("Assets/Data/Items/" + file + ".asset");
        asset.description = description;
        asset.effect = effect;
        asset.amount = amount;
        EditorUtility.SetDirty(asset);
    }

    static void Weapon(string file, string description, float knock, bool linger, bool rush, bool push)
    {
        var asset = AssetDatabase.LoadAssetAtPath<WeaponDef>("Assets/Data/Weapons/" + file + ".asset");
        asset.description = description;
        asset.knock = knock;
        asset.linger = linger;
        asset.rush = rush;
        asset.push = push;
        EditorUtility.SetDirty(asset);
    }
}
