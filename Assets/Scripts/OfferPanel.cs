using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class OfferPanel : MonoBehaviour
{
    public GameObject root;
    public RectTransform column;
    public TMP_Text title;
    public UnityEngine.UI.Button[] slots;
    public TMP_Text[] names;
    public TMP_Text[] bodies;
    public TMP_Text[] feet;
    public UnityEngine.UI.Button refresh;
    public UnityEngine.UI.Button leave;
    public TMP_Text goldText;
    public GameObject shopBar;

    RunBuild build;
    RunFlow flow;
    bool shop;
    int refreshCost;

    public void Show(
        string heading,
        List<Offer> offers,
        RunBuild owner,
        bool asShop,
        int cost,
        RunFlow ownerFlow)
    {
        build = owner;
        flow = ownerFlow;
        shop = asShop;
        refreshCost = cost;
        if (root != null)
            root.SetActive(true);
        if (title != null)
            title.text = heading;
        if (shopBar != null)
            shopBar.SetActive(asShop);

        var first = -1;
        for (var i = 0; i < slots.Length; i++)
        {
            var visible = offers != null && i < offers.Count;
            if (slots[i] != null)
                slots[i].gameObject.SetActive(visible);
            if (!visible)
                continue;

            var offer = offers[i];
            var gone = shop && flow != null && flow.OfferSold(i);
            if (names[i] != null)
            {
                var tag = RunBuild.TagName(offer.Tag);
                names[i].text = tag.Length > 0 ? offer.Name + "  ·  " + tag : offer.Name;
            }
            if (bodies[i] != null && build != null)
                bodies[i].text = build.Describe(offer);

            var index = i;
            slots[i].onClick.RemoveAllListeners();
            slots[i].onClick.AddListener(() => OnSlot(index));
            if (!gone && first < 0)
                first = i;
        }

        if (refresh != null)
        {
            refresh.onClick.RemoveAllListeners();
            refresh.onClick.AddListener(OnRefresh);
        }
        if (leave != null)
        {
            leave.onClick.RemoveAllListeners();
            leave.onClick.AddListener(OnLeave);
        }

        ApplyMoney(offers);
        if (column != null)
        {
            column.localScale = Vector3.one * 0.94f;
            StartCoroutine(Ease.Tween(0.18f, value =>
            {
                if (column != null)
                    column.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, value);
            }, Ease.OutCubic));
        }

        if (first >= 0 && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(slots[first].gameObject);
    }

    public void Hide()
    {
        shop = false;
        if (root != null)
            root.SetActive(false);
    }

    void Update()
    {
        if (!shop || root == null || !root.activeSelf || flow == null)
            return;
        ApplyMoney(null);
    }

    void ApplyMoney(List<Offer> offers)
    {
        if (goldText != null && build != null)
            goldText.text = "持有 " + build.Gold;

        for (var i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null || !slots[i].gameObject.activeSelf)
                continue;
            if (feet[i] == null)
                continue;
            if (!shop)
            {
                slots[i].interactable = true;
                feet[i].text = "拿走";
                feet[i].color = Palette.Accent;
                continue;
            }

            if (flow != null && flow.OfferSold(i))
            {
                slots[i].interactable = false;
                feet[i].text = "已买";
                feet[i].color = Palette.Ink;
                continue;
            }

            var afford = flow != null && flow.CanBuy(i);
            var price = flow != null ? flow.OfferPrice(i) : 0;
            if (offers != null && i < offers.Count)
                price = offers[i].Price;
            slots[i].interactable = afford;
            feet[i].text = afford ? price + " 金币" : "钱不够";
            feet[i].color = afford ? Palette.Accent : Palette.Melee;
        }

        if (refresh != null)
        {
            var can = flow != null && flow.CanRefresh();
            refresh.interactable = can;
            var label = refresh.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.color = can ? Palette.Shadow : Palette.Ink;
        }
    }

    void OnSlot(int index)
    {
        Click();
        if (flow != null)
            flow.Choose(index);
    }

    void OnRefresh()
    {
        Click();
        if (flow != null)
            flow.Refresh();
    }

    void OnLeave()
    {
        Click();
        if (flow != null)
            flow.Leave();
    }

    void Click()
    {
        var audio = FindAnyObjectByType<GameAudio>();
        if (audio != null)
            audio.Play(audio.Click, 0.65f);
    }
}
