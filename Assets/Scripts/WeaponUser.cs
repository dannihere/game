using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(RunBuild))]
[RequireComponent(typeof(PlayerController))]
public class WeaponUser : MonoBehaviour
{
    public Sprite slashSprite;
    public Projectile projectilePrefab;

    RunBuild build;
    PlayerController player;
    Health health;
    GameLoop loop;
    Feel feel;
    float attackWait;
    int wallLayer;
    readonly System.Collections.Generic.List<Transform> orbs = new System.Collections.Generic.List<Transform>();
    readonly System.Collections.Generic.List<float> orbWait = new System.Collections.Generic.List<float>();
    float orbitAngle;
    float orbitRush;

    void Awake()
    {
        build = GetComponent<RunBuild>();
        player = GetComponent<PlayerController>();
        health = GetComponent<Health>();
        loop = FindAnyObjectByType<GameLoop>();
        wallLayer = LayerMask.NameToLayer("Wall");
        slashSprite = PixelArt.Slash();
    }

    void Start()
    {
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        if (build == null)
            build = GetComponent<RunBuild>();
    }

    void Update()
    {
        if (loop == null)
            loop = FindAnyObjectByType<GameLoop>();
        if (loop == null || loop.State != RunState.Running)
            return;
        if (health != null && !health.IsAlive)
            return;
        if (build == null || build.Weapon == null)
            return;
        if (build.ConsumeImmediate())
        {
            attackWait = 0f;
            for (var i = 0; i < orbWait.Count; i++)
                orbWait[i] = 0f;
        }

        if (build.Weapon.kind == WeaponKind.Orbit)
            TickOrbit(build.Weapon);
        else
            ClearOrbs();
        if (attackWait > 0f)
            attackWait -= Time.deltaTime;
    }

    public bool TryAttack()
    {
        if (attackWait > 0f)
            return false;
        if (build == null || build.Weapon == null || player == null)
            return false;
        if (loop != null && loop.State != RunState.Running)
            return false;
        if (health != null && !health.IsAlive)
            return false;

        var weapon = build.Weapon;
        FaceAim();
        attackWait = weapon.cooldown * build.AttackPace;
        switch (weapon.kind)
        {
            case WeaponKind.MeleeArc:
                Fan(weapon, null);
                break;
            case WeaponKind.Nova:
                Nova(weapon);
                break;
            case WeaponKind.Zone:
                var burned = AimPoint(weapon.range);
                Explode(burned, weapon.damage, weapon.explosionRadius);
                if (weapon.linger)
                    LeaveFire(burned, weapon.explosionRadius);
                break;
            case WeaponKind.Orbit:
                PulseOrbs();
                break;
            default:
                Shoot(weapon, null);
                break;
        }
        return true;
    }

    public void FaceAim()
    {
        if (player == null)
            return;
        var aim = AimPoint(99f) - (Vector2)transform.position;
        if (aim.sqrMagnitude > 0.04f)
            player.Face(aim.normalized);
    }

    public Vector2 AimPoint(float maxDistance)
    {
        var origin = (Vector2)transform.position;
        var cam = Camera.main;
        var input = player != null ? player.GetComponent<GameplayInput>() : null;
        if (cam == null || input == null)
            return origin + (player != null ? player.Facing : Vector2.right) * maxDistance;
        var depth = Mathf.Abs(cam.transform.position.z);
        if (depth < 0.01f)
            depth = 10f;
        var screen = input.Pointer;
        var world = (Vector2)cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        var delta = world - origin;
        if (delta.sqrMagnitude < 0.0001f)
            return origin + (player != null ? player.Facing : Vector2.right);
        if (delta.magnitude > maxDistance)
            delta = delta.normalized * maxDistance;
        return origin + delta;
    }

    public void CastArc(int damage, float arc, float radius)
    {
        FaceAim();
        var facing = player.Facing;
        var origin = (Vector2)transform.position + facing * 0.45f;
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        if (feel != null && slashSprite != null)
            feel.Slash(origin, facing, slashSprite);
        var hits = Physics2D.OverlapCircleAll(origin, radius);
        for (var i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponent<Enemy>();
            if (enemy == null || !enemy.IsTargetable)
                continue;
            var to = (Vector2)enemy.transform.position - (Vector2)transform.position;
            if (to.sqrMagnitude < 0.0001f)
                to = facing;
            if (Vector2.Angle(facing, to) > arc * 0.5f)
                continue;
            Strike(enemy.GetComponent<Health>(), damage, transform.position, true);
        }
        if (feel != null)
            feel.PlaySwing();
    }

    public void CastShots(int damage, int count, float spread, float speed)
    {
        FaceAim();
        if (projectilePrefab == null)
            return;
        var facing = player.Facing;
        var origin = (Vector2)transform.position + facing * 0.7f;
        count = Mathf.Max(1, count);
        for (var i = 0; i < count; i++)
        {
            var direction = facing;
            if (spread >= 359f)
                direction = Rotate(facing, 360f / count * i);
            else if (spread > 0.1f && count > 1)
            {
                var step = spread / (count - 1);
                direction = Rotate(facing, -spread * 0.5f + step * i);
            }
            var shot = Instantiate(projectilePrefab, origin, Quaternion.identity);
            shot.LaunchPlayer(this, direction, damage, speed, false, 0f, 0.9f, false);
            shot.transform.localScale = Vector3.one * 0.7f;
            var renderer = shot.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.sprite = PixelArt.Arrow();
                renderer.color = Palette.Accent;
            }
        }
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.PlaySwing();
    }

    public void CastBlast(Vector2 point, int damage, float radius, bool linger)
    {
        Explode(point, damage, radius);
        if (linger)
            LeaveFire(point, radius);
    }

    public void CastNova(int damage, float radius, bool push)
    {
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.Mark(transform.position, Vector3.one * (radius * 2f), Palette.Accent, 0.22f, PixelArt.Ring());
        var hits = Physics2D.OverlapCircleAll(transform.position, radius);
        var seen = new HashSet<Health>();
        for (var i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponent<Enemy>();
            var body = hits[i].GetComponent<Health>();
            if (enemy == null || body == null || !seen.Add(body))
                continue;
            Strike(body, damage, transform.position, true);
            if (!push)
                continue;
            var knock = body.GetComponent<Knockback>();
            if (knock == null)
                continue;
            var away = (Vector2)body.transform.position - (Vector2)transform.position;
            knock.Apply(away, 14f, 0.18f);
        }
        if (feel != null)
            feel.PlaySwing();
    }

    Enemy Nearest(float range)
    {
        Enemy nearest = null;
        var best = range;
        var enemies = FindObjectsByType<Enemy>();
        foreach (var enemy in enemies)
        {
            if (!enemy.IsTargetable)
                continue;
            var distance = Vector2.Distance(transform.position, enemy.transform.position);
            if (distance > best)
                continue;
            best = distance;
            nearest = enemy;
        }
        return nearest;
    }

    void Fan(WeaponDef weapon, Enemy aimed)
    {
        var facing = player.Facing;
        var origin = (Vector2)transform.position + facing * 0.45f;
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        if (feel != null && slashSprite != null)
            feel.Slash(origin, facing, slashSprite);

        Strike(aimed.GetComponent<Health>(), weapon.damage, transform.position, true);
        var hits = Physics2D.OverlapCircleAll(origin, weapon.radius);
        for (var i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponent<Enemy>();
            if (enemy == null || enemy == aimed || !enemy.IsTargetable)
                continue;
            var to = (Vector2)enemy.transform.position - (Vector2)transform.position;
            if (to.sqrMagnitude < 0.0001f)
                to = facing;
            if (Vector2.Angle(facing, to) > (weapon.arcDegrees + build.ArcBonus) * 0.5f)
                continue;
            Strike(enemy.GetComponent<Health>(), weapon.damage, transform.position, true);
        }
    }

    void Shoot(WeaponDef weapon, Enemy aimed)
    {
        if (projectilePrefab == null)
            return;
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        var facing = player.Facing;
        var origin = (Vector2)transform.position + facing * 0.7f;
        var bomb = weapon.kind == WeaponKind.Explosion;
        var count = Mathf.Max(1, weapon.shotCount + build.ExtraShots + (build.SwiftFull ? 1 : 0));
        var spread = weapon.spreadDegrees;
        for (var i = 0; i < count; i++)
        {
            var direction = facing;
            var spawn = origin;
            if (spread > 0.1f && count > 1)
            {
                var step = spread / (count - 1);
                direction = Rotate(facing, -spread * 0.5f + step * i);
            }
            else if (count > 1)
            {
                var side = new Vector2(-facing.y, facing.x);
                spawn += side * ((i - (count - 1) * 0.5f) * 0.28f);
            }

            var shot = Instantiate(projectilePrefab, spawn, Quaternion.identity);
            shot.LaunchPlayer(this, direction, weapon.damage, weapon.shotSpeed, bomb, weapon.explosionRadius, bomb ? 2.5f : 0.9f, weapon.pierce);
            shot.transform.localScale = Vector3.one * (bomb ? 0.48f : 0.7f);
            var renderer = shot.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.sprite = bomb ? PixelArt.Load("bomb_f0") : PixelArt.Arrow();
                renderer.color = bomb ? Palette.Ranged : Palette.Accent;
            }
        }
        if (feel != null)
            feel.PlaySwing();
    }

    static Vector2 Rotate(Vector2 direction, float degrees)
    {
        var radians = degrees * Mathf.Deg2Rad;
        var cos = Mathf.Cos(radians);
        var sin = Mathf.Sin(radians);
        return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
    }

    void Nova(WeaponDef weapon)
    {
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        var radius = weapon.explosionRadius + (build != null ? build.BoomBonus : 0f);
        if (feel != null)
            feel.Mark(transform.position, Vector3.one * (radius * 2f), Palette.Accent, 0.22f, PixelArt.Ring());
        var hits = Physics2D.OverlapCircleAll(transform.position, radius);
        var seen = new HashSet<Health>();
        for (var i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponent<Enemy>();
            var body = hits[i].GetComponent<Health>();
            if (enemy == null || body == null || !seen.Add(body))
                continue;
            Strike(body, weapon.damage, transform.position, true);
            if (!weapon.push)
                continue;
            var knock = body.GetComponent<Knockback>();
            if (knock == null)
                continue;
            var away = (Vector2)body.transform.position - (Vector2)transform.position;
            knock.Apply(away, 14f, 0.18f);
        }
    }

    public void Strike(Health target, int baseDamage, Vector2 source, bool allowSplash, bool blasted = false)
    {
        if (target == null || !target.IsAlive || build == null)
            return;

        var doubled = build.ConsumeDouble();
        var amount = build.RollDamage(baseDamage, out var crit);
        if (doubled)
            amount *= 2;
        amount += build.TakeFirstHit(target);
        var knockScale = 1f;
        if (build.Weapon != null)
        {
            knockScale = build.Weapon.knock > 0.01f ? build.Weapon.knock : 1f;
            if (build.Weapon.kind == WeaponKind.MeleeArc)
                knockScale += build.MeleeKnock;
        }
        target.KnockScale = knockScale;
        target.Damage(amount, source, crit);

        if (crit && build.ColdSynergy)
        {
            var knock = target.GetComponent<Knockback>();
            if (knock != null)
            {
                var away = (Vector2)target.transform.position - source;
                knock.Apply(away, 13f, 0.18f);
            }
        }

        if (crit && build.CritSlow && target.IsAlive)
        {
            var enemy = target.GetComponent<Enemy>();
            if (enemy != null)
                enemy.SlowDown(0.85f);
        }

        if (crit && build.ColdFull)
            Frost(target.transform.position, target);

        if (allowSplash && doubled && build.FlameSynergy)
            Splash(target.transform.position, target, 1);

        if (!target.IsAlive)
        {
            var enemy = target.GetComponent<Enemy>();
            build.OnKill(enemy, health);
            if (build.Weapon != null && build.Weapon.rush)
                orbitRush = 2f;
            if (blasted && build.KillSplash)
                Splash(target.transform.position, target, 1);
        }

        if (build.Lifesteal > 0 && !target.IsAlive && health != null)
            health.Heal(build.Lifesteal);
    }

    public void Explode(Vector2 point, int baseDamage, float radius)
    {
        Blast(point, baseDamage, radius, true, true);
    }

    void Blast(Vector2 point, int baseDamage, float radius, bool chain, bool scale)
    {
        if (scale && build != null && build.FlameSynergy)
            radius *= 1.4f;
        if (scale && build != null)
            radius += build.BoomBonus;
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        if (feel != null)
        {
            if (slashSprite != null)
                feel.Mark(point, Vector3.one * (radius * 2f), Palette.Accent, 0.22f, PixelArt.Ring());
            feel.Burst(point);
            feel.PlayHit();
        }

        var hits = Physics2D.OverlapCircleAll(point, radius);
        var seen = new HashSet<Health>();
        for (var i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponent<Enemy>();
            var body = hits[i].GetComponent<Health>();
            if (enemy == null || body == null || !seen.Add(body))
                continue;
            Strike(body, baseDamage, point, true, true);
        }

        if (scale && build != null && build.BurnPatch)
            LeaveFire(point, 0.75f);

        if (chain && build != null && build.FlameFull)
            StartCoroutine(SecondBlast(point, baseDamage, radius * 0.65f));
    }

    System.Collections.IEnumerator SecondBlast(Vector2 point, int baseDamage, float radius)
    {
        yield return new WaitForSeconds(0.4f);
        Blast(point, baseDamage, radius, false, false);
    }

    void Frost(Vector2 point, Health except)
    {
        if (feel != null && slashSprite != null)
            feel.Mark(point, Vector3.one * 1.4f, Palette.Player, 0.22f, PixelArt.Ring());
        var hits = Physics2D.OverlapCircleAll(point, 0.85f);
        for (var i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponent<Enemy>();
            var body = hits[i].GetComponent<Health>();
            if (enemy == null || body == null || body == except || !body.IsAlive)
                continue;
            body.Damage(1, point);
        }
    }

    void Splash(Vector2 point, Health except, int damage)
    {
        if (feel != null)
            feel.Burst(point);
        var hits = Physics2D.OverlapCircleAll(point, 1.2f);
        for (var i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponent<Enemy>();
            var body = hits[i].GetComponent<Health>();
            if (enemy == null || body == null || body == except || !body.IsAlive)
                continue;
            body.Damage(damage, point);
        }
    }

    public int WallLayer => wallLayer;

    void LeaveFire(Vector2 point, float radius)
    {
        var fire = new GameObject("Scorch");
        fire.AddComponent<Scorch>().Ignite(point, radius, PixelArt.Soft());
    }

    void TickOrbit(WeaponDef weapon)
    {
        var count = Mathf.Max(1, weapon.orbitCount);
        if (orbs.Count != count)
            RebuildOrbs(count);
        if (orbitRush > 0f)
            orbitRush -= Time.deltaTime;
        orbitAngle += (orbitRush > 0f ? 430f : 200f) * Time.deltaTime;
        for (var i = 0; i < orbs.Count; i++)
        {
            var angle = (orbitAngle + i * (360f / orbs.Count)) * Mathf.Deg2Rad;
            var pos = (Vector2)transform.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.35f;
            orbs[i].position = pos;
        }
    }

    void PulseOrbs()
    {
        for (var i = 0; i < orbs.Count; i++)
        {
            var hits = Physics2D.OverlapCircleAll(orbs[i].position, 0.55f);
            for (var h = 0; h < hits.Length; h++)
            {
                var enemy = hits[h].GetComponent<Enemy>();
                var body = hits[h].GetComponent<Health>();
                if (enemy == null || body == null || !body.IsAlive)
                    continue;
                Strike(body, build.Weapon.damage, orbs[i].position, true);
            }
        }
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.PlaySwing();
    }

    void RebuildOrbs(int count)
    {
        ClearOrbs();
        for (var i = 0; i < count; i++)
        {
            var go = new GameObject("Orb");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = PixelArt.Load("coin_anim_f0");
            renderer.color = Palette.Accent;
            renderer.sortingOrder = 16;
            go.transform.localScale = Vector3.one * 0.28f;
            orbs.Add(go.transform);
            orbWait.Add(0f);
        }
    }

    void ClearOrbs()
    {
        for (var i = 0; i < orbs.Count; i++)
        {
            if (orbs[i] != null)
                Destroy(orbs[i].gameObject);
        }
        orbs.Clear();
        orbWait.Clear();
    }
}
