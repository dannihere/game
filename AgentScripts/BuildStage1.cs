using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BuildStage1
{
    const int PlayerLayer = 8;
    const int EnemyLayer = 9;
    const int ProjectileLayer = 10;
    const int WallLayer = 11;

    static Sprite white;

    public static string All()
    {
        TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
        Directory.CreateDirectory("Assets/Art");
        Directory.CreateDirectory("Assets/Prefabs");
        Directory.CreateDirectory("Assets/Scenes");

        white = EnsureSprite();
        var material = EnsureMaterial();
        EnsureLayers();
        Physics2D.IgnoreLayerCollision(EnemyLayer, ProjectileLayer, true);
        var projectile = EnsureProjectile(material);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var lightGo = new GameObject("Global Light 2D");
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;
        light.color = Color.white;

        var floor = new GameObject("Floor");
        floor.transform.localScale = new Vector3(18f, 11f, 1f);
        var floorRenderer = floor.AddComponent<SpriteRenderer>();
        floorRenderer.sprite = white;
        floorRenderer.color = Palette.Floor;
        floorRenderer.sortingOrder = 0;

        Wall("Wall North", new Vector3(0f, 5.5f, 0f), new Vector3(18f, 1f, 1f), material);
        Wall("Wall South", new Vector3(0f, -5.5f, 0f), new Vector3(18f, 1f, 1f), material);
        Wall("Wall West", new Vector3(-9f, 0f, 0f), new Vector3(1f, 12f, 1f), material);
        Wall("Wall East", new Vector3(9f, 0f, 0f), new Vector3(1f, 12f, 1f), material);

        var player = Actor("Player", Vector3.zero, Palette.Player, Palette.PlayerMark, new Vector3(0.8f, 0.8f, 1f), 12, PlayerLayer, material);
        var playerHealth = player.AddComponent<Health>();
        playerHealth.maxHp = 5;
        var input = player.AddComponent<GameplayInput>();
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Input/Gameplay.inputactions");
        var inputData = new SerializedObject(input);
        inputData.FindProperty("actions").objectReferenceValue = actions;
        inputData.ApplyModifiedPropertiesWithoutUndo();
        var playerController = player.AddComponent<PlayerController>();
        playerController.bodySprite = player.transform.Find("Body").GetComponent<SpriteRenderer>();
        playerController.slashSprite = white;

        Melee("Melee A", new Vector3(-4f, 2f, 0f), material);
        Melee("Melee B", new Vector3(4.2f, -1.2f, 0f), material);
        Melee("Melee C", new Vector3(1.6f, 3.1f, 0f), material);
        Ranged("Ranged A", new Vector3(-5.2f, -2.3f, 0f), projectile, material);
        Ranged("Ranged B", new Vector3(5.3f, 2.5f, 0f), projectile, material);

        var cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        var camera = cameraGo.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5.5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Palette.Shadow;
        cameraGo.AddComponent<AudioListener>();
        cameraGo.AddComponent<CinemachineBrain>();

        var vcamGo = new GameObject("CM Room");
        var vcam = vcamGo.AddComponent<CinemachineCamera>();
        vcam.Follow = player.transform;
        var lens = vcam.Lens;
        lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        lens.OrthographicSize = 5.5f;
        vcam.Lens = lens;
        var composer = vcamGo.AddComponent<CinemachinePositionComposer>();
        composer.CameraDistance = 10f;
        composer.Damping = new Vector3(0.4f, 0.4f, 0f);
        var composition = composer.Composition;
        var deadZone = composition.DeadZone;
        deadZone.Enabled = true;
        deadZone.Size = new Vector2(0.1f, 0.1f);
        composition.DeadZone = deadZone;
        composition.ScreenPosition = Vector2.zero;
        composer.Composition = composition;

        var game = new GameObject("Game");
        var loop = game.AddComponent<GameLoop>();
        var canvas = BuildCanvas(loop, playerHealth, input);

        var path = "Assets/Scenes/Room.unity";
        EditorSceneManager.SaveScene(scene, path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        AssetDatabase.SaveAssets();
        return "room " + canvas.name;
    }

    static Sprite EnsureSprite()
    {
        const string path = "Assets/Art/White.png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
        {
            var texture = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var pixels = new Color[64];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = 8;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static PhysicsMaterial2D EnsureMaterial()
    {
        const string path = "Assets/Art/NoSlide.physicsMaterial2D";
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (material != null)
            return material;

        material = new PhysicsMaterial2D("NoSlide")
        {
            friction = 0f,
            bounciness = 0f
        };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void EnsureLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        SetLayer(layers, PlayerLayer, "Player");
        SetLayer(layers, EnemyLayer, "Enemy");
        SetLayer(layers, ProjectileLayer, "Projectile");
        SetLayer(layers, WallLayer, "Wall");
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetLayer(SerializedProperty layers, int index, string layerName)
    {
        var slot = layers.GetArrayElementAtIndex(index);
        if (slot.stringValue != layerName)
            slot.stringValue = layerName;
    }

    static Projectile EnsureProjectile(PhysicsMaterial2D material)
    {
        const string path = "Assets/Prefabs/Projectile.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<Projectile>(path);
        if (existing != null)
            return existing;

        var go = new GameObject("Projectile");
        go.layer = ProjectileLayer;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = white;
        renderer.color = Palette.Accent;
        renderer.sortingOrder = 14;
        go.transform.localScale = Vector3.one * 0.28f;
        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var collider = go.AddComponent<CircleCollider2D>();
        collider.sharedMaterial = material;
        go.AddComponent<Projectile>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Projectile>();
    }

    static void Wall(string name, Vector3 position, Vector3 scale, PhysicsMaterial2D material)
    {
        var go = new GameObject(name);
        go.layer = WallLayer;
        go.transform.position = position;
        go.transform.localScale = scale;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = white;
        renderer.color = Palette.Wall;
        renderer.sortingOrder = 1;
        var collider = go.AddComponent<BoxCollider2D>();
        collider.sharedMaterial = material;
    }

    static GameObject Actor(string name, Vector3 position, Color bodyColor, Color markColor, Vector3 scale, int sorting, int layer, PhysicsMaterial2D material)
    {
        var root = new GameObject(name);
        root.layer = layer;
        root.transform.position = position;

        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = scale;
        var renderer = body.AddComponent<SpriteRenderer>();
        renderer.sprite = white;
        renderer.color = bodyColor;
        renderer.sortingOrder = sorting;
        body.AddComponent<BodyBob>();

        var mark = new GameObject("Mark");
        mark.transform.SetParent(body.transform, false);
        mark.transform.localPosition = new Vector3(0.14f, 0.18f, 0f);
        mark.transform.localScale = new Vector3(0.34f, 0.28f, 1f);
        var markRenderer = mark.AddComponent<SpriteRenderer>();
        markRenderer.sprite = white;
        markRenderer.color = markColor;
        markRenderer.sortingOrder = sorting + 1;

        var rigidbody = root.AddComponent<Rigidbody2D>();
        rigidbody.bodyType = RigidbodyType2D.Dynamic;
        rigidbody.gravityScale = 0f;
        rigidbody.linearDamping = 0f;
        rigidbody.freezeRotation = true;
        rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
        var collider = root.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(0.9f, 0.9f);
        collider.sharedMaterial = material;
        return root;
    }

    static void Melee(string name, Vector3 position, PhysicsMaterial2D material)
    {
        var go = Actor(name, position, Palette.Melee, Color.Lerp(Palette.Melee, Palette.Shadow, 0.45f), new Vector3(0.86f, 0.86f, 1f), 10, EnemyLayer, material);
        var health = go.AddComponent<Health>();
        health.maxHp = 2;
        var enemy = go.AddComponent<MeleeEnemy>();
        enemy.speed = 2.5f;
    }

    static void Ranged(string name, Vector3 position, Projectile projectile, PhysicsMaterial2D material)
    {
        var go = Actor(name, position, Palette.Ranged, Color.Lerp(Palette.Ranged, Palette.Shadow, 0.4f), new Vector3(1f, 0.62f, 1f), 10, EnemyLayer, material);
        var health = go.AddComponent<Health>();
        health.maxHp = 2;
        var enemy = go.AddComponent<RangedEnemy>();
        enemy.speed = 2.1f;
        enemy.projectilePrefab = projectile;
    }

    static Canvas BuildCanvas(GameLoop loop, Health playerHealth, GameplayInput input)
    {
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        var scrim = ImageObject("Scrim", canvasGo.transform, white, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.72f));
        Stretch(scrim);
        scrim.GetComponent<Image>().raycastTarget = false;

        var safe = new GameObject("SafeArea", typeof(RectTransform));
        safe.transform.SetParent(canvasGo.transform, false);
        Stretch(safe);
        safe.AddComponent<SafeAreaFitter>();

        var hudRoot = new GameObject("Hud", typeof(RectTransform));
        hudRoot.transform.SetParent(safe.transform, false);
        Stretch(hudRoot);
        var hp = Text(hudRoot.transform, "Hp", "生命 5/5", 36, Palette.Ink, new Vector2(0f, 1f), new Vector2(220f, -48f), new Vector2(420f, 64f), TextAlignmentOptions.Left);
        var goal = Text(hudRoot.transform, "Goal", "清掉这个房间  5", 36, Palette.Ink, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(760f, 64f), TextAlignmentOptions.Center);

        var ready = new GameObject("Ready", typeof(RectTransform));
        ready.transform.SetParent(safe.transform, false);
        Stretch(ready);
        var title = Text(ready.transform, "Title", "第一间", 72, Palette.Accent, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(800f, 120f), TextAlignmentOptions.Center);
        var start = Button(ready.transform, "Start", "开始", new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(280f, 84f));

        var end = new GameObject("End", typeof(RectTransform));
        end.transform.SetParent(safe.transform, false);
        Stretch(end);
        var endText = Text(end.transform, "Banner", "房间清空了", 64, Palette.Accent, new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(900f, 120f), TextAlignmentOptions.Center);
        var restart = Button(end.transform, "Restart", "再来一局", new Vector2(0.5f, 0.32f), Vector2.zero, new Vector2(320f, 84f));
        end.SetActive(false);
        hudRoot.SetActive(false);

        var touchRoot = new GameObject("Touch", typeof(RectTransform));
        touchRoot.transform.SetParent(safe.transform, false);
        Stretch(touchRoot);
        var stickGo = new GameObject("Stick", typeof(RectTransform));
        stickGo.transform.SetParent(touchRoot.transform, false);
        var stickRect = stickGo.GetComponent<RectTransform>();
        stickRect.anchorMin = new Vector2(0f, 0f);
        stickRect.anchorMax = new Vector2(0f, 0f);
        stickRect.pivot = new Vector2(0.5f, 0.5f);
        stickRect.anchoredPosition = new Vector2(170f, 170f);
        stickRect.sizeDelta = new Vector2(180f, 180f);
        var stickImage = stickGo.AddComponent<Image>();
        stickImage.sprite = white;
        stickImage.color = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.4f);
        var stick = stickGo.AddComponent<OnScreenStick>();
        stick.controlPath = "<Gamepad>/leftStick";
        stick.movementRange = 70f;

        var dodgeGo = new GameObject("Dodge", typeof(RectTransform));
        dodgeGo.transform.SetParent(touchRoot.transform, false);
        var dodgeRect = dodgeGo.GetComponent<RectTransform>();
        dodgeRect.anchorMin = new Vector2(1f, 0f);
        dodgeRect.anchorMax = new Vector2(1f, 0f);
        dodgeRect.pivot = new Vector2(0.5f, 0.5f);
        dodgeRect.anchoredPosition = new Vector2(-170f, 150f);
        dodgeRect.sizeDelta = new Vector2(150f, 150f);
        var dodgeImage = dodgeGo.AddComponent<Image>();
        dodgeImage.sprite = white;
        dodgeImage.color = Palette.Accent;
        var dodge = dodgeGo.AddComponent<OnScreenButton>();
        dodge.controlPath = "<Gamepad>/buttonSouth";
        Text(dodgeGo.transform, "Label", "闪", 36, Palette.Shadow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f), TextAlignmentOptions.Center);

        var gate = canvasGo.AddComponent<TouchControlsGate>();
        gate.root = touchRoot;
        gate.ForceVisible = false;
        gate.Refresh();

        var fadeGo = ImageObject("Fade", canvasGo.transform, white, Palette.Shadow);
        Stretch(fadeGo);
        var fadeImage = fadeGo.GetComponent<Image>();
        fadeImage.raycastTarget = false;
        var fade = fadeGo.AddComponent<CanvasGroup>();
        fade.alpha = 0f;
        fade.blocksRaycasts = false;
        fade.interactable = false;

        var hud = canvasGo.AddComponent<GameHud>();
        hud.loop = loop;
        hud.playerHealth = playerHealth;
        hud.input = input;
        hud.hudRoot = hudRoot;
        hud.readyRoot = ready;
        hud.endRoot = end;
        hud.scrim = scrim;
        hud.hpText = hp;
        hud.goalText = goal;
        hud.titleText = title;
        hud.endText = endText;
        hud.fade = fade;

        UnityEventTools.AddPersistentListener(start.onClick, loop.StartRun);
        UnityEventTools.AddPersistentListener(restart.onClick, loop.Restart);

        var events = new GameObject("EventSystem");
        events.AddComponent<EventSystem>();
        var module = events.AddComponent<InputSystemUIInputModule>();
        var uiAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
            "Packages/com.unity.inputsystem/InputSystem/Runtime/Plugins/PlayerInput/DefaultInputActions.inputactions");
        var uiMap = uiAsset.FindActionMap("UI", true);
        module.actionsAsset = uiAsset;
        module.point = InputActionReference.Create(uiMap.FindAction("Point", true));
        module.leftClick = InputActionReference.Create(uiMap.FindAction("Click", true));
        module.rightClick = InputActionReference.Create(uiMap.FindAction("RightClick", true));
        module.middleClick = InputActionReference.Create(uiMap.FindAction("MiddleClick", true));
        module.scrollWheel = InputActionReference.Create(uiMap.FindAction("ScrollWheel", true));
        module.submit = InputActionReference.Create(uiMap.FindAction("Submit", true));
        module.cancel = InputActionReference.Create(uiMap.FindAction("Cancel", true));
        module.move = InputActionReference.Create(uiMap.FindAction("Navigate", true));
        return canvas;
    }

    static GameObject ImageObject(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.sprite = sprite;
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
        text.raycastTarget = false;
        return text;
    }

    static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size)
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
        image.color = Palette.Accent;
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        Text(go.transform, "Label", label, 32, Palette.Shadow, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAlignmentOptions.Center);
        return button;
    }
}
