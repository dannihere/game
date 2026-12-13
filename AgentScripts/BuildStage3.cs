using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildStage3
{
    const int PlayerShotLayer = 12;

    static Sprite white;

    public static string All()
    {
        var catalog = SaveCatalog();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Room.unity");
        white = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/White.png");
        if (white == null || catalog == null)
            return "missing sprite or catalog";

        EnsurePlayerShotLayer();
        Physics2D.IgnoreLayerCollision(PlayerShotLayer, 8, true);
        Physics2D.IgnoreLayerCollision(PlayerShotLayer, 10, true);
        Physics2D.IgnoreLayerCollision(PlayerShotLayer, PlayerShotLayer, true);

        var coin = EnsureCoin();
        var projectile = AssetDatabase.LoadAssetAtPath<Projectile>("Assets/Prefabs/Projectile.prefab");
        DetachOriginals();

        var roomsRoot = new GameObject("Rooms");
        var room1 = new GameObject("Room1");
        room1.transform.SetParent(roomsRoot.transform, false);
        var originals = Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include);
        foreach (var enemy in originals)
        {
            if (enemy.transform.parent == null)
                enemy.transform.SetParent(room1.transform, true);
        }

        GameObject melee = null;
        GameObject ranged = null;
        foreach (Transform child in room1.transform)
        {
            if (melee == null && child.GetComponent<MeleeEnemy>() != null)
                melee = child.gameObject;
            if (ranged == null && child.GetComponent<RangedEnemy>() != null)
                ranged = child.gameObject;
        }
        if (melee == null || ranged == null)
            return "missing enemy template";

        var room2 = MakeRoom(roomsRoot.transform, "Room2");
        Clone(melee, room2.transform, new Vector3(-4.5f, 2.2f, 0f), "Wave2 Melee A");
        Clone(melee, room2.transform, new Vector3(4.5f, 2.2f, 0f), "Wave2 Melee B");
        Clone(melee, room2.transform, new Vector3(-4.5f, -2.2f, 0f), "Wave2 Melee C");
        Clone(melee, room2.transform, new Vector3(2.2f, -2.4f, 0f), "Wave2 Melee D");
        Clone(ranged, room2.transform, new Vector3(0f, 3.2f, 0f), "Wave2 Ranged A");
        Clone(ranged, room2.transform, new Vector3(5.2f, -0.4f, 0f), "Wave2 Ranged B");

        var room3 = MakeRoom(roomsRoot.transform, "Room3");
        Clone(melee, room3.transform, new Vector3(-2f, 1.2f, 0f), "Wave3 Melee A");
        Clone(melee, room3.transform, new Vector3(3.2f, -1.6f, 0f), "Wave3 Melee B");
        Clone(melee, room3.transform, new Vector3(-5f, -1f, 0f), "Wave3 Melee C");
        Clone(ranged, room3.transform, new Vector3(4.8f, 2.6f, 0f), "Wave3 Ranged A");
        Clone(ranged, room3.transform, new Vector3(-1.5f, -3.2f, 0f), "Wave3 Ranged B");

        var enemies = Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include);
        foreach (var enemy in enemies)
        {
            enemy.gold = enemy is RangedEnemy ? 6 : 4;
            enemy.coinPrefab = coin;
        }

        var player = GameObject.Find("Player");
        var game = GameObject.Find("Game");
        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (player == null || game == null || canvas == null)
            return "missing player, game, or canvas";

        var build = player.GetComponent<RunBuild>();
        if (build == null)
            build = player.AddComponent<RunBuild>();
        build.catalog = catalog;
        build.startingWeapon = catalog.weapons[0];

        var user = player.GetComponent<WeaponUser>();
        if (user == null)
            user = player.AddComponent<WeaponUser>();
        user.slashSprite = white;
        user.projectilePrefab = projectile;

        var safe = canvas.transform.Find("SafeArea");
        var hud = safe.Find("Hud");
        var panel = BuildOffer(safe);
        var loop = game.GetComponent<GameLoop>();
        var flow = game.GetComponent<RunFlow>();
        if (flow == null)
            flow = game.AddComponent<RunFlow>();
        flow.loop = loop;
        flow.build = build;
        flow.panel = panel;
        flow.player = player.transform;
        flow.rooms = new[] { room1.transform, room2.transform, room3.transform };
        flow.refreshCost = 8;

        var view = canvas.GetComponent<GameHud>();
        view.build = build;
        view.flow = flow;
        view.goldText = EnsureText(hud, "Gold", "金币 0", 36, Palette.Accent, new Vector2(1f, 1f), new Vector2(-200f, -48f), new Vector2(320f, 64f), TextAlignmentOptions.Right);
        view.weaponText = EnsureText(hud, "Weapon", "扇刃", 32, Palette.Accent, new Vector2(0f, 1f), new Vector2(220f, -118f), new Vector2(420f, 48f), TextAlignmentOptions.Left);
        view.synergyText = EnsureText(hud, "Synergy", "", 26, Palette.Accent, new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(880f, 56f), TextAlignmentOptions.Center);
        view.statText = EnsureText(hud, "Stats", "伤害 1", 26, Palette.Ink, new Vector2(0f, 0f), new Vector2(40f, 28f), new Vector2(1500f, 44f), TextAlignmentOptions.Left);
        var statRect = view.statText.rectTransform;
        statRect.pivot = new Vector2(0f, 0f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "stage3 weapons=" + catalog.weapons.Length + " items=" + catalog.items.Length + " enemies=" + enemies.Length;
    }

    static ContentCatalog SaveCatalog()
    {
        Directory();
        var fan = Weapon("Assets/Data/Weapons/Fan.asset", "扇刃", "面前这一片，一起砍到。", BuildTag.Cold, WeaponKind.MeleeArc, 1, 0.32f, 1.5f, 1.15f, 110f, 11f, 1.55f, 20);
        var sword = Weapon("Assets/Data/Weapons/Sword.asset", "飞剑", "直线飞出，打中第一个。", BuildTag.Cold, WeaponKind.Projectile, 2, 0.5f, 8.5f, 0.2f, 0f, 12f, 0f, 36);
        var bomb = Weapon("Assets/Data/Weapons/Bomb.asset", "爆弹", "飞得慢，撞上就炸开。", BuildTag.Flame, WeaponKind.Explosion, 3, 1.1f, 7f, 0.3f, 0f, 3.3f, 1.6f, 42);
        var plate = Item("Assets/Data/Items/Plate.asset", "厚甲", "每隔一会儿，挡掉下一次受到的伤害。", BuildTag.None, ItemEffect.Armor, 1f, 22);
        var step = Item("Assets/Data/Items/Step.asset", "疾步", "移动速度提高两成。", BuildTag.None, ItemEffect.MoveSpeed, 0.2f, 18);
        var frost = Item("Assets/Data/Items/Frost.asset", "凝霜", "暴击率提高 25%。", BuildTag.Cold, ItemEffect.CritChance, 0.25f, 28);
        var ember = Item("Assets/Data/Items/Ember.asset", "余烬", "闪避之后，下一次攻击伤害加倍。", BuildTag.Flame, ItemEffect.DodgeNextDouble, 1f, 28);
        var purse = Item("Assets/Data/Items/Purse.asset", "贪囊", "金币会从更远的地方飞向你。", BuildTag.None, ItemEffect.PickupRadius, 2f, 14);
        var tempo = Item("Assets/Data/Items/Tempo.asset", "急促", "攻击冷却缩短两成。", BuildTag.None, ItemEffect.Cooldown, 0.2f, 22);

        const string path = "Assets/Data/Catalog.asset";
        var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(path);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<ContentCatalog>();
            AssetDatabase.CreateAsset(catalog, path);
        }
        catalog.weapons = new[] { fan, sword, bomb };
        catalog.items = new[] { plate, step, frost, ember, purse, tempo };
        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    static void Directory()
    {
        System.IO.Directory.CreateDirectory("Assets/Data/Weapons");
        System.IO.Directory.CreateDirectory("Assets/Data/Items");
    }

    static WeaponDef Weapon(string path, string name, string description, BuildTag tag, WeaponKind kind, int damage, float cooldown, float range, float radius, float arc, float shotSpeed, float explosion, int price)
    {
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
        asset.price = price;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static ItemDef Item(string path, string name, string description, BuildTag tag, ItemEffect effect, float amount, int price)
    {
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

    static void EnsurePlayerShotLayer()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        var slot = layers.GetArrayElementAtIndex(PlayerShotLayer);
        if (slot.stringValue != "PlayerShot")
            slot.stringValue = "PlayerShot";
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    static Coin EnsureCoin()
    {
        const string path = "Assets/Prefabs/Coin.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<Coin>(path);
        if (existing != null)
            return existing;

        var go = new GameObject("Coin");
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = white;
        renderer.color = Palette.Accent;
        renderer.sortingOrder = 15;
        go.transform.localScale = Vector3.one * 0.22f;
        go.AddComponent<Coin>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Coin>();
    }

    static void DetachOriginals()
    {
        var rooms = GameObject.Find("Rooms");
        if (rooms == null)
            return;
        var room1 = rooms.transform.Find("Room1");
        if (room1 != null)
        {
            var kids = new List<Transform>();
            foreach (Transform child in room1)
                kids.Add(child);
            foreach (var child in kids)
                child.SetParent(null, true);
        }
        Object.DestroyImmediate(rooms);
    }

    static GameObject MakeRoom(Transform parent, string name)
    {
        var room = new GameObject(name);
        room.transform.SetParent(parent, false);
        room.SetActive(false);
        return room;
    }

    static void Clone(GameObject template, Transform parent, Vector3 position, string name)
    {
        var copy = Object.Instantiate(template, parent);
        copy.name = name;
        copy.transform.position = position;
        copy.SetActive(true);
    }

    static OfferPanel BuildOffer(Transform safe)
    {
        var old = safe.Find("Offer");
        if (old != null)
            Object.DestroyImmediate(old.gameObject);

        var root = new GameObject("Offer", typeof(RectTransform));
        root.transform.SetParent(safe, false);
        Stretch(root);

        var column = Plate("Column", root.transform, Palette.Shadow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 680f));
        var columnRect = column.GetComponent<RectTransform>();
        Text(column.transform, "Title", "选一张带走", 48, Palette.Ink, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(1000f, 72f), TextAlignmentOptions.Center);
        var rule = Plate("Rule", column.transform, Palette.Accent, new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(160f, 4f));
        rule.GetComponent<Image>().raycastTarget = false;

        var row = new GameObject("Row", typeof(RectTransform));
        row.transform.SetParent(column.transform, false);
        var rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 1f);
        rowRect.anchorMax = new Vector2(0.5f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.anchoredPosition = new Vector2(0f, -128f);
        rowRect.sizeDelta = new Vector2(1184f, 420f);
        var layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 32f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childScaleWidth = false;
        layout.childScaleHeight = false;

        var slots = new Button[3];
        var names = new TMP_Text[3];
        var bodies = new TMP_Text[3];
        var feet = new TMP_Text[3];
        for (var i = 0; i < 3; i++)
        {
            var card = Card(row.transform, "Card" + i);
            slots[i] = card.GetComponent<Button>();
            names[i] = card.transform.Find("Name").GetComponent<TMP_Text>();
            bodies[i] = card.transform.Find("Body").GetComponent<TMP_Text>();
            feet[i] = card.transform.Find("Foot").GetComponent<TMP_Text>();
        }

        var bar = new GameObject("ShopBar", typeof(RectTransform));
        bar.transform.SetParent(column.transform, false);
        var barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.5f, 0f);
        barRect.anchorMax = new Vector2(0.5f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.anchoredPosition = new Vector2(0f, 28f);
        barRect.sizeDelta = new Vector2(1264f, 84f);
        var refresh = AccentButton(bar.transform, "Refresh", "刷新 8", new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(260f, 76f));
        var leave = AccentButton(bar.transform, "Leave", "离开", new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(260f, 76f));
        var held = Text(bar.transform, "Held", "持有 0", 30, Palette.Accent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 76f), TextAlignmentOptions.Center);

        var panel = root.AddComponent<OfferPanel>();
        panel.root = root;
        panel.column = columnRect;
        panel.title = column.transform.Find("Title").GetComponent<TMP_Text>();
        panel.slots = slots;
        panel.names = names;
        panel.bodies = bodies;
        panel.feet = feet;
        panel.refresh = refresh;
        panel.leave = leave;
        panel.goldText = held;
        panel.shopBar = bar;
        root.SetActive(false);
        return panel;
    }

    static GameObject Card(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.sprite = white;
        image.color = Color.white;
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Palette.Wall;
        colors.highlightedColor = Color.Lerp(Palette.Wall, Palette.Accent, 0.16f);
        colors.pressedColor = Color.Lerp(Palette.Wall, Palette.Accent, 0.32f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.10f, 0.12f, 0.15f, 1f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        button.navigation = navigation;
        var element = go.AddComponent<LayoutElement>();
        element.preferredWidth = 360f;
        element.preferredHeight = 420f;
        element.minWidth = 360f;
        element.minHeight = 420f;

        Text(go.transform, "Name", "名字", 32, Palette.Accent, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(320f, 72f), TextAlignmentOptions.Center);
        var body = Text(go.transform, "Body", "说明", 24, Palette.Ink, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(320f, 220f), TextAlignmentOptions.Center);
        body.textWrappingMode = TextWrappingModes.Normal;
        var foot = Text(go.transform, "Foot", "拿走", 30, Palette.Accent, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(352f, 48f), TextAlignmentOptions.Center);
        var footRect = foot.rectTransform;
        footRect.pivot = new Vector2(0.5f, 0f);
        var nameRect = go.transform.Find("Name").GetComponent<RectTransform>();
        nameRect.pivot = new Vector2(0.5f, 1f);
        return go;
    }

    static Button AccentButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 pivot, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.AddComponent<Image>();
        image.sprite = white;
        image.color = Color.white;
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Palette.Accent;
        colors.highlightedColor = Color.Lerp(Palette.Accent, Color.white, 0.25f);
        colors.pressedColor = Color.Lerp(Palette.Accent, Palette.Shadow, 0.12f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.42f, 0.35f, 0.18f, 1f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        button.navigation = navigation;
        Text(go.transform, "Label", label, 30, Palette.Shadow, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAlignmentOptions.Center);
        return button;
    }

    static GameObject Plate(string name, Transform parent, Color color, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.AddComponent<Image>();
        image.sprite = white;
        image.color = color;
        return go;
    }

    static void Stretch(GameObject go)
    {
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static TMP_Text EnsureText(Transform parent, string name, string content, float size, Color color, Vector2 anchor, Vector2 position, Vector2 sizeDelta, TextAlignmentOptions alignment)
    {
        var found = parent.Find(name);
        if (found != null)
            return found.GetComponent<TMP_Text>();
        return Text(parent, name, content, size, color, anchor, position, sizeDelta, alignment);
    }

    static TMP_Text Text(Transform parent, string name, string content, float size, Color color, Vector2 anchor, Vector2 position, Vector2 sizeDelta, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = sizeDelta;
        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }
}
