using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameHud : MonoBehaviour
{
    public GameLoop loop;
    public Health playerHealth;
    public GameplayInput input;
    public GameObject hudRoot;
    public GameObject readyRoot;
    public GameObject endRoot;
    public GameObject scrim;
    public TMP_Text hpText;
    public TMP_Text goalText;
    public TMP_Text titleText;
    public TMP_Text endText;
    public TMP_Text goldText;
    public TMP_Text weaponText;
    public TMP_Text statText;
    public TMP_Text synergyText;
    public RunBuild build;
    public RunFlow flow;
    public CanvasGroup fade;

    Coroutine fadeRoutine;
    bool begun;
    Coroutine hpPop;
    Coroutine bannerPop;
    GameAudio audio;
    Vector3 hpBaseScale = Vector3.one;
    int shownHp = -1;

    void Awake()
    {
        var font = CreateFont();
        foreach (var text in GetComponentsInChildren<TMP_Text>(true))
            text.font = font;

        if (titleText != null)
            titleText.text = "选一个上路";
        if (hpText != null)
            hpBaseScale = hpText.rectTransform.localScale;
    }

    void OnEnable()
    {
        if (loop != null)
            loop.StateChanged += OnState;
        if (input != null)
        {
            input.StartPerformed += BeginRun;
            input.RestartPerformed += OnRestart;
        }
        foreach (var button in GetComponentsInChildren<Button>(true))
        {
            if (button.gameObject.name == "Start")
                button.onClick.AddListener(BeginRun);
            else
                button.onClick.AddListener(Click);
        }
        Apply(loop != null ? loop.State : RunState.Ready);
        PlayFade();
    }

    void OnDisable()
    {
        if (loop != null)
            loop.StateChanged -= OnState;
        if (input != null)
        {
            input.StartPerformed -= BeginRun;
            input.RestartPerformed -= OnRestart;
        }
        foreach (var button in GetComponentsInChildren<Button>(true))
        {
            button.onClick.RemoveListener(Click);
            button.onClick.RemoveListener(BeginRun);
        }
    }

    void Update()
    {
        if (loop == null || playerHealth == null)
            return;
        if (loop.State != RunState.Running && loop.State != RunState.Choosing)
            return;

        hpText.text = LifeLine();
        var room = flow != null ? flow.RoomNumber : 1;
        var choosing = loop.State == RunState.Choosing;
        if (flow != null)
            goalText.text = flow.InShop ? "和商人交易，买完再离开" : choosing ? flow.RoomLabel : flow.GoalLine(loop.EnemiesAlive);
        else
            goalText.text = "第 " + room + "/3 间  清掉这个房间  " + loop.EnemiesAlive;
        if (build != null)
        {
            if (goldText != null)
                goldText.text = "金币 " + build.Gold;
            if (weaponText != null && build.Weapon != null)
            {
                var kitName = playerHealth.GetComponent<ClassKit>();
                weaponText.text = kitName != null
                    ? build.Weapon.displayName + "   Q" + kitName.SkillName + "  R" + kitName.UltimateName
                    : build.Weapon.displayName;
            }
            if (statText != null)
            {
                statText.text =
                    "伤害 " + build.DamageStat +
                    "   移速 " + Mathf.RoundToInt(build.MoveMultiplier * 100f) + "%" +
                    "   护甲 " + build.Armor +
                    "   暴击 " + Mathf.RoundToInt(build.CritChance * 100f) + "%" +
                    "   拾取 " + build.PickupRadius.ToString("0.0") +
                    "   攻击 " + build.AttackInterval.ToString("0.00") + "秒";
            }
            if (synergyText != null)
            {
                var show = !choosing && build.SynergyText.Length > 0;
                synergyText.gameObject.SetActive(show);
                synergyText.text = build.SynergyText;
            }
        }
        if (shownHp >= 0 && playerHealth.Current != shownHp)
        {
            if (hpPop != null)
                StopCoroutine(hpPop);
            hpPop = StartCoroutine(Ease.Tween(0.15f, value =>
            {
                if (hpText != null)
                    hpText.rectTransform.localScale = hpBaseScale * Mathf.Lerp(1.22f, 1f, value);
            }, Ease.OutCubic, false));
        }
        shownHp = playerHealth.Current;
    }

    void OnState(RunState state)
    {
        Apply(state);
        PlayFade();
        if (state == RunState.Won)
            PlaySting();
        if (endText != null && (state == RunState.Won || state == RunState.Lost))
        {
            if (bannerPop != null)
                StopCoroutine(bannerPop);
            endText.rectTransform.localScale = Vector3.zero;
            bannerPop = StartCoroutine(Ease.Tween(0.35f, value =>
            {
                if (endText != null)
                    endText.rectTransform.localScale = Vector3.one * value;
            }, Ease.OutBack));
        }
    }

    string LifeLine()
    {
        var line = "生命 " + playerHealth.Current + "/" + playerHealth.maxHp;
        var kit = playerHealth.GetComponent<ClassKit>();
        if (kit != null)
            line += "   法力 " + kit.Mana + "/" + kit.MaxMana;
        return line;
    }

    public void BeginRun()
    {
        if (begun)
            return;
        if (loop != null && loop.State != RunState.Ready && loop.State != RunState.Running)
            return;
        begun = true;
        Click();
        var roster = FindAnyObjectByType<CharacterRoster>();
        if (roster != null)
            roster.Apply();
        if (playerHealth != null)
        {
            var kit = playerHealth.GetComponent<ClassKit>();
            if (kit == null)
                kit = playerHealth.gameObject.AddComponent<ClassKit>();
            kit.Adopt();
        }
        var chosen = MetaSave.ChosenWeapon;
        if (build != null && !string.IsNullOrEmpty(chosen) && MetaSave.WeaponUnlocked(chosen) && build.catalog != null)
        {
            var weapons = build.catalog.weapons;
            for (var i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] != null && weapons[i].displayName == chosen)
                {
                    build.Equip(weapons[i]);
                    break;
                }
            }
        }
        if (loop != null && loop.State == RunState.Ready)
            loop.StartRun();
        var route = FindAnyObjectByType<RoomRoute>();
        if (route != null)
            route.Begin();
    }

    void OnRestart()
    {
        if (loop == null || (loop.State != RunState.Won && loop.State != RunState.Lost))
            return;
        var shell = FindAnyObjectByType<ShellMenu>();
        if (shell != null)
            shell.Again();
        else
        {
            Click();
            loop.Restart();
        }
    }

    void Click()
    {
        if (audio == null)
            audio = FindAnyObjectByType<GameAudio>();
        if (audio != null)
            audio.Play(audio.Click, 0.65f);
    }

    void PlaySting()
    {
        if (audio == null)
            audio = FindAnyObjectByType<GameAudio>();
        if (audio != null)
            audio.Play(audio.Sting, 0.8f);
    }

    void Apply(RunState state)
    {
        var running = state == RunState.Running;
        var choosing = state == RunState.Choosing;
        var ended = state == RunState.Won || state == RunState.Lost;

        if (hudRoot != null)
            hudRoot.SetActive(running || choosing || ended);
        if (readyRoot != null)
            readyRoot.SetActive(false);
        if (endRoot != null)
            endRoot.SetActive(ended);
        if (ended && goalText != null)
            goalText.text = "";
        if (scrim != null)
            scrim.SetActive(!running);

        if (playerHealth != null && hpText != null)
            hpText.text = LifeLine();
        if (loop != null && goalText != null)
        {
            if (flow != null)
                goalText.text = state == RunState.Choosing ? flow.RoomLabel : flow.GoalLine(loop.EnemiesAlive);
            else
                goalText.text = "清掉这个房间  " + loop.EnemiesAlive;
        }
        if (endText != null && ended)
            endText.text = state == RunState.Won ? "匣主倒下了" : "你倒下了";
        ShowBody(running || choosing);
    }

    void ShowBody(bool show)
    {
        if (playerHealth == null)
            return;
        var renderers = playerHealth.GetComponentsInChildren<SpriteRenderer>(true);
        for (var i = 0; i < renderers.Length; i++)
            renderers[i].enabled = show;
    }

    void PlayFade()
    {
        if (fade == null)
            return;
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Fade());
    }

    static TMP_FontAsset CreateFont()
    {
        var os = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "SimHei", "SimSun", "Arial" },
            64);
        return TMP_FontAsset.CreateFontAsset(os);
    }

    System.Collections.IEnumerator Fade()
    {
        fade.blocksRaycasts = false;
        fade.interactable = false;
        const float half = 0.15f;
        for (var t = 0f; t < half; t += Time.unscaledDeltaTime)
        {
            fade.alpha = t / half;
            yield return null;
        }

        for (var t = 0f; t < half; t += Time.unscaledDeltaTime)
        {
            fade.alpha = 1f - (t / half);
            yield return null;
        }

        fade.alpha = 0f;
    }
}
