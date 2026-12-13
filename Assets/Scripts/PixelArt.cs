using System.Collections.Generic;
using UnityEngine;

// 真素材：0x72 的 16x16 Dungeon Tileset II（CC0），图在 Resources/Dungeon。
// 角色、怪、地板、墙、道具都用这里；刀光和圆环换成硬边像素，不再用平滑的墨线。
// 缓存里的贴图在退出 Play 时会失效，用 AutoStaticsCleanup 让静态字段在退出后归零，下次重进自动重建。
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public static partial class PixelArt
{
    public const float Ppu = 16f;

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Sprite slash;
    static Sprite ring;
    static Sprite soft;
    static Sprite bolt;

    struct Actor
    {
        public string name;
        public float height;

        public Actor(string name, float height)
        {
            this.name = name;
            this.height = height;
        }
    }

    static Actor ActorFor(EnemyKind kind)
    {
        switch (kind)
        {
            case EnemyKind.Skirmisher: return new Actor("imp", 1.3f);
            case EnemyKind.Shooter: return new Actor("skelet", 1.5f);
            case EnemyKind.Volley: return new Actor("orc_shaman", 2f);
            case EnemyKind.Dasher: return new Actor("masked_orc", 2f);
            case EnemyKind.Leaper: return new Actor("lizard_m", 2.1f);
            case EnemyKind.Summoner: return new Actor("pumpkin_dude", 2f);
            case EnemyKind.Bomber: return new Actor("chort", 2.1f);
            case EnemyKind.Mite: return new Actor("tiny_zombie", 0.95f);
            case EnemyKind.Boss: return new Actor("big_demon", 4.2f);
            default: return new Actor("goblin", 1.5f);
        }
    }

    static Actor ActorFor(CharacterRole role)
    {
        if (role == CharacterRole.Archer)
            return new Actor("elf_f", 2.1f);
        if (role == CharacterRole.Mage)
            return new Actor("wizzard_m", 2.15f);
        return new Actor("knight_m", 2.15f);
    }

    public static Sprite Load(string name)
    {
        Sprite found;
        if (cache.TryGetValue(name, out found) && found != null)
            return found;
        found = Resources.Load<Sprite>("Dungeon/" + name);
        cache[name] = found;
        return found;
    }

    static Sprite[] Frames(string actor, string clip)
    {
        var list = new List<Sprite>(4);
        for (var i = 0; i < 4; i++)
        {
            var frame = Load(actor + "_" + clip + "_anim_f" + i);
            if (frame != null)
                list.Add(frame);
        }
        return list.Count > 0 ? list.ToArray() : null;
    }

    public static float ScaleFor(Sprite frame, float targetHeight)
    {
        if (frame == null || frame.rect.height < 1f)
            return 1f;
        return targetHeight / (frame.rect.height / Ppu);
    }

    public static Sprite Slash()
    {
        if (slash == null)
            slash = BuildCrescent(48, 13f, 22f, -62f, 62f);
        return slash;
    }

    public static Sprite Ring()
    {
        if (ring == null)
            ring = BuildRing(64, 25f, 4f);
        return ring;
    }

    public static Sprite Soft()
    {
        if (soft == null)
            soft = BuildDot(32);
        return soft;
    }
    public static void DressPlayer(PlayerController player, CharacterRole role)
    {
        if (player == null || player.bodySprite == null)
            return;
        var view = player.bodySprite;
        var actor = ActorFor(role);
        var idle = Frames(actor.name, "idle");
        var run = Frames(actor.name, "run");
        if (idle == null)
            return;
        view.sprite = idle[0];
        view.color = Color.white;
        view.flipX = false;
        var scale = ScaleFor(idle[0], actor.height);
        var look = view.GetComponent<BodyLook>();
        if (look != null)
        {
            look.SetResting(Color.white);
            look.UseScale(Vector3.one * scale);
        }
        else
            view.transform.localScale = Vector3.one * scale;
        var frames = view.GetComponent<PixelFrames>();
        if (frames == null)
            frames = view.gameObject.AddComponent<PixelFrames>();
        frames.Play(idle, run);
        AddShadow(view.transform, 0.95f);
        var mark = view.transform.Find("Mark");
        if (mark == null)
            return;
        var markView = mark.GetComponent<SpriteRenderer>();
        if (markView != null)
        {
            markView.sprite = Ring();
            markView.sortingOrder = 12;
        }
        var shrink = 1f / Mathf.Max(0.01f, scale);
        mark.localPosition = new Vector3(0f, -0.5f * shrink, 0f);
        mark.localScale = new Vector3(1.05f * shrink, 0.36f * shrink, 1f);
    }

    public static void DressEnemy(EnemyKind kind, Transform body)
    {
        if (body == null)
            return;
        var view = body.GetComponent<SpriteRenderer>();
        if (view == null)
            return;
        var actor = ActorFor(kind);
        var idle = Frames(actor.name, "idle");
        var run = Frames(actor.name, "run");
        if (idle == null)
            return;
        view.sprite = idle[0];
        view.color = Color.white;
        view.flipX = false;
        var scale = ScaleFor(idle[0], actor.height);
        body.localScale = Vector3.one * scale;
        var look = view.GetComponent<BodyLook>();
        if (look != null)
            look.SetResting(Color.white);
        var frames = body.GetComponent<PixelFrames>();
        if (frames == null)
            frames = body.gameObject.AddComponent<PixelFrames>();
        frames.Play(idle, run);
        AddShadow(body, 0.85f);
        var mark = body.Find("Mark");
        if (mark == null)
            return;
        var markView = mark.GetComponent<SpriteRenderer>();
        if (markView != null)
            markView.enabled = false;
    }

    // 脚下那圈暗影单独一个子物体，不跟「余烬」和精英标记抢。
    static void AddShadow(Transform body, float worldWidth)
    {
        if (body == null)
            return;
        var shadow = body.Find("Shadow");
        if (shadow == null)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(body, false);
            shadow = go.transform;
            go.AddComponent<SpriteRenderer>();
        }
        var view = shadow.GetComponent<SpriteRenderer>();
        view.sprite = Soft();
        view.color = new Color(0f, 0f, 0f, 0.42f);
        view.sortingOrder = 9;
        var bodyScale = Mathf.Max(0.01f, Mathf.Abs(body.localScale.x));
        var shrink = 1f / bodyScale;
        shadow.localPosition = new Vector3(0f, -0.48f * shrink, 0f);
        shadow.localScale = new Vector3(worldWidth * 1.5f * shrink, worldWidth * 0.6f * shrink, 1f);
    }

    public static void DressRoom(RoomLayout layout)
    {
        if (layout == null)
            return;
        if (layout.floor != null)
        {
            var scale = layout.floor.localScale;
            var tilesX = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(scale.x)));
            var tilesY = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(scale.y)));
            var floor = FloorFor(tilesX, tilesY);
            var lift = new Color(1.55f, 1.45f, 1.32f, 1f);
            Billboard(layout.floor, floor, lift, tilesX, tilesY, 0);
            Decorate(layout, tilesX, tilesY);
        }
        var wall = Load("wall_mid");
        TileOn(layout.north, wall, Color.white, 2);
        TileOn(layout.south, wall, Color.white, 2);
        TileOn(layout.east, wall, Color.white, 2);
        TileOn(layout.west, wall, Color.white, 2);
        Billboard(layout.obstacle, Load("column"), Color.white, 1.2f, 2.4f, 5);
        Billboard(layout.door, Load("doors_leaf_closed"), Color.white, 2f, 2f, 6);
        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Floor;
        }
    }

    // 墙帽、立柱、旗帜和几件杂物：房间不至于是空地上站着人。
    static void Decorate(RoomLayout layout, int tilesX, int tilesY)
    {
        if (layout.floor == null)
            return;
        var host = layout.floor.Find("Decor");
        if (host == null)
        {
            var go = new GameObject("Decor");
            go.transform.SetParent(layout.floor, false);
            host = go.transform;
        }
        // 换房间形状时会重新布置，先清掉上一次的。
        for (var i = host.childCount - 1; i >= 0; i--)
        {
            var child = host.GetChild(i).gameObject;
            if (Application.isPlaying)
                Object.Destroy(child);
            else
                Object.DestroyImmediate(child);
        }
        // 挂在房间缩放下会一起被拉长，这里把父级缩放抵消掉，装饰按世界尺寸摆。
        var hostScale = layout.floor.localScale;
        host.localPosition = Vector3.zero;
        host.localRotation = Quaternion.identity;
        host.localScale = new Vector3(
            1f / Mathf.Max(0.001f, Mathf.Abs(hostScale.x)),
            1f / Mathf.Max(0.001f, Mathf.Abs(hostScale.y)),
            1f);
        var halfX = tilesX * 0.5f;
        var halfY = tilesY * 0.5f;

        // 北墙内侧的墙帽，给墙一点厚度。
        var cap = Load("wall_top_mid");
        if (cap != null)
        {
            for (var i = 1; i < tilesX - 1; i++)
                Place(host, cap, new Vector3(-halfX + i + 0.5f, halfY - 0.62f, 0f), 3, 1f);
        }

        // 墙脚压一圈暗影，地面和墙之间才有落差。
        var shade = Soft();
        if (shade != null)
        {
            var lip = Place(host, shade, new Vector3(0f, halfY - 1.05f, 0f), 2, 1f);
            lip.transform.localScale = new Vector3(tilesX - 1f, 1.1f, 1f);
            lip.color = new Color(0f, 0f, 0f, 0.55f);
            var lipSouth = Place(host, shade, new Vector3(0f, -halfY + 0.85f, 0f), 2, 1f);
            lipSouth.transform.localScale = new Vector3(tilesX - 1f, 1f, 1f);
            lipSouth.color = new Color(0f, 0f, 0f, 0.5f);
        }

        // 四角的立柱。
        var column = Load("column");
        if (column != null)
        {
            Place(host, column, new Vector3(-halfX + 0.9f, halfY - 1.5f, 0f), 4, 1f);
            Place(host, column, new Vector3(halfX - 0.9f, halfY - 1.5f, 0f), 4, 1f);
            Place(host, column, new Vector3(-halfX + 0.9f, -halfY + 1.4f, 0f), 4, 1f);
            Place(host, column, new Vector3(halfX - 0.9f, -halfY + 1.4f, 0f), 4, 1f);
        }

        // 北墙挂两面粉旗。
        var banner = Load("wall_banner_red");
        if (banner != null)
        {
            Place(host, banner, new Vector3(-3.2f, halfY - 1.1f, 0f), 5, 1f);
            Place(host, banner, new Vector3(3.2f, halfY - 1.1f, 0f), 5, 1f);
        }

        // 地上撒一点箱子和碎砖。
        var random = new System.Random(tilesX * 31 + tilesY);
        var props = new[] { "crate", "chest_full_open_anim_f0", "floor_2", "floor_6" };
        for (var i = 0; i < 4; i++)
        {
            var pick = Load(props[random.Next(0, props.Length)]);
            if (pick == null)
                continue;
            var x = Mathf.Lerp(-halfX + 2f, halfX - 2f, (float)random.NextDouble());
            var y = Mathf.Lerp(-halfY + 1.6f, halfY - 2.6f, (float)random.NextDouble());
            Place(host, pick, new Vector3(x, y, 0f), 2, 1f);
        }
    }

    static SpriteRenderer Place(Transform host, Sprite sprite, Vector3 local, int order, float worldHeight)
    {
        var go = new GameObject(sprite.name);
        go.transform.SetParent(host, false);
        go.transform.localPosition = local;
        var view = go.AddComponent<SpriteRenderer>();
        view.sprite = sprite;
        view.color = Color.white;
        view.sortingOrder = order;
        var height = sprite.bounds.size.y;
        var fit = height > 0.0001f ? worldHeight / height : 1f;
        go.transform.localScale = Vector3.one * fit;
        return view;
    }

    static readonly System.Collections.Generic.Dictionary<int, Sprite> floors =
        new System.Collections.Generic.Dictionary<int, Sprite>();

    // 8 种地砖随机拼一张正好铺满房间的图，房间不会一眼看出重复，图也不会超出墙。
    static Sprite FloorFor(int tilesX, int tilesY)
    {
        var key = tilesX * 100 + tilesY;
        Sprite cached;
        if (floors.TryGetValue(key, out cached) && cached != null)
            return cached;
        var built = BuildFloor(tilesX, tilesY, tilesX * 7919 + tilesY * 104729);
        floors[key] = built;
        return built;
    }

    static Sprite BuildFloor(int tilesX, int tilesY, int seed)
    {
        var pieces = new List<Color32[]>(8);
        // 只取裂纹最少的几种砖，铺满一大片也不至于满屏杂点。
        var picked = new[] { 1, 2, 5 };
        for (var i = 0; i < picked.Length; i++)
        {
            var tex = Resources.Load<Texture2D>("Dungeon/floor_" + picked[i]);
            if (tex == null || !tex.isReadable)
                continue;
            pieces.Add(tex.GetPixels32());
        }
        if (pieces.Count == 0)
            return null;
        const int tile = 16;
        var width = tilesX * tile;
        var height = tilesY * tile;
        var map = new Texture2D(width, height, TextureFormat.RGBA32, false);
        map.filterMode = FilterMode.Point;
        map.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[width * height];
        var random = new System.Random(seed);
        for (var ty = 0; ty < tilesY; ty++)
        {
            for (var tx = 0; tx < tilesX; tx++)
            {
                var piece = pieces[random.Next(0, pieces.Count)];
                if (piece == null || piece.Length < tile * tile)
                    continue;
                for (var y = 0; y < tile; y++)
                {
                    var dstRow = (ty * tile + y) * width + tx * tile;
                    var srcRow = y * tile;
                    for (var x = 0; x < tile; x++)
                        pixels[dstRow + x] = piece[srcRow + x];
                }
            }
        }
        map.SetPixels32(pixels);
        map.Apply(false, false);
        var sprite = Sprite.Create(
            map,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            Ppu,
            0,
            SpriteMeshType.FullRect,
            Vector4.zero,
            false);
        sprite.name = "Floor" + tilesX + "x" + tilesY;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    static void TileOn(Transform part, Sprite tile, Color color, int order)
    {
        if (part == null || tile == null)
            return;
        var host = part.GetComponent<SpriteRenderer>();
        if (host != null)
            host.enabled = false;
        var skin = part.Find("Skin");
        if (skin == null)
        {
            var go = new GameObject("Skin");
            go.transform.SetParent(part, false);
            skin = go.transform;
            skin.gameObject.AddComponent<SpriteRenderer>();
        }
        var view = skin.GetComponent<SpriteRenderer>();
        view.sprite = tile;
        view.color = color;
        view.drawMode = SpriteDrawMode.Tiled;
        view.sortingOrder = order;
        var scale = part.localScale;
        var sx = Mathf.Abs(scale.x) < 0.001f ? 1f : scale.x;
        var sy = Mathf.Abs(scale.y) < 0.001f ? 1f : scale.y;
        skin.localPosition = Vector3.zero;
        skin.localRotation = Quaternion.identity;
        skin.localScale = new Vector3(1f / sx, 1f / sy, 1f);
        view.size = new Vector2(Mathf.Abs(sx), Mathf.Abs(sy));
    }

    static void Billboard(Transform part, Sprite sprite, Color color, float worldWidth, float worldHeight, int order)
    {
        if (part == null || sprite == null)
            return;
        var host = part.GetComponent<SpriteRenderer>();
        if (host != null)
            host.enabled = false;
        var skin = part.Find("Skin");
        if (skin == null)
        {
            var go = new GameObject("Skin");
            go.transform.SetParent(part, false);
            skin = go.transform;
            skin.gameObject.AddComponent<SpriteRenderer>();
        }
        var view = skin.GetComponent<SpriteRenderer>();
        view.sprite = sprite;
        view.color = color;
        view.drawMode = SpriteDrawMode.Simple;
        view.sortingOrder = order;
        var scale = part.localScale;
        var sx = Mathf.Abs(scale.x) < 0.001f ? 1f : scale.x;
        var sy = Mathf.Abs(scale.y) < 0.001f ? 1f : scale.y;
        var native = sprite.bounds.size;
        var fitX = native.x > 0.0001f ? worldWidth / native.x : 1f;
        var fitY = native.y > 0.0001f ? worldHeight / native.y : 1f;
        skin.localPosition = Vector3.zero;
        skin.localRotation = Quaternion.identity;
        skin.localScale = new Vector3(fitX / sx, fitY / sy, 1f);
    }

    public static void DressMerchant(Transform body)
    {
        if (body == null)
            return;
        var idle = Frames("doc", "idle");
        var run = Frames("doc", "run");
        var view = body.GetComponent<SpriteRenderer>();
        if (view == null || idle == null)
            return;
        view.sprite = idle[0];
        view.color = Color.white;
        body.localScale = Vector3.one * ScaleFor(idle[0], 2f);
        var frames = body.GetComponent<PixelFrames>();
        if (frames == null)
            frames = body.gameObject.AddComponent<PixelFrames>();
        frames.Play(idle, run);
    }

    public static Sprite Potion(bool mana)
    {
        return Load(mana ? "flask_blue" : "flask_red");
    }

    public static Sprite WeaponDrop()
    {
        return Load("weapon_knight_sword");
    }

    public static Sprite Coin()
    {
        return Load("coin_anim_f0");
    }

    public static Sprite Arrow()
    {
        return Load("weapon_arrow");
    }

    // 敌方弹：硬边小球，白心黑边，靠 renderer.color 上色。
    public static Sprite Bolt()
    {
        if (bolt == null)
            bolt = BuildBolt();
        return bolt;
    }

    static Sprite BuildBolt()
    {
        const int size = 10;
        var pixels = new Color32[size * size];
        var center = size * 0.5f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x + 0.5f - center;
                var dy = y + 0.5f - center;
                var dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist > 4.6f)
                    continue;
                if (dist > 3.1f)
                {
                    pixels[y * size + x] = new Color32(16, 12, 20, 255);
                    continue;
                }
                pixels[y * size + x] = new Color32(255, 255, 255, 255);
            }
        }
        return Finish(pixels, size, "Bolt");
    }

    static Sprite BuildCrescent(int size, float inner, float outer, float from, float to)
    {
        var pixels = new Color32[size * size];
        var center = size * 0.5f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x + 0.5f - center;
                var dy = y + 0.5f - center;
                var dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist < inner || dist > outer)
                    continue;
                var angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                if (angle < from || angle > to)
                    continue;
                var across = Mathf.InverseLerp(inner, inner + 3f, dist) * Mathf.InverseLerp(outer, outer - 3f, dist);
                var along = Mathf.InverseLerp(Mathf.Abs(from), Mathf.Abs(from) * 0.55f, Mathf.Abs(angle));
                var alpha = Mathf.Clamp01(Mathf.Min(across, along + 0.25f));
                if (alpha < 0.2f)
                    continue;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));
            }
        }
        return Finish(pixels, size, "Slash");
    }

    static Sprite BuildRing(int size, float radius, float width)
    {
        var pixels = new Color32[size * size];
        var center = size * 0.5f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x + 0.5f - center;
                var dy = y + 0.5f - center;
                var dist = Mathf.Sqrt(dx * dx + dy * dy);
                var edge = 1f - Mathf.Abs(dist - radius) / width;
                if (edge <= 0f)
                    continue;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(edge) * 255f));
            }
        }
        return Finish(pixels, size, "Ring");
    }

    static Sprite BuildDot(int size)
    {
        var pixels = new Color32[size * size];
        var center = size * 0.5f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = (x + 0.5f - center) / center;
                var dy = (y + 0.5f - center) / center;
                var fall = 1f - (dx * dx + dy * dy);
                if (fall <= 0f)
                    continue;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(fall) * 255f));
            }
        }
        return Finish(pixels, size, "Dot");
    }

    static Sprite Finish(Color32[] pixels, int size, string name)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        var sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            Ppu,
            0,
            SpriteMeshType.FullRect,
            Vector4.zero,
            false);
        sprite.name = name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
