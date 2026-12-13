using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    public float speed = 3.5f;
    public int damage = 1;
    public float life = 4f;

    public bool FromPlayer => fromPlayer;
    public bool Bomb => bomb;

    Rigidbody2D body;
    WeaponUser user;
    bool fromPlayer;
    bool bomb;
    bool pierce;
    bool turned;
    float explosionRadius;
    bool spent;
    Health skipped;
    readonly HashSet<Health> pierced = new HashSet<Health>();

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.linearDamping = 0f;
        body.angularDamping = 0f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.mass = 0.05f;
    }

    public void Launch(Vector2 direction)
    {
        fromPlayer = false;
        bomb = false;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;
        direction = direction.normalized;
        body.linearVelocity = direction * speed;
        transform.right = direction;
        Dress(false);
    }

    public void LaunchPlayer(WeaponUser owner, Vector2 direction, int baseDamage, float shotSpeed, bool explode, float radius, float seconds, bool piercing = false)
    {
        user = owner;
        fromPlayer = true;
        bomb = explode;
        pierce = piercing;
        pierced.Clear();
        damage = baseDamage;
        explosionRadius = radius;
        life = seconds;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;
        direction = direction.normalized;
        var layer = LayerMask.NameToLayer("PlayerShot");
        if (layer >= 0)
            gameObject.layer = layer;
        var collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.isTrigger = true;
        body.linearVelocity = direction * shotSpeed;
        transform.right = direction;
        Dress(explode);
    }

    void Dress(bool explode)
    {
        var view = GetComponent<SpriteRenderer>();
        if (view == null)
            return;
        if (!fromPlayer)
        {
            view.sprite = PixelArt.Bolt();
            view.color = Palette.Ranged;
            transform.localScale = Vector3.one * 0.8f;
            return;
        }
        view.sprite = explode ? PixelArt.Load("bomb_f0") : PixelArt.Arrow();
        view.color = explode ? Palette.Ranged : Palette.Accent;
    }

    public float Speed => body != null ? body.linearVelocity.magnitude : 0f;

    void Update()
    {
        if (body.linearVelocity.sqrMagnitude > 0.01f)
            transform.right = body.linearVelocity;

        life -= Time.deltaTime;
        if (life > 0f || spent)
            return;
        if (fromPlayer && bomb)
            Detonate();
        else
            Destroy(gameObject);
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        if (fromPlayer || spent)
            return;
        if (other.collider.GetComponent<Enemy>() != null)
            return;

        var player = other.collider.GetComponent<PlayerController>();
        if (player != null)
        {
            var health = other.collider.GetComponent<Health>();
            if (health != null)
                health.Damage(damage, transform.position);
        }

        spent = true;
        Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!fromPlayer || spent)
            return;

        var enemy = other.GetComponent<Enemy>();
        var wall = user != null && other.gameObject.layer == user.WallLayer;
        if (enemy == null && !wall)
            return;

        if (bomb)
        {
            Detonate();
            return;
        }

        var hit = enemy != null ? other.GetComponent<Health>() : null;
        if (hit != null && hit == skipped)
            return;

        var ownerBuild = user != null ? user.GetComponent<RunBuild>() : null;
        if (ownerBuild != null && ownerBuild.ReturnShot && !pierce && enemy != null && !turned)
        {
            turned = true;
            skipped = hit;
            if (user != null)
                user.Strike(hit, damage, transform.position, true);
            body.linearVelocity = -body.linearVelocity;
            return;
        }

        if (pierce && enemy != null)
        {
            var target = other.GetComponent<Health>();
            if (target == null || !pierced.Add(target))
                return;
            if (user != null)
                user.Strike(target, damage, transform.position, true);
            return;
        }

        if (wall)
        {
            spent = true;
            Destroy(gameObject);
            return;
        }

        spent = true;
        if (user != null)
            user.Strike(other.GetComponent<Health>(), damage, transform.position, true);
        Destroy(gameObject);
    }

    void Detonate()
    {
        if (spent)
            return;
        spent = true;
        if (user != null)
            user.Explode(transform.position, damage, explosionRadius);
        Destroy(gameObject);
    }
}
