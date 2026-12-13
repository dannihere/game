using UnityEngine;
using UnityEngine.EventSystems;

public class ClassKit : MonoBehaviour
{
    public int MaxMana = 100;
    public int Mana { get; private set; }

    public string SkillName { get; private set; } = "技能";
    public string UltimateName { get; private set; } = "大招";

    WeaponUser user;
    PlayerController player;
    RunBuild build;
    GameplayInput input;
    GameLoop loop;
    Health health;
    CharacterRole role;
    float skillWait;
    float ultimateWait;
    float manaFrac;
    const float Regen = 6f;

    void Awake()
    {
        user = GetComponent<WeaponUser>();
        player = GetComponent<PlayerController>();
        build = GetComponent<RunBuild>();
        input = GetComponent<GameplayInput>();
        health = GetComponent<Health>();
        loop = FindAnyObjectByType<GameLoop>();
        Mana = MaxMana;
    }

    void OnEnable()
    {
        if (input != null)
        {
            input.SkillPerformed += Skill;
            input.UltimatePerformed += Ultimate;
        }
    }

    void OnDisable()
    {
        if (input != null)
        {
            input.SkillPerformed -= Skill;
            input.UltimatePerformed -= Ultimate;
        }
    }

    void Start()
    {
        Adopt();
    }

    public void Adopt()
    {
        var roster = FindAnyObjectByType<CharacterRoster>();
        if (roster != null && roster.characters != null && roster.selected >= 0 && roster.selected < roster.characters.Length && roster.characters[roster.selected] != null)
            role = roster.characters[roster.selected].role;
        if (role == CharacterRole.Archer)
        {
            SkillName = "三连";
            UltimateName = "箭雨";
        }
        else if (role == CharacterRole.Mage)
        {
            SkillName = "落火";
            UltimateName = "雷暴";
        }
        else
        {
            SkillName = "横斩";
            UltimateName = "裂阵";
        }
        PixelArt.DressPlayer(player, role);
    }

    void Update()
    {
        if (loop == null)
            loop = FindAnyObjectByType<GameLoop>();
        if (skillWait > 0f)
            skillWait -= Time.deltaTime;
        if (ultimateWait > 0f)
            ultimateWait -= Time.deltaTime;
        if (loop == null || loop.State != RunState.Running)
            return;
        if (Mana < MaxMana)
        {
            manaFrac += Regen * Time.deltaTime;
            if (manaFrac >= 1f)
            {
                var whole = Mathf.FloorToInt(manaFrac);
                manaFrac -= whole;
                Mana = Mathf.Min(MaxMana, Mana + whole);
            }
        }
        if (input != null && input.AttackHeld && !PointerOnUi())
        {
            if (user == null)
                user = GetComponent<WeaponUser>();
            if (user != null)
                user.TryAttack();
        }
    }

    public void AddMana(int amount)
    {
        if (amount <= 0)
            return;
        Mana = Mathf.Min(MaxMana, Mana + amount);
    }

    void Skill()
    {
        if (!Ready(skillWait))
            return;
        if (!Spend(30))
            return;
        skillWait = role == CharacterRole.Archer ? 3f : 3.5f;
        var damage = WeaponDamage + (role == CharacterRole.Mage ? 1 : 2);
        if (role == CharacterRole.Archer)
            user.CastShots(damage, 3, 24f, 12f);
        else if (role == CharacterRole.Mage)
            user.CastBlast(user.AimPoint(6f), damage, 1.5f, true);
        else
            user.CastArc(damage, 170f, 1.7f);
    }

    void Ultimate()
    {
        if (!Ready(ultimateWait))
            return;
        if (!Spend(60))
            return;
        ultimateWait = role == CharacterRole.Mage ? 11f : 10f;
        var damage = WeaponDamage + (role == CharacterRole.Warrior ? 4 : 2);
        if (role == CharacterRole.Archer)
            user.CastShots(damage, 8, 360f, 9f);
        else if (role == CharacterRole.Mage)
            user.CastNova(damage, 3.2f, true);
        else
            StartCoroutine(CleaverUlt(damage));
    }

    System.Collections.IEnumerator CleaverUlt(int damage)
    {
        user.FaceAim();
        player.Lunge(player.Facing, 14f, 0.16f);
        yield return new WaitForSeconds(0.12f);
        if (user != null)
            user.CastArc(damage, 220f, 2f);
    }

    bool Ready(float wait)
    {
        if (loop == null || loop.State != RunState.Running)
            return false;
        if (health != null && !health.IsAlive)
            return false;
        if (user == null || build == null || build.Weapon == null)
            return false;
        return wait <= 0f;
    }

    bool Spend(int cost)
    {
        if (Mana < cost)
        {
            var feel = FindAnyObjectByType<Feel>();
            if (feel != null)
                feel.FloatText(transform.position, "法力不足", Palette.Player, 4f);
            return false;
        }
        Mana -= cost;
        return true;
    }

    int WeaponDamage => build != null && build.Weapon != null ? build.Weapon.damage : 1;

    static bool PointerOnUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
