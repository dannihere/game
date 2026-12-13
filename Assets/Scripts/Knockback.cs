using UnityEngine;

public class Knockback : MonoBehaviour
{
    public float Left { get; private set; }
    public Vector2 Velocity { get; private set; }
    public bool Active => Left > 0f;

    public void Apply(Vector2 direction, float speed, float time)
    {
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.up;
        Velocity = direction.normalized * speed;
        Left = time;
    }

    void Update()
    {
        if (Left > 0f)
            Left -= Time.deltaTime;
    }
}
