using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildStage5
{
    static Sprite white;

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Room.unity");
        white = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/White.png");
        var ready = FindNamed("Ready");
        var end = FindNamed("End");
        var game = FindNamed("Game");
        if (ready == null || end == null || game == null || white == null)
            return "missing ready=" + (ready != null) + " end=" + (end != null) + " game=" + (game != null) + " white=" + (white != null);

        ready.SetActive(false);
        var parent = ready.transform.parent;
        Remove(parent, "Title");
        Remove(parent, "Pause");
        Remove(parent, "Settings");
        Remove(end.transform, "Summary");
        Remove(end.transform, "ToTitle");

        var title = Title(parent);
        var pause = Pause(parent);
        var settings = Settings(parent);
        var summary = Text(end.transform, "Summary", "", 28, Palette.Ink, new Vector2(0.5f, 0.42f), new Vector2(880f, 220f));
        var again = end.transform.Find("Restart");
        if (again != null)
        {
            var rect = again.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.18f);
            rect.anchorMax = new Vector2(0.5f, 0.18f);
            rect.anchoredPosition = new Vector2(-190f, 0f);
            var label = again.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = "再来一局";
            var button = again.GetComponent<Button>();
            while (button.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(button.onClick, 0);
        }
        var toTitle = Button(end.transform, "ToTitle", "回标题", new Vector2(0.5f, 0.18f), new Vector2(190f, 0f), new Vector2(280f, 76f), false);

        var shell = game.GetComponent<ShellMenu>();
        if (shell == null)
            shell = game.AddComponent<ShellMenu>();
        shell.titleRoot = title;
        shell.pauseRoot = pause;
        shell.settingsRoot = settings;
        shell.emberText = title.transform.Find("Embers").GetComponent<TMP_Text>();
        shell.summaryText = summary;
        shell.characters = new[]
        {
            title.transform.Find("Char0").GetComponent<Button>(),
            title.transform.Find("Char1").GetComponent<Button>(),
            title.transform.Find("Char2").GetComponent<Button>()
        };
        shell.items = new[]
        {
            title.transform.Find("Item0").GetComponent<Button>(),
            title.transform.Find("Item1").GetComponent<Button>(),
            title.transform.Find("Item2").GetComponent<Button>(),
            title.transform.Find("Item3").GetComponent<Button>(),
            title.transform.Find("Item4").GetComponent<Button>(),
            title.transform.Find("Item5").GetComponent<Button>()
        };
        shell.music = settings.transform.Find("Music").GetComponent<Slider>();
        shell.sfx = settings.transform.Find("Sfx").GetComponent<Slider>();
        shell.beginButton = title.transform.Find("BeginButton").GetComponent<Button>();
        shell.settingsButton = title.transform.Find("SettingsButton").GetComponent<Button>();
        shell.quitButton = title.transform.Find("QuitButton").GetComponent<Button>();
        shell.closeSettingsButton = settings.transform.Find("CloseSettings").GetComponent<Button>();
        shell.resumeButton = pause.transform.Find("ResumeButton").GetComponent<Button>();
        shell.pauseAgainButton = pause.transform.Find("AgainButton").GetComponent<Button>();
        shell.pauseSettingsButton = pause.transform.Find("SettingsButton").GetComponent<Button>();
        shell.pauseTitleButton = pause.transform.Find("TitleButton").GetComponent<Button>();
        shell.againButton = again != null ? again.GetComponent<Button>() : null;
        shell.titleButton = toTitle;
        pause.SetActive(false);
        settings.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "stage5";
    }

    static GameObject FindNamed(string name)
    {
        foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            var found = FindChild(root.transform, name);
            if (found != null)
                return found.gameObject;
        }
        return null;
    }

    static Transform FindChild(Transform parent, string name)
    {
        if (parent.name == name)
            return parent;
        for (var i = 0; i < parent.childCount; i++)
        {
            var found = FindChild(parent.GetChild(i), name);
            if (found != null)
                return found;
        }
        return null;
    }

    static void Remove(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null)
            Object.DestroyImmediate(child.gameObject);
    }

    static GameObject Title(Transform parent)
    {
        var root = Screen(parent, "Title");
        Text(root.transform, "Heading", "匣中", 64, Palette.Accent, new Vector2(0.5f, 0.86f), new Vector2(800f, 90f));
        Text(root.transform, "Embers", "火种 0", 28, Palette.Ink, new Vector2(0.5f, 0.78f), new Vector2(640f, 44f));
        var xs = new[] { -400f, 0f, 400f };
        for (var i = 0; i < 3; i++)
            Button(root.transform, "Char" + i, "角色", new Vector2(0.5f, 0.64f), new Vector2(xs[i], 0f), new Vector2(360f, 128f), false);
        var ixs = new[] { -300f, 0f, 300f };
        for (var i = 0; i < 6; i++)
        {
            var y = i < 3 ? 0.48f : 0.39f;
            var x = ixs[i % 3];
            Button(root.transform, "Item" + i, "道具", new Vector2(0.5f, y), new Vector2(x, 0f), new Vector2(270f, 64f), false);
        }
        Button(root.transform, "BeginButton", "开始", new Vector2(0.5f, 0.26f), Vector2.zero, new Vector2(300f, 80f), true);
        Button(root.transform, "SettingsButton", "设置", new Vector2(0.5f, 0.15f), new Vector2(-170f, 0f), new Vector2(240f, 68f), false);
        Button(root.transform, "QuitButton", "退出", new Vector2(0.5f, 0.15f), new Vector2(170f, 0f), new Vector2(240f, 68f), false);
        return root;
    }

    static GameObject Pause(Transform parent)
    {
        var root = Screen(parent, "Pause");
        Text(root.transform, "Heading", "暂停", 56, Palette.Accent, new Vector2(0.5f, 0.72f), new Vector2(600f, 80f));
        Button(root.transform, "ResumeButton", "继续", new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(320f, 72f), true);
        Button(root.transform, "AgainButton", "重开", new Vector2(0.5f, 0.46f), Vector2.zero, new Vector2(320f, 72f), false);
        Button(root.transform, "SettingsButton", "设置", new Vector2(0.5f, 0.36f), Vector2.zero, new Vector2(320f, 72f), false);
        Button(root.transform, "TitleButton", "回标题", new Vector2(0.5f, 0.26f), Vector2.zero, new Vector2(320f, 72f), false);
        return root;
    }

    static GameObject Settings(Transform parent)
    {
        var root = Screen(parent, "Settings");
        Text(root.transform, "Heading", "设置", 56, Palette.Accent, new Vector2(0.5f, 0.72f), new Vector2(600f, 80f));
        Text(root.transform, "MusicLabel", "音乐", 28, Palette.Ink, new Vector2(0.5f, 0.58f), new Vector2(120f, 40f));
        var musicLabel = root.transform.Find("MusicLabel").GetComponent<RectTransform>();
        musicLabel.anchoredPosition = new Vector2(-260f, 0f);
        MakeSlider(root.transform, "Music", new Vector2(0.5f, 0.58f), new Vector2(80f, 0f));
        Text(root.transform, "SfxLabel", "音效", 28, Palette.Ink, new Vector2(0.5f, 0.46f), new Vector2(120f, 40f));
        root.transform.Find("SfxLabel").GetComponent<RectTransform>().anchoredPosition = new Vector2(-260f, 0f);
        MakeSlider(root.transform, "Sfx", new Vector2(0.5f, 0.46f), new Vector2(80f, 0f));
        Button(root.transform, "CloseSettings", "返回", new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(280f, 72f), true);
        return root;
    }

    static GameObject Screen(Transform parent, string name)
    {
        var root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var image = root.AddComponent<Image>();
        image.sprite = white;
        image.color = Palette.Shadow;
        image.raycastTarget = true;
        return root;
    }

    static TMP_Text Text(Transform parent, string name, string value, float size, Color color, Vector2 anchor, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = box;
        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size, bool accent)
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
        image.color = Color.white;
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        var normal = accent ? Palette.Accent : Palette.Wall;
        colors.normalColor = normal;
        colors.highlightedColor = Color.Lerp(normal, Palette.Ink, 0.16f);
        colors.pressedColor = Palette.Accent;
        colors.selectedColor = normal;
        colors.disabledColor = Color.Lerp(Palette.Wall, Palette.Shadow, 0.4f);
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
        textRect.offsetMin = new Vector2(12f, 8f);
        textRect.offsetMax = new Vector2(-12f, -8f);
        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 28f;
        text.color = accent ? Palette.Shadow : Palette.Ink;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return button;
    }

    static Slider MakeSlider(Transform parent, string name, Vector2 anchor, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(420f, 28f);
        var slider = go.AddComponent<Slider>();

        var bg = new GameObject("Background", typeof(RectTransform));
        bg.transform.SetParent(go.transform, false);
        var bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.5f);
        bgRect.anchorMax = new Vector2(1f, 0.5f);
        bgRect.sizeDelta = new Vector2(0f, 8f);
        var bgImage = bg.AddComponent<Image>();
        bgImage.sprite = white;
        bgImage.color = Palette.Wall;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        var fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
        fillAreaRect.offsetMin = new Vector2(8f, -4f);
        fillAreaRect.offsetMax = new Vector2(-8f, 4f);
        var fill = new GameObject("Fill", typeof(RectTransform));
        fill.transform.SetParent(fillArea.transform, false);
        var fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        var fillImage = fill.AddComponent<Image>();
        fillImage.sprite = white;
        fillImage.color = Palette.Accent;

        var handle = new GameObject("Handle", typeof(RectTransform));
        handle.transform.SetParent(go.transform, false);
        var handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(22f, 22f);
        var handleImage = handle.AddComponent<Image>();
        handleImage.sprite = white;
        handleImage.color = Palette.Ink;

        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        var navigation = slider.navigation;
        navigation.mode = Navigation.Mode.None;
        slider.navigation = navigation;
        return slider;
    }
}
