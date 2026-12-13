using System.Collections.Generic;
using UnityEngine;

public class RunBuild : MonoBehaviour
{
    public ContentCatalog catalog;
    public WeaponDef startingWeapon;
    public float basePickupRadius = 1.6f;

    public int Gold { get; private set; }
    public WeaponDef Weapon { get; private set; }
    public int Armor { get; private set; }
    public float CritChance { get; private set; }
    public float MoveMultiplier { get; private set; } = 1f;
    public float CooldownMultiplier { get; private set; } = 1f;
    public float DodgeCooldownMultiplier { get; private set; } = 1f;
    public int DamageFlat { get; private set; }
    public int ExtraShots { get; private set; }
    public float ArcBonus { get; private set; }
    public float BoomBonus { get; private set; }
    public int BonusGold { get; private set; }
    public int Lifesteal { get; private set; }
    public bool Thorns { get; private set; }
    public int HealOnEnter { get; private set; }
    public float DodgeReach { get; private set; } = 1f;
    public bool CritSlow { get; private set; }
    public bool ResetAttack { get; private set; }
    public int EliteCoin { get; private set; }
    public int FirstHitBonus { get; private set; }
    public bool LowGuard { get; private set; }
    public bool BurnPatch { get; private set; }
    public bool ReturnShot { get; private set; }
    public float MeleeKnock { get; private set; }
    public int EliteHeal { get; private set; }
    public bool GhostHurt { get; private set; }
    public bool KillSplash { get; private set; }
    public float PickupRadius => basePickupRadius * pickupMultiplier;
    public bool DodgeArmed { get; private set; }
    public float AttackPace
    {
        get
        {
            var pace = CooldownMultiplier;
            if (SwiftFull)
                pace *= 0.75f;
            else if (SwiftSynergy)
                pace *= 0.9f;
            return pace;
        }
    }
    public float AttackInterval => Weapon == null ? 0f : Weapon.cooldown * AttackPace;
    public int DamageStat => Weapon == null ? DamageFlat : Weapon.damage + DamageFlat;

    readonly List<ItemDef> items = new List<ItemDef>();
    readonly HashSet<Health> firstHits = new HashSet<Health>();
    float pickupMultiplier = 1f;
    float shopScale = 1f;
    bool dodgeDouble;
    bool nextCrit;
    bool forceCrit;
    bool attackNow;
    float nextBlockAt = -999f;

    void Awake()
    {
        var shot = LayerMask.NameToLayer("PlayerShot");
        var player = LayerMask.NameToLayer("Player");
        var enemyShot = LayerMask.NameToLayer("Projectile");
        if (shot >= 0 && player >= 0)
            Physics2D.IgnoreLayerCollision(shot, player, true);
        if (shot >= 0 && enemyShot >= 0)
            Physics2D.IgnoreLayerCollision(shot, enemyShot, true);
        if (shot >= 0)
            Physics2D.IgnoreLayerCollision(shot, shot, true);

        if (Weapon == null && startingWeapon != null)
            Equip(startingWeapon);
    }

    public bool HasItem(ItemDef item)
    {
        return item != null && items.Contains(item);
    }

    public bool Owns(string displayName)
    {
        if (Weapon != null && Weapon.displayName == displayName)
            return true;
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].displayName == displayName)
                return true;
        }
        return false;
    }

    public int TagCount(BuildTag tag)
    {
        if (tag == BuildTag.None)
            return 0;
        var count = 0;
        if (Weapon != null && Weapon.tag == tag)
            count++;
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].tag == tag)
                count++;
        }
        return count;
    }

    public bool ColdSynergy => TagCount(BuildTag.Cold) >= 2;
    public bool FlameSynergy => TagCount(BuildTag.Flame) >= 2;
    public bool SwiftSynergy => TagCount(BuildTag.Swift) >= 2;
    public bool GuardSynergy => TagCount(BuildTag.Guard) >= 2;
    public bool ColdFull => TagCount(BuildTag.Cold) >= 4;
    public bool FlameFull => TagCount(BuildTag.Flame) >= 4;
    public bool SwiftFull => TagCount(BuildTag.Swift) >= 4;
    public bool GuardFull => TagCount(BuildTag.Guard) >= 4;

    public string SynergyText
    {
        get
        {
            var line = "";
            Append(ref line, BuildTag.Cold);
            Append(ref line, BuildTag.Flame);
            Append(ref line, BuildTag.Swift);
            Append(ref line, BuildTag.Guard);
            return line;
        }
    }

    void Append(ref string line, BuildTag tag)
    {
        if (TagCount(tag) < 2)
            return;
        if (line.Length > 0)
            line += "\n";
        line += SynergyLine(tag, TagCount(tag));
    }

    public static string TagName(BuildTag tag)
    {
        if (tag == BuildTag.Cold)
            return "寒";
        if (tag == BuildTag.Flame)
            return "焰";
        if (tag == BuildTag.Swift)
            return "迅";
        if (tag == BuildTag.Guard)
            return "岩";
        return "";
    }

    public static string SynergyLine(BuildTag tag, int count)
    {
        var full = count >= 4;
        if (tag == BuildTag.Cold)
            return full ? "霜裂：暴击会炸开一小圈。" : "霜裂：暴击会把敌人推得更远。";
        if (tag == BuildTag.Flame)
            return full ? "余爆：爆炸之后还会再炸一次。" : "余爆：爆炸更大，加倍一击会溅开。";
        if (tag == BuildTag.Swift)
            return full ? "连击：每次攻击多打出一发。" : "连击：出手更快一拍。";
        if (tag == BuildTag.Guard)
            return full ? "石肤：身上护着一圈。" : "石肤：挡得更勤。";
        return "";
    }

    public string Describe(Offer offer)
    {
        if (offer == null)
            return "";
        var text = offer.Description;
        if (offer.IsWeapon)
            text += "\n会换掉当前武器。";
        if (offer.Tag == BuildTag.None)
            return text;
        text += "\n标签 · " + TagName(offer.Tag);
        if (TagCount(offer.Tag) + 1 >= 2)
            text += "\n" + SynergyLine(offer.Tag, TagCount(offer.Tag) + 1);
        return text;
    }

    public int RemainingCount()
    {
        var count = 0;
        if (catalog != null && catalog.weapons != null)
        {
            for (var i = 0; i < catalog.weapons.Length; i++)
            {
                if (catalog.weapons[i] != null && catalog.weapons[i] != Weapon)
                    count++;
            }
        }
        if (catalog != null && catalog.items != null)
        {
            for (var i = 0; i < catalog.items.Length; i++)
            {
                if (catalog.items[i] != null && !items.Contains(catalog.items[i]) && MetaSave.ItemInPool(catalog.items[i].displayName))
                    count++;
            }
        }
        return count;
    }

    public void AddGold(int amount)
    {
        if (amount <= 0)
            return;
        Gold += amount;
    }

    public bool Spend(int amount)
    {
        if (amount < 0 || Gold < amount)
            return false;
        Gold -= amount;
        return true;
    }

    public void ApplyCharacter(CharacterDef character, Health health)
    {
        if (character == null)
            return;
        MoveMultiplier = character.move;
        CooldownMultiplier = character.attack;
        DodgeCooldownMultiplier = character.dodge;
        if (character.startingWeapon != null)
            Equip(character.startingWeapon);
        if (health != null)
            health.SetMax(character.maxHp, true);
    }

    public string ItemNames()
    {
        if (items.Count == 0)
            return "没有道具";
        var text = "";
        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0)
                text += "、";
            text += items[i].displayName;
        }
        return text;
    }

    public void Equip(WeaponDef weapon)
    {
        if (weapon == null)
            return;
        Weapon = weapon;
        MetaSave.UnlockWeapon(weapon.displayName);
    }

    public void TakeItem(ItemDef item)
    {
        if (item == null || items.Contains(item))
            return;
        items.Add(item);
        switch (item.effect)
        {
            case ItemEffect.Armor:
                Armor += Mathf.RoundToInt(item.amount);
                break;
            case ItemEffect.MoveSpeed:
                MoveMultiplier += item.amount;
                break;
            case ItemEffect.CritChance:
                CritChance += item.amount;
                break;
            case ItemEffect.DodgeNextDouble:
                dodgeDouble = true;
                break;
            case ItemEffect.PickupRadius:
                pickupMultiplier *= item.amount;
                break;
            case ItemEffect.Cooldown:
                CooldownMultiplier = Mathf.Max(0.45f, CooldownMultiplier - item.amount);
                break;
            case ItemEffect.MaxHp:
                var life = GetComponent<Health>();
                var bonus = Mathf.RoundToInt(item.amount);
                if (life != null)
                {
                    life.maxHp += bonus;
                    life.Heal(bonus);
                }
                break;
            case ItemEffect.DamageFlat:
                DamageFlat += Mathf.RoundToInt(item.amount);
                break;
            case ItemEffect.DodgeCooldown:
                DodgeCooldownMultiplier *= item.amount;
                break;
            case ItemEffect.BonusGold:
                BonusGold += Mathf.RoundToInt(item.amount);
                break;
            case ItemEffect.ExtraShot:
                ExtraShots += Mathf.RoundToInt(item.amount);
                break;
            case ItemEffect.WiderArc:
                ArcBonus += item.amount;
                break;
            case ItemEffect.BiggerBoom:
                BoomBonus += item.amount;
                break;
            case ItemEffect.Lifesteal:
                Lifesteal += Mathf.RoundToInt(item.amount);
                break;
            case ItemEffect.Thorns:
                Thorns = true;
                break;
            case ItemEffect.NextCrit:
                nextCrit = true;
                break;
            case ItemEffect.HealOnEnter:
                HealOnEnter += Mathf.RoundToInt(item.amount);
                break;
            case ItemEffect.LongDodge:
                DodgeReach = Mathf.Max(DodgeReach, item.amount);
                break;
            case ItemEffect.CritSlow:
                CritSlow = true;
                break;
            case ItemEffect.ResetAttack:
                ResetAttack = true;
                break;
            case ItemEffect.EliteCoin:
                EliteCoin += Mathf.RoundToInt(item.amount);
                break;
            case ItemEffect.FirstHit:
                FirstHitBonus += Mathf.RoundToInt(item.amount);
                break;
            case ItemEffect.LowGuard:
                LowGuard = true;
                break;
            case ItemEffect.BurnPatch:
                BurnPatch = true;
                break;
            case ItemEffect.ReturnShot:
                ReturnShot = true;
                break;
            case ItemEffect.HeavyKnock:
                MeleeKnock += item.amount;
                break;
            case ItemEffect.EliteHeal:
                EliteHeal += Mathf.RoundToInt(item.amount);
                break;
            case ItemEffect.ShopCut:
                shopScale *= item.amount;
                break;
            case ItemEffect.GhostHurt:
                GhostHurt = true;
                break;
            case ItemEffect.KillSplash:
                KillSplash = true;
                break;
        }
    }

    public int ShopPrice(int price)
    {
        if (price <= 0)
            return 0;
        return Mathf.Max(1, Mathf.RoundToInt(price * shopScale));
    }

    public void EnteredRoom()
    {
        if (HealOnEnter <= 0)
            return;
        var life = GetComponent<Health>();
        if (life != null)
            life.Heal(HealOnEnter);
    }

    public void NoteBlock()
    {
        if (nextCrit)
            forceCrit = true;
    }

    public int TakeFirstHit(Health target)
    {
        if (FirstHitBonus <= 0 || target == null)
            return 0;
        if (!firstHits.Add(target))
            return 0;
        return FirstHitBonus;
    }

    public void OnKill(Enemy enemy, Health self)
    {
        if (ResetAttack)
            attackNow = true;
        if (enemy != null && enemy.Elite && EliteHeal > 0 && self != null)
            self.Heal(EliteHeal);
    }

    public bool ConsumeImmediate()
    {
        if (!attackNow)
            return false;
        attackNow = false;
        return true;
    }

    public void Take(Offer offer)
    {
        if (offer == null)
            return;
        if (offer.IsWeapon)
            Equip(offer.weapon);
        else
            TakeItem(offer.item);
    }

    public void ArmDodgeDouble()
    {
        if (dodgeDouble)
            DodgeArmed = true;
    }

    public bool ConsumeDouble()
    {
        if (!DodgeArmed)
            return false;
        DodgeArmed = false;
        return true;
    }

    public bool TryBlock()
    {
        var life = GetComponent<Health>();
        var low = LowGuard && life != null && life.IsAlive && life.Current * 2 <= life.maxHp;
        var armor = Armor;
        if (armor <= 0 && (low || nextCrit))
            armor = 1;
        if (armor <= 0 || Time.time < nextBlockAt)
            return false;
        var gap = 2.4f / armor;
        if (GuardFull)
            gap *= 0.5f;
        else if (GuardSynergy)
            gap *= 0.75f;
        if (low)
            gap *= 0.55f;
        nextBlockAt = Time.time + gap;
        return true;
    }

    public int RollDamage(int baseDamage, out bool crit)
    {
        var amount = Mathf.Max(1, baseDamage + DamageFlat);
        crit = forceCrit || (CritChance > 0f && Random.value < CritChance);
        forceCrit = false;
        if (crit)
            amount *= 2;
        return amount;
    }

    public List<Offer> Draw(int count, bool guaranteeWeapon)
    {
        var bag = new List<Offer>();
        if (catalog != null && catalog.weapons != null)
        {
            for (var i = 0; i < catalog.weapons.Length; i++)
            {
                var weapon = catalog.weapons[i];
                if (weapon != null && weapon != Weapon)
                    bag.Add(Offer.FromWeapon(weapon));
            }
        }
        if (catalog != null && catalog.items != null)
        {
            for (var i = 0; i < catalog.items.Length; i++)
            {
                var item = catalog.items[i];
                if (item != null && !items.Contains(item) && MetaSave.ItemInPool(item.displayName))
                    bag.Add(Offer.FromItem(item));
            }
        }

        for (var i = bag.Count - 1; i > 0; i--)
        {
            var swap = Random.Range(0, i + 1);
            var held = bag[i];
            bag[i] = bag[swap];
            bag[swap] = held;
        }

        var picked = new List<Offer>();
        if (guaranteeWeapon)
        {
            for (var i = 0; i < bag.Count; i++)
            {
                if (!bag[i].IsWeapon)
                    continue;
                picked.Add(bag[i]);
                bag.RemoveAt(i);
                break;
            }
        }

        while (picked.Count < count && bag.Count > 0)
        {
            picked.Add(bag[0]);
            bag.RemoveAt(0);
        }
        return picked;
    }
}
