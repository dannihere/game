using UnityEngine;

public class SafeAreaFitter : MonoBehaviour
{
    RectTransform rect;
    Rect applied;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        Apply(Screen.safeArea);
    }

    void Update()
    {
        if (applied != Screen.safeArea)
            Apply(Screen.safeArea);
    }

    public void Apply(Rect area)
    {
        if (rect == null)
            rect = GetComponent<RectTransform>();

        var width = Mathf.Max(Screen.width, 1);
        var height = Mathf.Max(Screen.height, 1);
        rect.anchorMin = new Vector2(area.xMin / width, area.yMin / height);
        rect.anchorMax = new Vector2(area.xMax / width, area.yMax / height);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        applied = area;
    }
}
