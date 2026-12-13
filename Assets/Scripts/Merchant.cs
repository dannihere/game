using UnityEngine;

public class Merchant : MonoBehaviour
{
    bool greeted;

    void Update()
    {
        var player = GameObject.Find("Player");
        if (player == null)
            return;
        var close = Vector2.Distance(player.transform.position, transform.position) < 1.7f;
        var input = player.GetComponent<GameplayInput>();
        if (!close)
        {
            greeted = false;
            if (input != null)
                input.ClearInteract();
            return;
        }
        if (input != null && input.ConsumeInteract())
            Talk();
        if (!greeted)
        {
            greeted = true;
            var feel = FindAnyObjectByType<Feel>();
            if (feel != null)
                feel.FloatText(transform.position + Vector3.up * 0.8f, "按 E 交易", Palette.Accent, 5f);
        }
    }

    public void Talk()
    {
        var flow = FindAnyObjectByType<RunFlow>();
        if (flow != null)
            flow.Talk();
    }
}
