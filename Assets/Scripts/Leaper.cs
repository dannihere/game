using UnityEngine;

public class Leaper : Enemy
{
    public int touchDamage = 1;
    public float touchInterval = 0.75f;

    float touchWait;
    float stateWait = 0.6f;
    int phase;
    Vector2 landing;

    protected override void FixedUpdate()
    {
        if (TakeKnockback())
            return;
        if (!CanAct || phase != 2)
        {
            body.linearVelocity = phase == 1 ? Vector2.zero : body.linearVelocity;
            if (!CanAct || phase == 1)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
        }

        if (phase == 2)
        {
            var to = landing - body.position;
            body.linearVelocity = to.sqrMagnitude < 0.04f ? Vector2.zero : to.normalized * 14f * SlowScale;
            return;
        }

        var delta = (Vector2)player.position - body.position;
        body.linearVelocity = delta.sqrMagnitude > 0.0001f ? delta.normalized * speed * SlowScale : Vector2.zero;
    }

    void Update()
    {
        if (touchWait > 0f)
            touchWait -= Time.deltaTime;
        if (stateWait > 0f)
            stateWait -= Time.deltaTime;
        if (!CanAct)
            return;

        if (phase == 0 && stateWait <= 0f)
        {
            var delta = (Vector2)player.position - body.position;
            if (delta.magnitude > 5.5f)
                return;
            landing = player.position;
            phase = 1;
            stateWait = 0.38f;
            var look = GetComponentInChildren<BodyLook>();
            if (look != null)
                look.Flash();
        }
        else if (phase == 1 && stateWait <= 0f)
        {
            phase = 2;
            stateWait = 0.28f;
        }
        else if (phase == 2 && stateWait <= 0f)
        {
            phase = 0;
            stateWait = 1.05f;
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
