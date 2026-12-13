using UnityEngine;

public class Scorch : MonoBehaviour
{
    float left = 1.2f;
    float tick = 0.35f;
    float radius = 0.8f;

    public void Ignite(Vector2 point, float size, Sprite sprite)
    {
        transform.position = point;
        radius = Mathf.Max(0.5f, size);
        var renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        var color = Palette.Ranged;
        color.a = 0.45f;
        renderer.color = color;
        renderer.sortingOrder = 3;
        transform.localScale = Vector3.one * radius * 2f;
    }

    void Update()
    {
        left -= Time.deltaTime;
        var renderer = GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            var color = renderer.color;
            color.a = Mathf.Clamp01(left) * 0.45f;
            renderer.color = color;
        }

        tick -= Time.deltaTime;
        if (tick <= 0f)
        {
            tick = 0.4f;
            var hits = Physics2D.OverlapCircleAll(transform.position, radius);
            for (var i = 0; i < hits.Length; i++)
            {
                var enemy = hits[i].GetComponent<Enemy>();
                var body = hits[i].GetComponent<Health>();
                if (enemy == null || body == null || !body.IsAlive)
                    continue;
                body.Damage(1, transform.position);
            }
        }

        if (left <= 0f)
            Destroy(gameObject);
    }
}
