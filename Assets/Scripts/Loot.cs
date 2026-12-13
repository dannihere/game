using System.Collections.Generic;
using UnityEngine;

public static class Loot
{
    public static void Drop(Vector2 point, EnemyKind kind, bool elite, Sprite sprite, RunBuild build)
    {
        if (build == null || build.catalog == null)
            return;
        var roll = Random.value;
        var weaponChance = kind == EnemyKind.Boss ? 1f : elite ? 0.22f : 0.08f;
        var potion = kind == EnemyKind.Boss ? 0.5f : 0.16f;
        if (roll < potion)
            Spawn(point + Vector2.up * 0.45f, PickupKind.Health, null, PixelArt.Potion(false), Color.white);
        else if (roll < potion * 2f)
            Spawn(point + Vector2.up * 0.45f, PickupKind.Mana, null, PixelArt.Potion(true), Color.white);

        if (kind == EnemyKind.Boss || Random.value < weaponChance)
        {
            var weapon = PickWeapon(build);
            if (weapon != null)
                Spawn(point + Vector2.down * 0.4f, PickupKind.Weapon, weapon, PixelArt.WeaponDrop(), Color.white);
        }
        if (kind == EnemyKind.Boss)
            Spawn(point + Vector2.left * 0.5f, PickupKind.Health, null, PixelArt.Potion(false), Color.white);
    }

    static WeaponDef PickWeapon(RunBuild build)
    {
        var locked = new List<WeaponDef>();
        var rest = new List<WeaponDef>();
        var weapons = build.catalog.weapons;
        for (var i = 0; i < weapons.Length; i++)
        {
            var weapon = weapons[i];
            if (weapon == null || weapon == build.Weapon)
                continue;
            if (!MetaSave.WeaponUnlocked(weapon.displayName))
                locked.Add(weapon);
            else
                rest.Add(weapon);
        }
        if (locked.Count > 0 && (rest.Count == 0 || Random.value < 0.75f))
            return locked[Random.Range(0, locked.Count)];
        if (rest.Count == 0)
            return null;
        return rest[Random.Range(0, rest.Count)];
    }

    static void Spawn(Vector2 point, PickupKind kind, WeaponDef weapon, Sprite sprite, Color color)
    {
        var go = new GameObject(kind == PickupKind.Weapon ? weapon.displayName : kind.ToString());
        go.transform.position = point;
        go.AddComponent<Pickup>().Boot(kind, weapon, sprite, color);
    }
}
