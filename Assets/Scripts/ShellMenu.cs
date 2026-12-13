using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShellMenu : MonoBehaviour
{
    public GameObject titleRoot;
    public GameObject pauseRoot;
    public GameObject settingsRoot;
    public TMP_Text emberText;
    public TMP_Text summaryText;
    public Button[] characters;
    public Button[] items;
    public Slider music;
    public Slider sfx;
    public Button againButton;
    public Button titleButton;
    public Button beginButton;
    public Button settingsButton;
    public Button pauseSettingsButton;
    public Button quitButton;
    public Button closeSettingsButton;
    public Button resumeButton;
    public Button pauseAgainButton;
    public Button pauseTitleButton;

    GameLoop loop;
    GameplayInput input;
    bool banked;
    bool paused;
    int picked;

    void Awake()
    {
        loop = FindAnyObjectByType<GameLoop>();
    }

    void OnEnable()
    {
        if (loop != null)
            loop.StateChanged += OnState;
        input = FindAnyObjectByType<GameplayInput>();
        if (input != null)
            input.PausePerformed += TogglePause;
        Wire();
        if (music != null)
            music.SetValueWithoutNotify(MetaSave.Music);
        if (sfx != null)
            sfx.SetValueWithoutNotify(MetaSave.Sfx);
        if (pauseRoot != null)
            pauseRoot.SetActive(false);
        if (settingsRoot != null)
            settingsRoot.SetActive(false);
        ShowTitle(loop == null || loop.State == RunState.Ready);
        EnsureWeaponBar();
        Refresh();
    }

    void Start()
    {
        var auto = MetaSave.ConsumeAutostart();
        if (auto < 0)
            return;
        if (!MetaSave.CharacterUnlocked(auto))
            auto = 0;
        picked = auto;
        var roster = FindAnyObjectByType<CharacterRoster>();
        if (roster != null)
            roster.Select(auto);
        var hud = FindAnyObjectByType<GameHud>();
        if (hud != null)
            hud.BeginRun();
    }

    void OnDisable()
    {
        if (loop != null)
            loop.StateChanged -= OnState;
        if (input != null)
            input.PausePerformed -= TogglePause;
        Unwire();
    }

    void Wire()
    {
        if (characters != null)
        {
            for (var i = 0; i < characters.Length; i++)
            {
                if (characters[i] == null)
                    continue;
                var index = i;
                characters[i].onClick.AddListener(() => PickCharacter(index));
            }
        }
        if (items != null)
        {
            for (var i = 0; i < items.Length; i++)
            {
                if (items[i] == null)
                    continue;
                var index = i;
                items[i].onClick.AddListener(() => PickItem(index));
            }
        }
        if (music != null)
            music.onValueChanged.AddListener(OnMusic);
        if (sfx != null)
            sfx.onValueChanged.AddListener(OnSfx);
        if (againButton != null)
            againButton.onClick.AddListener(Again);
        if (titleButton != null)
            titleButton.onClick.AddListener(ToTitle);
        if (beginButton != null)
            beginButton.onClick.AddListener(BeginPressed);
        if (settingsButton != null)
            settingsButton.onClick.AddListener(OpenSettings);
        if (pauseSettingsButton != null)
            pauseSettingsButton.onClick.AddListener(OpenSettings);
        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);
        if (closeSettingsButton != null)
            closeSettingsButton.onClick.AddListener(CloseSettings);
        if (resumeButton != null)
            resumeButton.onClick.AddListener(Resume);
        if (pauseAgainButton != null)
            pauseAgainButton.onClick.AddListener(Again);
        if (pauseTitleButton != null)
            pauseTitleButton.onClick.AddListener(ToTitle);
    }

    public void CloseSettings()
    {
        if (settingsRoot != null)
            settingsRoot.SetActive(false);
    }

    void Unwire()
    {
        if (characters != null)
        {
            for (var i = 0; i < characters.Length; i++)
            {
                if (characters[i] == null)
                    continue;
                characters[i].onClick.RemoveAllListeners();
            }
        }
        if (items != null)
        {
            for (var i = 0; i < items.Length; i++)
            {
                if (items[i] == null)
                    continue;
                items[i].onClick.RemoveAllListeners();
            }
        }
        if (music != null)
            music.onValueChanged.RemoveListener(OnMusic);
        if (sfx != null)
            sfx.onValueChanged.RemoveListener(OnSfx);
        if (againButton != null)
            againButton.onClick.RemoveListener(Again);
        if (titleButton != null)
            titleButton.onClick.RemoveListener(ToTitle);
        if (beginButton != null)
            beginButton.onClick.RemoveListener(BeginPressed);
        if (settingsButton != null)
            settingsButton.onClick.RemoveListener(OpenSettings);
        if (pauseSettingsButton != null)
            pauseSettingsButton.onClick.RemoveListener(OpenSettings);
        if (quitButton != null)
            quitButton.onClick.RemoveListener(QuitGame);
        if (closeSettingsButton != null)
            closeSettingsButton.onClick.RemoveListener(CloseSettings);
        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(Resume);
        if (pauseAgainButton != null)
            pauseAgainButton.onClick.RemoveListener(Again);
        if (pauseTitleButton != null)
            pauseTitleButton.onClick.RemoveListener(ToTitle);
    }

    void OnState(RunState state)
    {
        if (state == RunState.Won || state == RunState.Lost)
            Bank();
        if (paused && state != RunState.Running && state != RunState.Choosing)
            Resume();
        ShowTitle(state == RunState.Ready);
        Refresh();
    }

    void ShowTitle(bool show)
    {
        if (titleRoot != null)
            titleRoot.SetActive(show);
    }

    public void TogglePause()
    {
        if (settingsRoot != null && settingsRoot.activeSelf)
        {
            settingsRoot.SetActive(false);
            return;
        }
        if (paused)
        {
            Resume();
            return;
        }
        if (loop == null)
            return;
        if (loop.State != RunState.Running && loop.State != RunState.Choosing)
            return;
        paused = true;
        if (pauseRoot != null)
        {
            pauseRoot.SetActive(true);
            pauseRoot.transform.SetAsLastSibling();
        }
        var feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.HoldTime = true;
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        paused = false;
        if (pauseRoot != null)
            pauseRoot.SetActive(false);
        if (settingsRoot != null)
            settingsRoot.SetActive(false);
        var feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.HoldTime = false;
        Time.timeScale = 1f;
    }

    public void OpenSettings()
    {
        if (settingsRoot == null)
            return;
        settingsRoot.SetActive(true);
        settingsRoot.transform.SetAsLastSibling();
        if (music != null)
            music.SetValueWithoutNotify(MetaSave.Music);
        if (sfx != null)
            sfx.SetValueWithoutNotify(MetaSave.Sfx);
    }

    public void Again()
    {
        Resume();
        MetaSave.RequestAutostart(picked);
        if (loop != null)
            loop.Restart();
    }

    public void ToTitle()
    {
        Resume();
        if (loop != null)
            loop.Restart();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void BeginPressed()
    {
        var roster = FindAnyObjectByType<CharacterRoster>();
        if (roster != null)
            roster.Select(MetaSave.CharacterUnlocked(picked) ? picked : 0);
        var hud = FindAnyObjectByType<GameHud>();
        if (hud != null)
            hud.BeginRun();
    }

    void PickCharacter(int index)
    {
        if (!MetaSave.CharacterUnlocked(index))
        {
            if (!MetaSave.TryUnlockCharacter(index))
                return;
        }
        picked = index;
        var roster = FindAnyObjectByType<CharacterRoster>();
        if (roster != null)
            roster.Select(index);
        Refresh();
    }

    void PickItem(int index)
    {
        if (MetaSave.TryUnlockItem(index))
            Refresh();
    }

    void OnMusic(float value)
    {
        MetaSave.SetMusic(value);
        var audio = FindAnyObjectByType<GameAudio>();
        if (audio != null)
            audio.SetMusicGain(value);
    }

    void OnSfx(float value)
    {
        MetaSave.SetSfx(value);
        var audio = FindAnyObjectByType<GameAudio>();
        if (audio != null)
            audio.SetSfxGain(value);
    }

    void Bank()
    {
        if (banked || loop == null)
            return;
        banked = true;
        var flow = FindAnyObjectByType<RunFlow>();
        var build = FindAnyObjectByType<RunBuild>();
        var room = flow != null ? flow.RoomNumber : 1;
        var count = flow != null ? flow.RoomCount : 9;
        var gain = MetaSave.Reward(room, loop.Kills);
        MetaSave.AddEmbers(gain);
        if (summaryText == null)
            return;
        var weapon = build != null && build.Weapon != null ? build.Weapon.displayName : "没有武器";
        var gear = build != null ? build.ItemNames() : "没有道具";
        var gold = build != null ? build.Gold : 0;
        summaryText.text =
            "打到第 " + room + "/" + count + " 间\n" +
            "击杀 " + loop.Kills + "    金币 " + gold + "\n" +
            "火种 +" + gain + "    共 " + MetaSave.Embers + "\n" +
            weapon + "\n" + gear;
    }

    void Refresh()
    {
        if (emberText != null)
            emberText.text = "火种 " + MetaSave.Embers;
        RefreshWeaponBar();
        var roster = FindAnyObjectByType<CharacterRoster>();
        if (characters != null && roster != null && roster.characters != null)
        {
            for (var i = 0; i < characters.Length && i < roster.characters.Length; i++)
            {
                if (characters[i] == null || roster.characters[i] == null)
                    continue;
                var open = MetaSave.CharacterUnlocked(i);
                var label = characters[i].GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.text = open
                        ? roster.characters[i].displayName + "\n" + roster.characters[i].blurb
                        : roster.characters[i].displayName + "\n火种 " + MetaSave.CharacterCost;
                    label.color = !open ? Palette.Ink : (i == picked ? Palette.Shadow : Palette.Ink);
                }
                Paint(characters[i], open && i == picked, open);
            }
        }
        if (items == null)
            return;
        for (var i = 0; i < items.Length && i < MetaSave.LockedItems.Length; i++)
        {
            if (items[i] == null)
                continue;
            var owned = MetaSave.ItemInPool(MetaSave.LockedItems[i]);
            var label = items[i].GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = owned ? MetaSave.LockedItems[i] + "  已放入" : MetaSave.LockedItems[i] + "  " + MetaSave.ItemCost[i];
            items[i].interactable = !owned;
            Paint(items[i], false, !owned);
        }
    }

    TMP_Text weaponLabel;

    void EnsureWeaponBar()
    {
        if (titleRoot == null)
            return;
        var embers = titleRoot.transform.Find("Embers") as RectTransform;
        if (embers != null)
        {
            embers.anchorMin = new Vector2(0.5f, 0.78f);
            embers.anchorMax = new Vector2(0.5f, 0.78f);
        }
        var existingBar = titleRoot.transform.Find("WeaponBar") as RectTransform;
        if (existingBar != null)
        {
            existingBar.anchorMin = new Vector2(0.5f, 0.945f);
            existingBar.anchorMax = new Vector2(0.5f, 0.945f);
            existingBar.sizeDelta = new Vector2(760f, 34f);
            weaponLabel = existingBar.Find("Label").GetComponent<TMP_Text>();
            return;
        }
        var image = titleRoot.GetComponent<UnityEngine.UI.Image>();
        var sprite = image != null ? image.sprite : null;
        var font = emberText != null ? emberText.font : null;
        var bar = new GameObject("WeaponBar", typeof(RectTransform));
        bar.transform.SetParent(titleRoot.transform, false);
        var rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.945f);
        rect.anchorMax = new Vector2(0.5f, 0.945f);
        rect.sizeDelta = new Vector2(760f, 34f);
        weaponLabel = MakeBarText(bar.transform, "Label", font, Vector2.zero, new Vector2(420f, 32f));
        MakeCycle(bar.transform, "PrevWeapon", "上一把", sprite, font, new Vector2(-300f, 0f), -1);
        MakeCycle(bar.transform, "NextWeapon", "下一把", sprite, font, new Vector2(300f, 0f), 1);
    }

    void RefreshWeaponBar()
    {
        if (weaponLabel == null)
            return;
        var chosen = MetaSave.ChosenWeapon;
        WeaponDef found = null;
        var locked = 0;
        var build = FindAnyObjectByType<RunBuild>();
        if (build != null && build.catalog != null && build.catalog.weapons != null)
        {
            var weapons = build.catalog.weapons;
            for (var i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] == null)
                    continue;
                if (!MetaSave.WeaponUnlocked(weapons[i].displayName))
                    locked++;
                else if (weapons[i].displayName == chosen)
                    found = weapons[i];
            }
        }
        if (found == null)
            weaponLabel.text = "开局武器：角色自带";
        else
            weaponLabel.text = "开局武器：" + WeaponFamilies.Name(found.family) + " " + found.displayName;
        if (locked > 0)
            weaponLabel.text += "  · 未解锁 " + locked;
    }

    void CycleWeapon(int step)
    {
        var build = FindAnyObjectByType<RunBuild>();
        if (build == null || build.catalog == null || build.catalog.weapons == null)
            return;
        var open = new System.Collections.Generic.List<WeaponDef>();
        var weapons = build.catalog.weapons;
        for (var i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null && MetaSave.WeaponUnlocked(weapons[i].displayName))
                open.Add(weapons[i]);
        }
        if (open.Count == 0)
            return;
        var chosen = MetaSave.ChosenWeapon;
        var index = -1;
        for (var i = 0; i < open.Count; i++)
        {
            if (open[i].displayName == chosen)
                index = i;
        }
        if (index < 0)
            index = step > 0 ? 0 : open.Count - 1;
        else
            index = (index + step + open.Count) % open.Count;
        MetaSave.SetChosenWeapon(open[index].displayName);
        RefreshWeaponBar();
    }

    TMP_Text MakeBarText(Transform parent, string name, TMP_FontAsset font, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = 22f;
        text.color = Palette.Ink;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    void MakeCycle(Transform parent, string name, string caption, Sprite sprite, TMP_FontAsset font, Vector2 position, int step)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(108f, 32f);
        var image = go.AddComponent<UnityEngine.UI.Image>();
        image.sprite = sprite;
        image.color = Color.white;
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Palette.Wall;
        colors.highlightedColor = Color.Lerp(Palette.Wall, Palette.Ink, 0.16f);
        colors.pressedColor = Palette.Accent;
        colors.selectedColor = Palette.Wall;
        button.colors = colors;
        var move = step;
        button.onClick.AddListener(() => CycleWeapon(move));
        MakeBarText(go.transform, "Label", font, Vector2.zero, new Vector2(140f, 44f)).text = caption;
    }

    static void Paint(Button button, bool selected, bool enabled)
    {
        var colors = button.colors;
        var baseColor = selected ? Palette.Accent : Palette.Wall;
        if (!enabled)
            baseColor = Color.Lerp(Palette.Wall, Palette.Shadow, 0.45f);
        colors.normalColor = baseColor;
        colors.highlightedColor = Color.Lerp(baseColor, Palette.Ink, 0.16f);
        colors.pressedColor = Palette.Accent;
        colors.selectedColor = baseColor;
        colors.disabledColor = baseColor;
        button.colors = colors;
    }
}
