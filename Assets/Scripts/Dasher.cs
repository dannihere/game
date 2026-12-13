using UnityEngine;

public class Dasher : Enemy
{
    public int touchDamage = 1;
    public float touchInterval = 0.7f;
    public int chains = 1;

    float touchWait;
    float stateWait;
    int phase;
    int chained;
    Vector2 dashDir;

    protected override void FixedUpdate()
    {
        if (TakeKnockback())
            return;
        if (!CanAct || phase == 1)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        if (phase == 2)
        {
            body.linearVelocity = dashDir * 12f * SlowScale;
            return;
        }

        var delta = (Vector2)player.position - body.position;
        if (delta.magnitude < 3.1f)
        {
            phase = 1;
            stateWait = 0.42f;
            body.linearVelocity = Vector2.zero;
            return;
        }

        body.linearVelocity = delta.normalized * speed * SlowScale;
    }

    void Update()
    {
        if (touchWait > 0f)
            touchWait -= Time.deltaTime;
        if (phase == 0 || stateWait <= 0f)
        {
            if (phase != 0)
                stateWait -= Time.deltaTime;
        }
        else
            stateWait -= Time.deltaTime;

        if (!CanAct)
            return;

        if (phase == 1 && stateWait <= 0f)
        {
            var delta = (Vector2)player.position - body.position;
            dashDir = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right;
            phase = 2;
            stateWait = 0.24f;
            var look = GetComponentInChildren<BodyLook>();
            if (look != null)
                look.Flash();
        }
        else if (phase == 2 && stateWait <= 0f)
        {
            chained++;
            if (chained < chains)
            {
                phase = 1;
                stateWait = 0.22f;
            }
            else
            {
                chained = 0;
                phase = 0;
                stateWait = 0.85f;
            }
        }
    }

    void OnCollisionStay2D(Collision2D other)
    {
        if (!CanAct || touchWait > 0f || phase != 2)
            return;
        if (other.collider.GetComponent<PlayerController>() == null)
            return;
        var target = other.collider.GetComponent<Health>();
        if (target == null)
            return;
        target.Damage(touchDamage, transform.position);
        touchWait = touchInterval;
    }
}
