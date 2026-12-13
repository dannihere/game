using UnityEngine;

public class BodyBob : MonoBehaviour
{
    public float amount = 0.045f;
    public float speed = 2.2f;

    Vector3 origin;

    void Awake()
    {
        origin = transform.localPosition;
    }

    void Update()
    {
        var next = origin;
        next.y += Mathf.Sin(Time.time * speed) * amount;
        transform.localPosition = next;
    }
}
