using UnityEngine;

public enum PickupKind
{
    Health,
    Mana,
    Weapon
}

public class Pickup : MonoBehaviour
{
    public PickupKind kind;
    public WeaponDef weapon;

    Transform player;
    bool taken;

    public void Boot(PickupKind next, WeaponDef dropped, Sprite sprite, Color color)
    {
        kind = next;
        weapon = dropped;
        var view = gameObject.AddComponent<SpriteRenderer>();
        view.sprite = sprite;
        view.color = color;
        view.sortingOrder = 6;
        transform.localScale = Vector3.one * (next == PickupKind.Weapon ? 1.5f : 1.25f);
    }

    void Update()
    {
        if (taken)
            return;
        if (player == null)
        {
            var found = GameObject.Find("Player");
            if (found != null)
                player = found.transform;
        }
        if (player == null)
            return;
        var loop = FindAnyObjectByType<GameLoop>();
        if (loop != null && loop.State != RunState.Running && loop.State != RunState.Choosing)
            return;
        var delta = (Vector2)player.position - (Vector2)transform.position;
        var build = player.GetComponent<RunBuild>();
        var radius = build != null ? build.PickupRadius : 1.6f;
        if (delta.sqrMagnitude > radius * radius)
            return;
        transform.position = Vector3.MoveTowards(transform.position, player.position, 10f * Time.deltaTime);
        if (delta.magnitude <= 0.35f)
            CollectNow();
    }

    public void CollectNow()
    {
        if (taken)
            return;
        taken = true;
        if (player == null)
        {
            var found = GameObject.Find("Player");
            if (found != null)
                player = found.transform;
        }
        var feel = FindAnyObjectByType<Feel>();
        if (player != null && kind == PickupKind.Health)
        {
            var life = player.GetComponent<Health>();
            if (life != null)
                life.Heal(2);
            if (feel != null)
                feel.FloatText(transform.position, "+2", Palette.Melee, 5f);
        }
        else if (player != null && kind == PickupKind.Mana)
        {
            var kit = player.GetComponent<ClassKit>();
            if (kit != null)
                kit.AddMana(45);
            if (feel != null)
                feel.FloatText(transform.position, "法力", Palette.Player, 5f);
        }
        else if (player != null && kind == PickupKind.Weapon && weapon != null)
        {
            var build = player.GetComponent<RunBuild>();
            if (build != null)
                build.Equip(weapon);
            if (feel != null)
                feel.FloatText(transform.position, weapon.displayName, Palette.Accent, 5f);
        }
        var audio = FindAnyObjectByType<GameAudio>();
        if (audio != null)
            audio.Play(audio.Pickup, 0.55f);
        Destroy(gameObject);
    }
}
