using UnityEngine;

public class Slow : MonoBehaviour
{
    float left;

    public float Scale => left > 0f ? 0.4f : 1f;

    public void Apply(float seconds)
    {
        if (seconds > left)
            left = seconds;
    }

    void Update()
    {
        if (left > 0f)
            left -= Time.deltaTime;
    }
}
