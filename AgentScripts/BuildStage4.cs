using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildStage4
{
    static Sprite white;

    public static string All()
    {
        var weapons = SaveWeapons();
        var items = SaveItems();
        var characters = SaveCharacters(weapons);
        SaveCatalog(weapons, items);

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Room.unity");
        white = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/White.png");
        var body = SaveBodyPrefab();
        if (body == null || white == null)
            return "missing body or sprite";

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Rooms")
                root.SetActive(false);
        }

        var door = EnsureDoor(scene);
        var obstacle = EnsureObstacle(scene);
        var game = GameObject.Find("Game");
        var player = GameObject.Find("Player");
        if (game == null || player == null)
            return "missing game or player";

        var layout = game.GetComponent<RoomLayout>();
        if (layout == null)
            layout = game.AddComponent<RoomLayout>();
        layout.floor = GameObject.Find("Floor").transform;
        layout.north = GameObject.Find("Wall North").transform;
        layout.south = GameObject.Find("Wall South").transform;
        layout.east = GameObject.Find("Wall East").transform;
        layout.west = GameObject.Find("Wall West").transform;
        layout.obstacle = obstacle.transform;
        layout.door = door.transform;

        var route = game.GetComponent<RoomRoute>();
        if (route == null)
            route = game.AddComponent<RoomRoute>();
        route.bodyPrefab = body;
        route.projectilePrefab = AssetDatabase.LoadAssetAtPath<Projectile>("Assets/Prefabs/Projectile.prefab");
        route.coinPrefab = AssetDatabase.LoadAssetAtPath<Coin>("Assets/Prefabs/Coin.prefab");
        route.layout = layout;
        route.door = door.GetComponent<RoomDoor>();

        var flow = game.GetComponent<RunFlow>();
        if (flow != null)
            flow.route = route;

        var build = player.GetComponent<RunBuild>();
        if (build != null)
        {
            build.catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/Data/Catalog.asset");
            build.startingWeapon = weapons[0];
        }

        var roster = game.GetComponent<CharacterRoster>();
        if (roster == null)
            roster = game.AddComponent<CharacterRoster>();
        roster.characters = characters;
        roster.selected = 0;
        roster.buttons = BuildCharacters(characters);

        var start = GameObject.Find("Start");
        if (start != null)
        {
            var rect = start.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.14f);
            rect.anchorMax = new Vector2(0.5f, 0.14f);
            rect.anchoredPosition = Vector2.zero;
            var label = start.transform.Find("Label");
            if (label != null)
                label.GetComponent<TMP_Text>().text = "上路";
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "stage4 weapons=" + weapons.Length + " items=" + items.Length + " cast=" + characters.Length;
    }

    static WeaponDef[] SaveWeapons()
    {
        System.IO.Directory.CreateDirectory("Assets/Data/Weapons");
        return new[]
        {
            Weapon("Fan", "扇刃", "面前这一片，一起砍到。", BuildTag.Cold, WeaponKind.MeleeArc, 1, 0.32f, 1.5f, 1.15f, 110f, 11f, 1.55f, 1, 0f, false, 1, 20),
            Weapon("Needle", "刺针", "又快又窄的一刺。", BuildTag.Swift, WeaponKind.MeleeArc, 1, 0.2f, 1.2f, 0.42f, 30f, 11f, 0f, 1, 0f, false, 1, 24),
            Weapon("Cleaver", "重斩", "很慢，扇面又宽又疼。", BuildTag.Guard, WeaponKind.MeleeArc, 3, 0.78f, 1.65f, 1.25f, 150f, 8f, 0f, 1, 0f, false, 1, 40),
            Weapon("Sword", "飞剑", "直线飞出，打中第一个。", BuildTag.Cold, WeaponKind.Projectile, 2, 0.5f, 8.5f, 0.2f, 0f, 12f, 0f, 1, 0f, false, 1, 36),
            Weapon("Twin", "双针", "并排的两根针。", BuildTag.Swift, WeaponKind.Projectile, 1, 0.4f, 7.5f, 0.2f, 0f, 11f, 0f, 2, 0f, false, 1, 32),
            Weapon("Pierce", "穿梭", "一剑穿过一排敌人。", BuildTag.Cold, WeaponKind.Projectile, 2, 0.58f, 8.5f, 0.2f, 0f, 13f, 0f, 1, 0f, true, 1, 38),
            Weapon("Spread", "散弹", "三发张开的弹。", BuildTag.Flame, WeaponKind.Projectile, 1, 0.52f, 6.2f, 0.2f, 0f, 9f, 0f, 3, 32f, false, 1, 34),
            Weapon("Orbit", "环刃", "一枚刃绕着你转。", BuildTag.Swift, WeaponKind.Orbit, 1, 0.28f, 6f, 0.4f, 0f, 0f, 0f, 1, 0f, false, 1, 30),
            Weapon("Orbits", "双环", "两枚刃一起转。", BuildTag.Cold, WeaponKind.Orbit, 1, 0.32f, 6f, 0.4f, 0f, 0f, 0f, 1, 0f, false, 2, 42),
            Weapon("Bomb", "爆弹", "飞得慢，撞上就炸开。", BuildTag.Flame, WeaponKind.Explosion, 3, 1.1f, 7f, 0.3f, 0f, 3.3f, 1.6f, 1, 0f, false, 1, 42),
            Weapon("Zone", "地火", "在敌人脚下炸开一块。", BuildTag.Flame, WeaponKind.Zone, 2, 0.95f, 6.5f, 1.35f, 0f, 0f, 1.35f, 1, 0f, false, 1, 36),
            Weapon("Nova", "雷环", "以自己为圆心轰一圈。", BuildTag.Guard, WeaponKind.Nova, 1, 0.8f, 4.2f, 2.1f, 0f, 0f, 2.1f, 1, 0f, false, 1, 28)
        };
    }

    static ItemDef[] SaveItems()
    {
        System.IO.Directory.CreateDirectory("Assets/Data/Items");
        return new[]
        {
            Item("Plate", "厚甲", "每隔一会儿，挡掉一次伤害。", BuildTag.Guard, ItemEffect.Armor, 1f, 22),
            Item("Core", "石心", "护甲再加一。", BuildTag.Guard, ItemEffect.Armor, 1f, 26),
            Item("Blood", "活血", "生命上限 +2。", BuildTag.Guard, ItemEffect.MaxHp, 2f, 24),
            Item("Bone", "壮骨", "生命上限 +1。", BuildTag.None, ItemEffect.MaxHp, 1f, 16),
            Item("Step", "疾步", "移速提高两成。", BuildTag.Swift, ItemEffect.MoveSpeed, 0.2f, 18),
            Item("Light", "轻身", "移速再快一点。", BuildTag.Swift, ItemEffect.MoveSpeed, 0.12f, 14),
            Item("Frost", "凝霜", "暴击率 +20%。", BuildTag.Cold, ItemEffect.CritChance, 0.2f, 28),
            Item("Fang", "霜牙", "暴击率再 +15%。", BuildTag.Cold, ItemEffect.CritChance, 0.15f, 24),
            Item("Tempo", "急促", "攻击冷却缩短一截。", BuildTag.Swift, ItemEffect.Cooldown, 0.15f, 22),
            Item("Snap", "短打", "出手再快一点。", BuildTag.Swift, ItemEffect.Cooldown, 0.1f, 18),
            Item("Purse", "贪囊", "金币从更远的地方飞来。", BuildTag.None, ItemEffect.PickupRadius, 2f, 14),
            Item("Far", "远囊", "拾取再远一点。", BuildTag.None, ItemEffect.PickupRadius, 1.5f, 12),
            Item("Edge", "锋芒", "伤害 +1。", BuildTag.None, ItemEffect.DamageFlat, 1f, 30),
            Item("Blade", "利刃", "伤害再 +1。", BuildTag.Cold, ItemEffect.DamageFlat, 1f, 28),
            Item("Hide", "硬皮", "生命上限 +2。", BuildTag.None, ItemEffect.MaxHp, 2f, 20),
            Item("Ember", "余烬", "闪避后，下一击伤害加倍。", BuildTag.Flame, ItemEffect.DodgeNextDouble, 1f, 28),
            Item("Fuel", "薪火", "爆炸范围更大。", BuildTag.Flame, ItemEffect.BiggerBoom, 0.55f, 26),
            Item("Heart", "爆心", "爆炸再大一圈。", BuildTag.Flame, ItemEffect.BiggerBoom, 0.35f, 20),
            Item("Volley", "连发", "投射物多一发。", BuildTag.Swift, ItemEffect.ExtraShot, 1f, 32),
            Item("Fork", "分叉", "再多一发投射物。", BuildTag.Swift, ItemEffect.ExtraShot, 1f, 30),
            Item("Wide", "宽刃", "近战扇面更宽。", BuildTag.None, ItemEffect.WiderArc, 36f, 18),
            Item("Sweep", "长挥", "扇面再宽一点。", BuildTag.None, ItemEffect.WiderArc, 20f, 14),
            Item("Sip", "饮血", "击杀时回复 1 点生命。", BuildTag.None, ItemEffect.Lifesteal, 1f, 28),
            Item("Thorn", "反刺", "挡住伤害时，伤到旁边。", BuildTag.Guard, ItemEffect.Thorns, 1f, 26),
            Item("Blink", "快闪", "闪避冷却变成七成。", BuildTag.Swift, ItemEffect.DodgeCooldown, 0.7f, 24),
            Item("Luck", "财运", "每个敌人多掉 2 金。", BuildTag.None, ItemEffect.BonusGold, 2f, 22),
            Item("Coin", "拾金", "每个敌人多掉 1 金。", BuildTag.None, ItemEffect.BonusGold, 1f, 12),
            Item("Steady", "稳态", "闪避冷却再短一截。", BuildTag.None, ItemEffect.DodgeCooldown, 0.85f, 16),
            Item("Pact", "血契", "击杀再回复 1 点生命。", BuildTag.Cold, ItemEffect.Lifesteal, 1f, 26),
            Item("Melt", "熔核", "爆炸再胀一圈。", BuildTag.Flame, ItemEffect.BiggerBoom, 0.45f, 24)
        };
    }

    static CharacterDef[] SaveCharacters(WeaponDef[] weapons)
    {
        System.IO.Directory.CreateDirectory("Assets/Data/Characters");
        WeaponDef bomb = weapons[0];
        WeaponDef fan = weapons[0];
        for (var i = 0; i < weapons.Length; i++)
        {
            if (weapons[i].displayName == "爆弹")
                bomb = weapons[i];
            if (weapons[i].displayName == "扇刃")
                fan = weapons[i];
        }
        return new[]
        {
            Character("Anchor", "沉刃", "开局带着爆弹。", 5, 1f, 1f, 1f, bomb),
            Character("Light", "轻足", "走得快，血更少。", 3, 1.3f, 1f, 1f, fan),
            Character("Flash", "疾闪", "闪得勤，出手更慢。", 5, 1f, 1.3f, 0.62f, fan)
        };
    }

    static void SaveCatalog(WeaponDef[] weapons, ItemDef[] items)
    {
        const string path = "Assets/Data/Catalog.asset";
        var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(path);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<ContentCatalog>();
            AssetDatabase.CreateAsset(catalog, path);
        }
        catalog.weapons = weapons;
        catalog.items = items;
        EditorUtility.SetDirty(catalog);
    }

    static WeaponDef Weapon(string file, string name, string description, BuildTag tag, WeaponKind kind, int damage, float cooldown, float range, float radius, float arc, float shotSpeed, float explosion, int shots, float spread, bool pierce, int orbits, int price)
    {
        var path = "Assets/Data/Weapons/" + file + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<WeaponDef>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<WeaponDef>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.displayName = name;
        asset.description = description;
        asset.tag = tag;
        asset.kind = kind;
        asset.damage = damage;
        asset.cooldown = cooldown;
        asset.range = range;
        asset.radius = radius;
        asset.arcDegrees = arc;
        asset.shotSpeed = shotSpeed;
        asset.explosionRadius = explosion;
        asset.shotCount = shots;
        asset.spreadDegrees = spread;
        asset.pierce = pierce;
        asset.orbitCount = orbits;
        asset.price = price;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static ItemDef Item(string file, string name, string description, BuildTag tag, ItemEffect effect, float amount, int price)
    {
        var path = "Assets/Data/Items/" + file + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<ItemDef>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<ItemDef>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.displayName = name;
        asset.description = description;
        asset.tag = tag;
        asset.effect = effect;
        asset.amount = amount;
        asset.price = price;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static CharacterDef Character(string file, string name, string blurb, int hp, float move, float attack, float dodge, WeaponDef weapon)
    {
        var path = "Assets/Data/Characters/" + file + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<CharacterDef>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<CharacterDef>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.displayName = name;
        asset.blurb = blurb;
        asset.maxHp = hp;
        asset.move = move;
        asset.attack = attack;
        asset.dodge = dodge;
        asset.startingWeapon = weapon;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static GameObject SaveBodyPrefab()
    {
        var sources = Object.FindObjectsByType<MeleeEnemy>(FindObjectsInactive.Include);
        if (sources == null || sources.Length == 0)
            return null;
        var copy = Object.Instantiate(sources[0].gameObject);
        copy.name = "EnemyBody";
        var scripts = copy.GetComponents<Enemy>();
        for (var i = 0; i < scripts.Length; i++)
            Object.DestroyImmediate(scripts[i]);
        const string path = "Assets/Prefabs/EnemyBody.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(copy, path);
        Object.DestroyImmediate(copy);
        return prefab;
    }

    static GameObject RootNamed(UnityEngine.SceneManagement.Scene scene, string name)
    {
        var roots = scene.GetRootGameObjects();
        for (var i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == name)
                return roots[i];
        }
        return null;
    }

    static GameObject EnsureDoor(UnityEngine.SceneManagement.Scene scene)
    {
        var existing = RootNamed(scene, "Door");
        if (existing != null)
            return existing;
        var go = new GameObject("Door");
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = white;
        renderer.color = Palette.Accent;
        renderer.sortingOrder = 6;
        go.transform.localScale = new Vector3(0.38f, 1.35f, 1f);
        go.transform.position = new Vector3(7.3f, 0f, 0f);
        var collider = go.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        go.AddComponent<RoomDoor>();
        go.SetActive(false);
        return go;
    }

    static GameObject EnsureObstacle(UnityEngine.SceneManagement.Scene scene)
    {
        var existing = RootNamed(scene, "Obstacle");
        if (existing != null)
            return existing;
        var go = new GameObject("Obstacle");
        go.layer = LayerMask.NameToLayer("Wall");
        go.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = white;
        renderer.color = Palette.Wall;
        renderer.sortingOrder = 2;
        go.AddComponent<BoxCollider2D>();
        go.SetActive(false);
        return go;
    }

    static Button[] BuildCharacters(CharacterDef[] characters)
    {
        var ready = GameObject.Find("Ready");
        if (ready == null)
            return new Button[0];
        var old = new List<GameObject>();
        for (var i = 0; i < ready.transform.childCount; i++)
        {
            var child = ready.transform.GetChild(i);
            if (child.name.StartsWith("Char"))
                old.Add(child.gameObject);
        }
        for (var i = 0; i < old.Count; i++)
            Object.DestroyImmediate(old[i]);

        var buttons = new Button[characters.Length];
        var xs = new[] { -430f, 0f, 430f };
        for (var i = 0; i < characters.Length; i++)
        {
            buttons[i] = CharacterButton(ready.transform, "Char" + i, characters[i].displayName + "\n" + characters[i].blurb, xs[i]);
        }
        return buttons;
    }

    static Button CharacterButton(Transform parent, string name, string label, float x)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.42f);
        rect.anchorMax = new Vector2(0.5f, 0.42f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(380f, 150f);
        var image = go.AddComponent<Image>();
        image.sprite = white;
        image.color = Color.white;
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Palette.Wall;
        colors.highlightedColor = Color.Lerp(Palette.Wall, Palette.Accent, 0.2f);
        colors.pressedColor = Palette.Accent;
        colors.selectedColor = Palette.Wall;
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(18f, 12f);
        textRect.offsetMax = new Vector2(-18f, -12f);
        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 28f;
        text.color = Palette.Ink;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return button;
    }
}
