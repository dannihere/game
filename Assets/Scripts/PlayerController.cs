using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;
    public float dodgeSpeed = 15f;
    public float dodgeDuration = 0.14f;
    public float dodgeCooldown = 0.45f;
    public SpriteRenderer bodySprite;

    public bool IsDodging { get; private set; }
    public Vector2 Facing { get; private set; } = Vector2.right;

    Rigidbody2D body;
    Health health;
    GameplayInput input;
    GameLoop loop;
    Feel feel;
    Knockback knock;
    BodyLook look;
    RunBuild build;
    SpriteRenderer mark;
    float dodgeLeft;
    float dodgeWait;
    float entryGuard;
    float lungeLeft;
    Vector2 lungeVelocity;
    Vector2 dodgeDirection;
    bool dodgeAfterHitStop;
    readonly HashSet<Health> ghostHits = new HashSet<Health>();

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        input = GetComponent<GameplayInput>();
        loop = FindAnyObjectByType<GameLoop>();
        feel = FindAnyObjectByType<Feel>();
        knock = GetComponent<Knockback>();
        look = GetComponentInChildren<BodyLook>();
        build = GetComponent<RunBuild>();

        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.linearDamping = 0f;
        body.angularDamping = 0f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void OnEnable()
    {
        health.Died += OnDied;
        if (loop != null)
            loop.StateChanged += OnState;
    }

    void OnDisable()
    {
        health.Died -= OnDied;
        if (loop != null)
            loop.StateChanged -= OnState;
    }

    void Start()
    {
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
        if (knock == null)
            knock = GetComponent<Knockback>();
        if (look == null)
            look = GetComponentInChildren<BodyLook>();
        if (build == null)
            build = GetComponent<RunBuild>();
        if (GetComponent<ClassKit>() == null)
            gameObject.AddComponent<ClassKit>();
        var bodyView = transform.Find("Body");
        if (bodyView != null)
        {
            var markView = bodyView.Find("Mark");
            if (markView != null)
                mark = markView.GetComponent<SpriteRenderer>();
        }
    }

    void Update()
    {
        var running = loop != null && loop.State == RunState.Running;
        if (entryGuard > 0f)
            entryGuard -= Time.deltaTime;
        health.Invulnerable = IsDodging || !running || entryGuard > 0f;

        dodgeWait -= Time.deltaTime;
        dodgeLeft -= Time.deltaTime;
        if (dodgeLeft <= 0f)
            IsDodging = false;

        if (dodgeAfterHitStop && (feel == null || !feel.Stopping))
        {
            dodgeAfterHitStop = false;
            BeginDodge();
        }

        if (look != null)
        {
            look.Faded = IsDodging;
            var move = input != null ? input.Move : Vector2.zero;
            var lean = IsDodging || move.sqrMagnitude < 0.01f ? 0f : -move.x * 7f;
            look.Lean(lean);
        }
        if (bodySprite != null)
            bodySprite.flipX = Facing.x < -0.05f;

        if (mark != null)
        {
            var armed = build != null && build.DodgeArmed;
            var rim = armed ? Palette.Accent : Palette.PlayerMark;
            rim.a = armed ? 0.9f : 0f;
            mark.color = rim;
        }
        EnsureShield();
        if (shield != null)
            shield.enabled = build != null && build.GuardFull;
    }

    SpriteRenderer shield;

    void EnsureShield()
    {
        if (shield != null)
            return;
        var go = new GameObject("Shield");
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * 1.45f;
        shield = go.AddComponent<SpriteRenderer>();
        shield.sprite = PixelArt.Ring();
        var ink = Palette.Ink;
        ink.a = 0.28f;
        shield.color = ink;
        shield.sortingOrder = 11;
        shield.enabled = false;
    }

    void OnState(RunState state)
    {
        health.Invulnerable = IsDodging || state != RunState.Running;
    }

    public void Lunge(Vector2 direction, float speed, float duration)
    {
        if (direction.sqrMagnitude < 0.0001f)
            direction = Facing;
        lungeVelocity = direction.normalized * speed;
        lungeLeft = duration;
    }

    public void GuardEntry(float seconds)
    {
        if (seconds > entryGuard)
            entryGuard = seconds;
    }

    public void Face(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.0001f)
            Facing = direction.normalized;
    }

    void FixedUpdate()
    {
        if (loop == null || loop.State != RunState.Running)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        if (knock != null && knock.Active)
        {
            body.linearVelocity = knock.Velocity;
            return;
        }

        if (lungeLeft > 0f)
        {
            lungeLeft -= Time.fixedDeltaTime;
            body.linearVelocity = lungeVelocity;
            return;
        }

        if (IsDodging)
        {
            var reach = build != null ? build.DodgeReach : 1f;
            body.linearVelocity = dodgeDirection * dodgeSpeed * reach;
            if (build != null && build.GhostHurt)
                HurtGhost();
            return;
        }

        var move = input != null ? input.Move : Vector2.zero;
        if (move.sqrMagnitude > 0.01f)
        {
            var direction = move.normalized;
            Facing = direction;
            var speed = moveSpeed * (build != null ? build.MoveMultiplier : 1f);
            body.linearVelocity = direction * speed;
        }
        else
        {
            body.linearVelocity = Vector2.zero;
        }
    }

    public void Dodge()
    {
        if (loop == null || loop.State != RunState.Running)
            return;
        if (feel != null && feel.HoldTime)
            return;
        if (feel != null && feel.Stopping)
        {
            dodgeAfterHitStop = true;
            return;
        }

        BeginDodge();
    }

    void BeginDodge()
    {
        if (knock != null && knock.Active)
            return;
        if (dodgeWait > 0f || IsDodging)
            return;

        ghostHits.Clear();
        var move = input != null ? input.Move : Vector2.zero;
        dodgeDirection = move.sqrMagnitude > 0.01f ? move.normalized : Facing;
        Facing = dodgeDirection;
        IsDodging = true;
        dodgeLeft = dodgeDuration;
        var dodgeScale = build != null ? build.DodgeCooldownMultiplier : 1f;
        dodgeWait = dodgeCooldown * dodgeScale;
        if (build != null)
            build.ArmDodgeDouble();
        if (feel != null && spriteForGhost() != null)
            feel.Ghost(transform.position, spriteForGhost().sprite, Palette.Player, spriteForGhost().transform.lossyScale);
        if (feel != null)
            feel.PlayDodge();
    }

    void HurtGhost()
    {
        var hits = Physics2D.OverlapCircleAll(transform.position, 0.55f);
        for (var i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponent<Enemy>();
            var target = hits[i].GetComponent<Health>();
            if (enemy == null || target == null || !target.IsAlive || !ghostHits.Add(target))
                continue;
            target.Damage(1, transform.position);
        }
    }

    SpriteRenderer spriteForGhost()
    {
        if (bodySprite != null)
            return bodySprite;
        return look != null ? look.sprite : null;
    }

    void OnDied()
    {
        if (loop != null)
            loop.NotifyPlayerDied();
        body.linearVelocity = Vector2.zero;
    }
}
