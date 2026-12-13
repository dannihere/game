using UnityEngine;

public class Coin : MonoBehaviour
{
    public int value = 4;

    RunBuild build;
    Transform player;
    Feel feel;
    bool homing;
    bool taken;

    public void SetValue(int amount)
    {
        value = amount;
        Resolve();
    }

    void Awake()
    {
        var view = GetComponent<SpriteRenderer>();
        if (view == null)
            view = GetComponentInChildren<SpriteRenderer>();
        if (view == null)
            return;
        view.sprite = PixelArt.Coin();
        view.color = Color.white;
        transform.localScale = Vector3.one * 1.3f;
    }

    void Resolve()
    {
        if (build == null)
            build = FindAnyObjectByType<RunBuild>();
        if (player == null)
        {
            var found = GameObject.Find("Player");
            if (found != null)
                player = found.transform;
        }
        if (feel == null)
            feel = FindAnyObjectByType<Feel>();
    }

    void Update()
    {
        if (taken)
            return;
        Resolve();
        if (build == null || player == null)
            return;

        var loop = FindAnyObjectByType<GameLoop>();
        if (loop != null && loop.State != RunState.Running && loop.State != RunState.Choosing)
            return;

        var delta = (Vector2)player.position - (Vector2)transform.position;
        var radius = build.PickupRadius;
        if (!homing && delta.sqrMagnitude <= radius * radius)
            homing = true;
        if (!homing)
            return;

        transform.position = Vector3.MoveTowards(transform.position, player.position, 10f * Time.deltaTime);
        if (delta.magnitude <= 0.3f)
            CollectNow(true);
    }

    public int CollectNow(bool announce)
    {
        if (taken)
            return 0;
        taken = true;
        Resolve();
        var paid = value;
        if (build != null)
            build.AddGold(paid);
        if (announce && feel != null)
            feel.FloatText(transform.position, "+" + paid, Palette.Accent, 5f);
        Destroy(gameObject);
        return paid;
    }
}
