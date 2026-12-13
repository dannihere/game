using UnityEngine;

public class MeleeEnemy : Enemy
{
    public int touchDamage = 1;
    public float touchInterval = 0.65f;

    float hurtWait;

    protected override void FixedUpdate()
    {
        if (TakeKnockback())
            return;
        if (!CanAct)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        var direction = ((Vector2)player.position - body.position).normalized;
        body.linearVelocity = direction * speed * SlowScale;
    }

    void Update()
    {
        if (hurtWait > 0f)
            hurtWait -= Time.deltaTime;
    }

    void OnCollisionStay2D(Collision2D other)
    {
        if (!CanAct || hurtWait > 0f)
            return;
        if (other.collider.GetComponent<PlayerController>() == null)
            return;

        var target = other.collider.GetComponent<Health>();
        if (target == null)
            return;

        target.Damage(touchDamage, transform.position);
        hurtWait = touchInterval;
    }
}
