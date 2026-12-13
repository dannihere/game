using UnityEngine;

public class Summoner : Enemy
{
    int wave;
    float recall = 3.2f;

    public void SpawnNow()
    {
        if (wave >= 2)
            return;
        wave++;
        var route = FindAnyObjectByType<RoomRoute>();
        if (route == null)
            return;
        route.Mite((Vector2)transform.position + Vector2.left * 0.8f);
        route.Mite((Vector2)transform.position + Vector2.right * 0.8f);
    }

    void Update()
    {
        if (wave >= 2 || !CanAct)
            return;
        recall -= Time.deltaTime;
        if (recall > 0f)
            return;
        SpawnNow();
    }

    protected override void FixedUpdate()
    {
        if (TakeKnockback())
            return;
        if (!CanAct)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        var delta = (Vector2)player.position - body.position;
        var distance = delta.magnitude;
        var direction = delta / Mathf.Max(distance, 0.001f);
        if (distance < 3.4f)
            body.linearVelocity = -direction * speed * SlowScale;
        else if (distance > 5f)
            body.linearVelocity = direction * speed * SlowScale;
        else
            body.linearVelocity = Vector2.zero;
    }
}
