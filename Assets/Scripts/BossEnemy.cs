using UnityEngine;

public class BossEnemy : Enemy
{
    public Projectile projectilePrefab;
    public bool Phase2 { get; private set; }

    float shotWait = 1.1f;
    float dashWait = 1.6f;
    float dashLeft;
    Vector2 dashDir;
    bool dashing;

    protected override void OnEnable()
    {
        base.OnEnable();
        health.Damaged += OnHit;
    }

    protected override void OnDisable()
    {
        health.Damaged -= OnHit;
        base.OnDisable();
    }

    void OnHit(int amount, Vector2 source)
    {
        CheckPhase();
    }

    void CheckPhase()
    {
        if (Phase2 || health == null || health.maxHp <= 0)
            return;
        if (health.Current * 2 > health.maxHp)
            return;
        Phase2 = true;
        shotWait = 0.45f;
        var feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.FloatText(transform.position, "换招", Palette.Accent, 6f);
    }

    protected override void FixedUpdate()
    {
        if (TakeKnockback())
            return;
        if (!CanAct)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        if (dashing)
        {
            body.linearVelocity = dashDir * 9f * SlowScale;
            return;
        }

        var delta = (Vector2)player.position - body.position;
        body.linearVelocity = delta.sqrMagnitude > 0.04f ? delta.normalized * speed * SlowScale : Vector2.zero;
    }

    void Update()
    {
        if (dashLeft > 0f)
        {
            dashLeft -= Time.deltaTime;
            if (dashLeft <= 0f)
                dashing = false;
        }

        if (!CanAct)
            return;

        shotWait -= Time.deltaTime;
        if (!Phase2)
        {
            if (shotWait <= 0f && projectilePrefab != null)
            {
                shotWait = 1.7f;
                FireRing();
            }
            return;
        }

        if (shotWait <= 0f && projectilePrefab != null)
        {
            shotWait = 1.35f;
            FireVolley();
        }

        if (dashing)
            return;
        dashWait -= Time.deltaTime;
        if (dashWait > 0f)
            return;
        dashWait = 2.1f;
        var delta = (Vector2)player.position - body.position;
        dashDir = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right;
        dashing = true;
        dashLeft = 0.28f;
    }

    void FireRing()
    {
        const int count = 8;
        for (var i = 0; i < count; i++)
        {
            var angle = i * (360f / count) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var origin = (Vector2)transform.position + direction * 1.1f;
            var shot = Instantiate(projectilePrefab, origin, Quaternion.identity);
            shot.damage = 1;
            shot.speed = 3.1f;
            shot.Launch(direction);
        }
    }

    void FireVolley()
    {
        var aim = Vector2.right;
        if (player != null)
            aim = (Vector2)player.position - body.position;
        if (aim.sqrMagnitude < 0.0001f)
            aim = Vector2.right;
        aim.Normalize();
        for (var i = -1; i <= 1; i++)
        {
            var direction = Rotate(aim, i * 16f);
            var origin = (Vector2)transform.position + direction * 1.1f;
            var shot = Instantiate(projectilePrefab, origin, Quaternion.identity);
            shot.damage = 1;
            shot.speed = 6.2f;
            shot.Launch(direction);
        }
    }

    static Vector2 Rotate(Vector2 direction, float degrees)
    {
        var radians = degrees * Mathf.Deg2Rad;
        var cos = Mathf.Cos(radians);
        var sin = Mathf.Sin(radians);
        return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
    }

    void OnCollisionStay2D(Collision2D other)
    {
        if (!dashing || !CanAct)
            return;
        if (other.collider.GetComponent<PlayerController>() == null)
            return;
        var target = other.collider.GetComponent<Health>();
        if (target == null)
            return;
        target.Damage(2, transform.position);
        dashing = false;
    }
}
