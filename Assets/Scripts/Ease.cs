using System;
using System.Collections;
using UnityEngine;

public static class Ease
{
    public static float OutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - Mathf.Pow(1f - t, 3f);
    }

    public static float OutBack(float t)
    {
        const float c = 1.70158f;
        t = Mathf.Clamp01(t);
        return 1f + (c + 1f) * Mathf.Pow(t - 1f, 3f) + c * Mathf.Pow(t - 1f, 2f);
    }

    public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease, bool unscaled = true)
    {
        if (duration <= 0f)
        {
            apply(1f);
            yield break;
        }

        for (var t = 0f; t < 1f; t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) / duration)
        {
            apply(ease(t));
            yield return null;
        }

        apply(1f);
    }
}
