using UnityEngine;

public enum NodeKind
{
    Fight,
    Shop,
    Boss
}

public enum EnemyKind
{
    Chaser,
    Skirmisher,
    Shooter,
    Volley,
    Dasher,
    Leaper,
    Summoner,
    Bomber,
    Mite,
    Boss
}

public class RoomRoute : MonoBehaviour
{
    public GameObject bodyPrefab;
    public Projectile projectilePrefab;
    public Coin coinPrefab;
    public RoomLayout layout;
    public RoomDoor door;

    public int Index { get; private set; }
    public int Count => 9;
    public NodeKind Kind { get; private set; }
    public bool Started { get; private set; }

    public void Begin()
    {
        if (Started)
            return;
        Started = true;
        Index = 0;
        Load();
    }

    public void Advance()
    {
        if (Index >= Count - 1)
            return;
        Index++;
        Load();
    }

    public void OpenDoor()
    {
        if (door != null)
            door.gameObject.SetActive(true);
    }

    public void CloseDoor()
    {
        if (door != null)
            door.gameObject.SetActive(false);
    }

    public Enemy Mite(Vector2 pos)
    {
        return Make(EnemyKind.Mite, pos, false);
    }

    void Load()
    {
        CloseDoor();
        ClearActors();
        Kind = KindOf(Index);
        if (layout != null)
            layout.Apply(ShapeOf(Index));
        PlacePlayer();
        if (Kind == NodeKind.Shop)
            SpawnMerchant();
        else
            Spawn(Index);
        var feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.PrepareActors();
    }

    static NodeKind KindOf(int index)
    {
        if (index == 8)
            return NodeKind.Boss;
        if (index == 2 || index == 5)
            return NodeKind.Shop;
        return NodeKind.Fight;
    }

    static RoomShape ShapeOf(int index)
    {
        if (index == 1 || index == 6)
            return RoomShape.Corridor;
        if (index == 3 || index == 7)
            return RoomShape.Obstacle;
        return RoomShape.Hall;
    }

    void Spawn(int index)
    {
        switch (index)
        {
            case 0:
                Make(EnemyKind.Chaser, new Vector2(1.8f, 2.3f), false);
                Make(EnemyKind.Chaser, new Vector2(3.4f, -1.8f), false);
                Make(EnemyKind.Shooter, new Vector2(5.6f, 1.2f), false);
                break;
            case 1:
                Make(EnemyKind.Chaser, new Vector2(-1.2f, 0.35f), false);
                Make(EnemyKind.Skirmisher, new Vector2(1.4f, -0.3f), false);
                Make(EnemyKind.Dasher, new Vector2(3.2f, 0.25f), false);
                Make(EnemyKind.Shooter, new Vector2(5.2f, -0.2f), false);
                break;
            case 3:
                Make(EnemyKind.Chaser, new Vector2(-3.4f, 2.2f), false);
                Make(EnemyKind.Dasher, new Vector2(3.2f, 2.3f), false);
                Make(EnemyKind.Volley, new Vector2(0.2f, -2.6f), false);
                Make(EnemyKind.Leaper, new Vector2(-3.6f, -2.1f), false);
                Make(EnemyKind.Bomber, new Vector2(3.8f, -1.8f), false);
                break;
            case 4:
                Make(EnemyKind.Summoner, new Vector2(1.6f, 2.2f), false);
                Make(EnemyKind.Volley, new Vector2(3.6f, -1.6f), false);
                Make(EnemyKind.Shooter, new Vector2(-3.2f, -2f), true);
                Make(EnemyKind.Chaser, new Vector2(-3.4f, 1.5f), false);
                Make(EnemyKind.Chaser, new Vector2(2.6f, 0.2f), false);
                break;
            case 6:
                Make(EnemyKind.Dasher, new Vector2(-2.2f, 0.35f), false);
                Make(EnemyKind.Dasher, new Vector2(1.8f, -0.3f), false);
                Make(EnemyKind.Dasher, new Vector2(4.4f, 0.25f), true);
                Make(EnemyKind.Leaper, new Vector2(-4.6f, -0.2f), false);
                Make(EnemyKind.Chaser, new Vector2(6.3f, -0.15f), false);
                break;
            case 7:
                Make(EnemyKind.Bomber, new Vector2(-3.6f, 2.2f), false);
                Make(EnemyKind.Bomber, new Vector2(3.5f, -2.1f), false);
                Make(EnemyKind.Bomber, new Vector2(3.8f, 2.3f), true);
                Make(EnemyKind.Chaser, new Vector2(-3.8f, -2.2f), false);
                Make(EnemyKind.Leaper, new Vector2(-0.2f, 3.1f), false);
                break;
            case 8:
                Make(EnemyKind.Boss, new Vector2(2.4f, 0f), false);
                break;
        }
    }

    Enemy Make(EnemyKind kind, Vector2 pos, bool elite)
    {
        if (bodyPrefab == null)
            return null;
        var go = Instantiate(bodyPrefab, pos, Quaternion.identity);
        go.name = elite ? kind + " Elite" : kind.ToString();
        var layer = LayerMask.NameToLayer("Enemy");
        if (layer >= 0)
            go.layer = layer;

        Enemy enemy;
        var hp = 2;
        var gold = 4;
        var color = Palette.Melee;
        var bodyScale = 1.35f;
        switch (kind)
        {
            case EnemyKind.Skirmisher:
                var fast = go.AddComponent<MeleeEnemy>();
                fast.speed = 4.3f;
                fast.touchInterval = 0.48f;
                fast.touchDamage = elite ? 2 : 1;
                enemy = fast;
                color = Color.Lerp(Palette.Melee, Palette.Ink, 0.35f);
                bodyScale = 0.95f;
                gold = 3;
                break;
            case EnemyKind.Shooter:
                var shot = go.AddComponent<RangedEnemy>();
                shot.projectilePrefab = projectilePrefab;
                shot.shotDamage = elite ? 2 : 1;
                shot.burstCount = elite ? 2 : 1;
                shot.speed = 2.1f;
                enemy = shot;
                color = Palette.Ranged;
                bodyScale = 1.3f;
                gold = 6;
                break;
            case EnemyKind.Volley:
                var volley = go.AddComponent<RangedEnemy>();
                volley.projectilePrefab = projectilePrefab;
                volley.burstCount = 3;
                volley.shootInterval = 1.7f;
                volley.shotDamage = elite ? 2 : 1;
                if (elite)
                    volley.burstCount += 1;
                volley.speed = 1.8f;
                enemy = volley;
                color = Color.Lerp(Palette.Ranged, Palette.Accent, 0.25f);
                bodyScale = 1.45f;
                gold = 6;
                hp = 3;
                break;
            case EnemyKind.Dasher:
                var dash = go.AddComponent<Dasher>();
                dash.speed = 2.2f;
                dash.touchDamage = elite ? 2 : 1;
                dash.chains = elite ? 2 : 1;
                enemy = dash;
                color = Color.Lerp(Palette.Melee, Palette.Shadow, 0.25f);
                bodyScale = 1.3f;
                break;
            case EnemyKind.Leaper:
                var leap = go.AddComponent<Leaper>();
                leap.speed = 2f;
                leap.touchDamage = elite ? 2 : 1;
                enemy = leap;
                color = Color.Lerp(Palette.Melee, Palette.Ranged, 0.45f);
                bodyScale = 1.35f;
                break;
            case EnemyKind.Summoner:
                var summon = go.AddComponent<Summoner>();
                summon.speed = 1.5f;
                enemy = summon;
                color = Color.Lerp(Palette.Ink, Palette.Melee, 0.4f);
                bodyScale = 1.4f;
                hp = 3;
                gold = 6;
                break;
            case EnemyKind.Bomber:
                var bomb = go.AddComponent<Bomber>();
                bomb.speed = 3.1f;
                bomb.blastDamage = elite ? 3 : 2;
                enemy = bomb;
                color = Palette.Accent;
                bodyScale = 1.3f;
                hp = 3;
                gold = 5;
                break;
            case EnemyKind.Mite:
                var mite = go.AddComponent<MeleeEnemy>();
                mite.speed = 3.5f;
                mite.touchDamage = 1;
                mite.touchInterval = 0.7f;
                enemy = mite;
                color = Color.Lerp(Palette.Melee, Palette.Ink, 0.2f);
                bodyScale = 0.72f;
                hp = 1;
                gold = 1;
                break;
            case EnemyKind.Boss:
                var boss = go.AddComponent<BossEnemy>();
                boss.projectilePrefab = projectilePrefab;
                boss.speed = 1.45f;
                enemy = boss;
                color = Palette.Ink;
                bodyScale = 1f;
                hp = 26;
                gold = 8;
                go.transform.localScale = Vector3.one * 2.05f;
                break;
            default:
                var chase = go.AddComponent<MeleeEnemy>();
                chase.speed = 2.5f;
                chase.touchDamage = elite ? 2 : 1;
                enemy = chase;
                break;
        }

        if (elite)
        {
            hp = 6;
            gold = 12;
            go.transform.localScale *= 1.38f;
        }
        enemy.Elite = elite;

        var health = go.GetComponent<Health>();
        if (health != null)
            health.SetMax(hp, true);
        enemy.gold = gold;
        enemy.coinPrefab = coinPrefab;
        Paint(go, kind, color, bodyScale, elite || kind == EnemyKind.Boss);
        if (elite)
        {
            var feel = FindAnyObjectByType<Feel>();
            if (feel != null)
                feel.FloatText(pos, "精英", Palette.Accent, 5f);
        }
        if (kind == EnemyKind.Summoner)
            ((Summoner)enemy).SpawnNow();
        return enemy;
    }

    static void Paint(GameObject go, EnemyKind kind, Color color, float bodyScale, bool accentMark)
    {
        var body = go.transform.Find("Body");
        if (body == null)
            return;
        PixelArt.DressEnemy(kind, body);
        var mark = body.Find("Mark");
        if (mark == null)
            return;
        var markRenderer = mark.GetComponent<SpriteRenderer>();
        if (markRenderer != null)
        {
            markRenderer.enabled = accentMark;
            markRenderer.sprite = PixelArt.Ring();
            markRenderer.color = new Color(1f, 0.78f, 0.3f, 0.85f);
            markRenderer.sortingOrder = 9;
            var shrink = 1f / Mathf.Max(0.01f, Mathf.Abs(body.localScale.x));
            mark.localPosition = new Vector3(0f, -0.48f * shrink, 0f);
            mark.localScale = new Vector3(1.5f * shrink, 0.6f * shrink, 1f);
        }
    }

    void ClearActors()
    {
        var enemies = FindObjectsByType<Enemy>();
        for (var i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null)
                Destroy(enemies[i].gameObject);
        }
        var shots = FindObjectsByType<Projectile>();
        for (var i = 0; i < shots.Length; i++)
        {
            if (shots[i] != null)
                Destroy(shots[i].gameObject);
        }
        var merchants = FindObjectsByType<Merchant>();
        for (var i = 0; i < merchants.Length; i++)
        {
            if (merchants[i] != null)
                Destroy(merchants[i].gameObject);
        }
        var pickups = FindObjectsByType<Pickup>();
        for (var i = 0; i < pickups.Length; i++)
        {
            if (pickups[i] != null)
                Destroy(pickups[i].gameObject);
        }
    }

    void SpawnMerchant()
    {
        var go = new GameObject("Merchant");
        go.transform.position = new Vector3(1.4f, 0.2f, 0f);
        var view = go.AddComponent<SpriteRenderer>();
        view.sprite = PixelArt.Load("doc_idle_anim_f0");
        view.color = Color.white;
        view.sortingOrder = 8;
        go.transform.localScale = Vector3.one * 2.2f;
        go.AddComponent<Merchant>();
        PixelArt.DressMerchant(go.transform);
        var feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.FloatText(go.transform.position + Vector3.up * 0.9f, "商人", Palette.Ink, 6f);
    }

    void PlacePlayer()
    {
        var player = GameObject.Find("Player");
        if (player == null)
            return;
        var x = ShapeOf(Index) == RoomShape.Corridor ? -5.6f : -3.4f;
        player.transform.position = new Vector3(x, 0f, 0f);
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = new Vector2(x, 0f);
            body.linearVelocity = Vector2.zero;
        }
        var knock = player.GetComponent<Knockback>();
        if (knock != null)
            knock.Apply(Vector2.up, 1f, 0f);
        var control = player.GetComponent<PlayerController>();
        if (control != null)
            control.GuardEntry(1.8f);
        var build = player.GetComponent<RunBuild>();
        if (build != null)
            build.EnteredRoom();
    }
}
