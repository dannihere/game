using UnityEngine;

public class CombatFeedback : MonoBehaviour
{
    public float knockSpeed = 9f;
    public float knockTime = 0.14f;

    Health health;
    Knockback knock;
    BodyLook look;
    Feel feel;
    PlayerController player;

    void Awake()
    {
        health = GetComponent<Health>();
        knock = GetComponent<Knockback>();
        look = GetComponent<BodyLook>();
        if (look == null)
            look = GetComponentInChildren<BodyLook>();
        player = GetComponent<PlayerController>();
        feel = FindAnyObjectByType<Feel>();
        if (player != null)
        {
            knockSpeed = 7f;
            knockTime = 0.12f;
        }
    }

    void OnEnable()
    {
        if (health != null)
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }
    }

    void OnDisable()
    {
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }
    }

    void OnDamaged(int amount, Vector2 source)
    {
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();

        var point = (Vector2)transform.position;
        if (health != null && health.LastBlocked)
        {
            if (look != null)
                look.Flash();
            if (feel != null)
            {
                feel.FloatText(point, "挡", Palette.Player, 5.5f);
                feel.Shake(0.08f);
            }
            var build = GetComponent<RunBuild>();
            if (build != null)
            {
                build.NoteBlock();
                if (build.Thorns)
                    PulseThorns(point);
            }
            return;
        }

        var away = point - source;
        var scale = health != null ? health.KnockScale : 1f;
        if (health != null)
            health.KnockScale = 1f;
        if (knock != null)
            knock.Apply(away, knockSpeed * scale, knockTime);
        if (look != null)
            look.Flash();

        var againstPlayer = player != null;
        if (feel == null)
            return;

        feel.HitStop();
        feel.Shake(againstPlayer ? 0.22f : shakeForceSafe());
        feel.Burst(point);
        feel.Number(point, amount, againstPlayer, health != null && health.LastCrit);
        if (againstPlayer)
            feel.PlayHurt();
        else
            feel.PlayHit();
    }

    void PulseThorns(Vector2 point)
    {
        var hits = Physics2D.OverlapCircleAll(point, 1.35f);
        for (var i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponent<Enemy>();
            var body = hits[i].GetComponent<Health>();
            if (enemy == null || body == null || !body.IsAlive)
                continue;
            body.Damage(1, point);
        }
    }

    float shakeForceSafe()
    {
        return feel != null ? feel.shakeForce : 0.16f;
    }

    void OnDied()
    {
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.PlayDeath();
        if (player != null && look != null)
            look.Shrink();

        var collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;
    }
}
