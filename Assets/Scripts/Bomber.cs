using UnityEngine;

public class Bomber : Enemy
{
    public float blastRadius = 1.55f;
    public int blastDamage = 2;

    float fuse = -1f;
    bool blown;
    Transform fuseBody;
    Vector3 fuseScale;

    protected override void FixedUpdate()
    {
        if (TakeKnockback())
            return;
        if (!CanAct || fuse >= 0f)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        var delta = (Vector2)player.position - body.position;
        if (delta.magnitude < 1.15f)
        {
            fuse = 0.95f;
            body.linearVelocity = Vector2.zero;
            fuseBody = transform.Find("Body");
            if (fuseBody != null)
                fuseScale = fuseBody.localScale;
            return;
        }

        body.linearVelocity = delta.normalized * speed * SlowScale;
    }

    void Update()
    {
        if (fuse < 0f || blown || !CanAct)
            return;
        fuse -= Time.deltaTime;
        var look = GetComponentInChildren<BodyLook>();
        if (look != null)
            look.Flash();
        if (fuseBody != null)
            fuseBody.localScale = fuseScale * (1f + 0.3f * Mathf.PingPong(Time.time * 7f, 1f));
        if (fuse > 0f)
            return;
        Blow();
    }

    void Blow()
    {
        if (blown)
            return;
        blown = true;
        var feel = FindAnyObjectByType<Feel>();
        if (feel != null)
        {
            feel.Burst(transform.position);
            feel.PlayHit();
        }

        var hits = Physics2D.OverlapCircleAll(transform.position, blastRadius);
        for (var i = 0; i < hits.Length; i++)
        {
            if (hits[i].GetComponent<PlayerController>() == null)
                continue;
            var target = hits[i].GetComponent<Health>();
            if (target != null)
                target.Damage(blastDamage, transform.position);
        }

        if (health != null && health.IsAlive)
            health.Damage(99, transform.position);
    }
}
