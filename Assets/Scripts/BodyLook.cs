using UnityEngine;

public class BodyLook : MonoBehaviour
{
    public SpriteRenderer sprite;
    public Color resting = Color.white;
    public bool Faded;

    float flashLeft;
    Vector3 baseScale;
    bool shrinking;

    void Awake()
    {
        if (sprite == null)
            sprite = GetComponent<SpriteRenderer>();
        if (sprite != null && resting == Color.white)
            resting = sprite.color;
        baseScale = transform.localScale;
    }

    void Update()
    {
        if (sprite == null || shrinking)
            return;

        if (flashLeft > 0f)
        {
            flashLeft -= Time.unscaledDeltaTime;
            sprite.color = Palette.Ink;
            return;
        }

        var color = resting;
        if (Faded)
            color.a = 0.4f;
        sprite.color = color;
    }

    public void Flash()
    {
        flashLeft = 0.08f;
    }

    public void UseScale(Vector3 scale)
    {
        baseScale = scale;
        if (!shrinking)
            transform.localScale = scale;
    }

    public void SetResting(Color color)
    {
        resting = color;
        if (sprite != null)
            sprite.color = color;
    }

    public void Lean(float degrees)
    {
        if (shrinking)
            return;
        transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
    }

    public void Shrink()
    {
        if (shrinking)
            return;
        shrinking = true;
        StartCoroutine(ShrinkRoutine());
    }

    System.Collections.IEnumerator ShrinkRoutine()
    {
        var from = transform.localScale;
        const float duration = 0.18f;
        for (var t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            transform.localScale = Vector3.Lerp(from, Vector3.zero, t / duration);
            yield return null;
        }

        transform.localScale = Vector3.zero;
    }

    public void RestoreScale()
    {
        shrinking = false;
        transform.localScale = baseScale;
    }
}
