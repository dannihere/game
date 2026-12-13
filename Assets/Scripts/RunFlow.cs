using System.Collections.Generic;
using UnityEngine;

public class RunFlow : MonoBehaviour
{
    public GameLoop loop;
    public RunBuild build;
    public OfferPanel panel;
    public Transform player;
    public Transform[] rooms;
    public RoomRoute route;
    public int refreshCost = 8;

    public int RoomNumber => route != null ? route.Index + 1 : roomIndex + 1;
    public int RoomCount => route != null ? route.Count : 9;
    public string RoomLabel => "第 " + RoomNumber + "/" + RoomCount + " 间";
    public bool ChoiceOpen => mode != Mode.None;
    public bool DoorWaiting { get; private set; }
    public bool InShop => mode == Mode.Shop;
    public int OfferCount => offers.Count;

    public string GoalLine(int alive)
    {
        if (route != null && route.Kind == NodeKind.Shop)
        {
            if (mode == Mode.Shop)
                return "和商人交易，买完再离开";
            return "走近商人，按 E 交易";
        }
        if (DoorWaiting)
            return "走进东边的门";
        if (route != null && route.Kind == NodeKind.Boss)
            return "打倒匣主  " + alive;
        if (route != null && route.Index == 0)
            return RoomLabel + "  WASD 移动  左键攻击  空格闪避  Q 技能  R 大招";
        return RoomLabel + "  清掉这个房间  " + alive;
    }

    enum Mode
    {
        None,
        Draft,
        Shop
    }

    readonly List<Offer> offers = new List<Offer>();
    readonly List<bool> sold = new List<bool>();
    Mode mode;
    int roomIndex;

    void OnEnable()
    {
        if (loop != null)
            loop.RoomCleared += OnCleared;
    }

    void OnDisable()
    {
        if (loop != null)
            loop.RoomCleared -= OnCleared;
    }

    public string OfferName(int index)
    {
        if (index < 0 || index >= offers.Count)
            return "";
        return offers[index].Name;
    }

    public int OfferPrice(int index)
    {
        if (index < 0 || index >= offers.Count)
            return 0;
        return build != null ? build.ShopPrice(offers[index].Price) : offers[index].Price;
    }

    public bool OfferIsWeapon(int index)
    {
        return index >= 0 && index < offers.Count && offers[index].IsWeapon;
    }

    public bool CanBuy(int index)
    {
        if (mode != Mode.Shop || index < 0 || index >= offers.Count || sold[index])
            return false;
        return build != null && build.Gold >= OfferPrice(index);
    }

    public bool OfferSold(int index)
    {
        return mode == Mode.Shop && index >= 0 && index < sold.Count && sold[index];
    }

    public bool CanRefresh()
    {
        if (mode != Mode.Shop || build == null || build.Gold < refreshCost)
            return false;
        return build.RemainingCount() > 0;
    }

    public void Choose(int index)
    {
        if (index < 0 || index >= offers.Count || build == null)
            return;
        if (mode == Mode.Draft)
        {
            build.Take(offers[index]);
            Advance();
            return;
        }
        if (mode != Mode.Shop || sold[index] || !build.Spend(OfferPrice(index)))
            return;
        build.Take(offers[index]);
        sold[index] = true;
        Bind();
    }

    public void Refresh()
    {
        if (!CanRefresh() || !build.Spend(refreshCost))
            return;
        offers.Clear();
        offers.AddRange(build.Draw(3, false));
        sold.Clear();
        for (var i = 0; i < offers.Count; i++)
            sold.Add(false);
        Bind();
    }

    public void Talk()
    {
        if (route == null || route.Kind != NodeKind.Shop || mode == Mode.Shop)
            return;
        if (loop == null || loop.State != RunState.Running)
            return;
        loop.EnterChoice();
        OpenShop();
    }

    public void Leave()
    {
        if (mode != Mode.Shop)
            return;
        Advance();
    }

    public void UseDoor()
    {
        if (!DoorWaiting || loop == null || loop.State != RunState.Running)
            return;
        DoorWaiting = false;
        if (route != null)
            route.CloseDoor();
        loop.EnterChoice();
        OpenDraft();
    }

    void OnCleared()
    {
        if (loop == null || loop.State != RunState.Running)
            return;
        Vacuum();
        if (route != null)
        {
            if (route.Kind == NodeKind.Boss)
            {
                loop.Win();
                return;
            }
            DoorWaiting = true;
            route.OpenDoor();
            return;
        }

        if (rooms == null || roomIndex >= rooms.Length - 1)
        {
            loop.Win();
            return;
        }

        loop.EnterChoice();
        if (roomIndex == 0)
            OpenDraft();
        else
            OpenShop();
    }

    void OpenDraft()
    {
        mode = Mode.Draft;
        offers.Clear();
        offers.AddRange(build.Draw(3, true));
        sold.Clear();
        for (var i = 0; i < offers.Count; i++)
            sold.Add(false);
        if (offers.Count == 0)
        {
            Advance();
            return;
        }
        Bind();
    }

    void OpenShop()
    {
        mode = Mode.Shop;
        offers.Clear();
        offers.AddRange(build.Draw(3, false));
        sold.Clear();
        for (var i = 0; i < offers.Count; i++)
            sold.Add(false);
        Bind();
    }

    void Bind()
    {
        if (panel == null)
            return;
        var title = mode == Mode.Shop ? "花掉这袋金币" : "选一张带走";
        panel.Show(title, offers, build, mode == Mode.Shop, refreshCost, this);
    }

    void Advance()
    {
        mode = Mode.None;
        DoorWaiting = false;
        if (panel != null)
            panel.Hide();
        if (route != null)
        {
            route.Advance();
            if (route.Kind == NodeKind.Shop)
            {
                if (loop != null)
                    loop.ResumeCombat();
                return;
            }
            if (loop != null)
                loop.ResumeCombat();
            return;
        }

        roomIndex++;
        if (rooms != null && roomIndex < rooms.Length && rooms[roomIndex] != null)
            rooms[roomIndex].gameObject.SetActive(true);

        if (player != null)
        {
            player.position = Vector3.zero;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = Vector2.zero;
                body.linearVelocity = Vector2.zero;
            }
        }

        var feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.PrepareActors();
        if (loop != null)
            loop.ResumeCombat();
    }

    void Vacuum()
    {
        var drops = FindObjectsByType<Pickup>();
        for (var i = 0; i < drops.Length; i++)
        {
            if (drops[i] != null)
                drops[i].CollectNow();
        }
        var coins = FindObjectsByType<Coin>();
        var sum = 0;
        for (var i = 0; i < coins.Length; i++)
            sum += coins[i].CollectNow(false);
        if (sum <= 0 || player == null)
            return;
        var feel = FindAnyObjectByType<Feel>();
        if (feel != null)
            feel.FloatText(player.position, "+" + sum, Palette.Accent, 6f);
        var audio = FindAnyObjectByType<GameAudio>();
        if (audio != null)
            audio.Play(audio.Pickup, 0.55f);
    }
}
