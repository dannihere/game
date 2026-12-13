using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public abstract class Enemy : MonoBehaviour
{
    public float speed = 2.4f;
    public int gold = 4;
    public bool Elite;
    public Coin coinPrefab;

    public float SlowScale
    {
        get
        {
            var mark = GetComponent<Slow>();
            return mark == null ? 1f : mark.Scale;
        }
    }

    public void SlowDown(float seconds)
    {
        var mark = GetComponent<Slow>();
        if (mark == null)
            mark = gameObject.AddComponent<Slow>();
        mark.Apply(seconds);
    }

    protected Rigidbody2D body;
    protected Health health;
    protected Transform player;
    protected GameLoop loop;
    protected Knockback knock;
    bool reportedDeath;

    public bool IsTargetable => health != null && health.IsAlive;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        loop = FindAnyObjectByType<GameLoop>();

        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.linearDamping = 0f;
        body.angularDamping = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.mass = 3f;

        if (loop != null)
            loop.RegisterEnemy();
    }

    protected virtual void OnEnable()
    {
        health.Died += OnDied;
    }

    protected virtual void OnDisable()
    {
        health.Died -= OnDied;
    }

    protected virtual void Start()
    {
        var found = GameObject.Find("Player");
        if (found != null)
            player = found.transform;
    }

    protected bool CanAct =>
        loop != null &&
        loop.State == RunState.Running &&
        player != null &&
        health.IsAlive;

    protected bool TakeKnockback()
    {
        if (knock == null)
            knock = GetComponent<Knockback>();
        if (knock == null || !knock.Active)
            return false;
        body.linearVelocity = knock.Velocity;
        return true;
    }

    void LateUpdate()
    {
        if (player == null || health == null || !health.IsAlive)
            return;
        var bodyView = transform.Find("Body");
        if (bodyView == null)
            return;
        var view = bodyView.GetComponent<SpriteRenderer>();
        if (view == null)
            return;
        var delta = (Vector2)player.position - (Vector2)transform.position;
        if (Mathf.Abs(delta.x) < 0.05f)
            return;
        view.flipX = delta.x > 0f;
    }

    protected virtual void FixedUpdate()
    {
        if (TakeKnockback())
            return;
        if (!CanAct)
            body.linearVelocity = Vector2.zero;
    }

    void OnDied()
    {
        if (reportedDeath)
            return;
        reportedDeath = true;
        var paid = gold;
        var build = FindAnyObjectByType<RunBuild>();
        if (build != null)
            paid += build.BonusGold;
        if (coinPrefab != null && paid > 0)
        {
            var coin = Instantiate(coinPrefab, transform.position, Quaternion.identity);
            coin.SetValue(paid);
        }
        if (Elite && build != null && build.EliteCoin > 0 && coinPrefab != null)
        {
            var extra = Instantiate(coinPrefab, transform.position + Vector3.right * 0.4f, Quaternion.identity);
            extra.SetValue(build.EliteCoin);
        }
        if (loop != null)
            loop.NotifyEnemyDied();
        Sprite dropSprite = null;
        if (coinPrefab != null)
        {
            var view = coinPrefab.GetComponent<SpriteRenderer>();
            if (view == null)
                view = coinPrefab.GetComponentInChildren<SpriteRenderer>();
            if (view != null)
                dropSprite = view.sprite;
        }
        Loot.Drop(transform.position, this is BossEnemy ? EnemyKind.Boss : EnemyKind.Chaser, Elite, dropSprite, build);

        var collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.enabled = false;

        var look = GetComponentInChildren<BodyLook>();
        if (look != null)
            look.Shrink();
        StartCoroutine(Remove());
    }

    System.Collections.IEnumerator Remove()
    {
        yield return new WaitForSecondsRealtime(0.2f);
        Destroy(gameObject);
    }
}
