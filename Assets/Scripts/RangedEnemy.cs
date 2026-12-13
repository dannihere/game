using UnityEngine;

public class RangedEnemy : Enemy
{
    public float preferredDistance = 4.2f;
    public float shootInterval = 1.35f;
    public Projectile projectilePrefab;
    public int shotDamage = 1;
    public int burstCount = 1;

    float shootWait = 0.75f;
    int burstLeft;
    float burstGap;

    protected override void FixedUpdate()
    {
        if (TakeKnockback())
            return;
        if (!CanAct)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        var delta = (Vector2)player.position - body.position;
        var distance = delta.magnitude;
        var direction = delta / Mathf.Max(distance, 0.001f);

        if (distance < preferredDistance - 1f)
            body.linearVelocity = -direction * speed * SlowScale;
        else if (distance > preferredDistance + 1f)
            body.linearVelocity = direction * speed * SlowScale;
        else
            body.linearVelocity = Vector2.zero;
    }

    void Update()
    {
        if (burstGap > 0f)
        {
            burstGap -= Time.deltaTime;
            if (burstGap <= 0f && burstLeft > 0 && CanAct && projectilePrefab != null)
                ShootOne();
            return;
        }

        if (shootWait > 0f)
            shootWait -= Time.deltaTime;
        if (!CanAct || shootWait > 0f || projectilePrefab == null)
            return;

        var delta = (Vector2)player.position - body.position;
        var distance = delta.magnitude;
        if (distance < preferredDistance - 1.4f || distance > preferredDistance + 1.6f)
            return;

        shootWait = shootInterval;
        burstLeft = Mathf.Max(1, burstCount);
        ShootOne();
    }

    void ShootOne()
    {
        burstLeft--;
        if (burstLeft > 0)
            burstGap = 0.12f;
        var delta = (Vector2)player.position - body.position;
        if (delta.sqrMagnitude < 0.0001f)
            delta = Vector2.right;
        var origin = (Vector2)transform.position + delta.normalized * 0.85f;
        var shot = Instantiate(projectilePrefab, origin, Quaternion.identity);
        shot.damage = shotDamage;
        shot.Launch(delta);
    }
}
