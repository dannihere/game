using UnityEngine;
using UnityEngine.UI;

public class CharacterRoster : MonoBehaviour
{
    public CharacterDef[] characters;
    public int selected;
    public Button[] buttons;

    void OnEnable()
    {
        if (buttons == null)
            return;
        for (var i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null)
                continue;
            var index = i;
            buttons[i].onClick.AddListener(() => Select(index));
        }
        Paint();
    }

    public void Select(int index)
    {
        if (characters == null || index < 0 || index >= characters.Length)
            return;
        if (!MetaSave.CharacterUnlocked(index))
            return;
        selected = index;
        Paint();
    }

    public void Apply()
    {
        if (characters == null || selected < 0 || selected >= characters.Length)
            return;
        var build = FindAnyObjectByType<RunBuild>();
        if (build == null)
            return;
        build.ApplyCharacter(characters[selected], build.GetComponent<Health>());
    }

    void Paint()
    {
        if (buttons == null)
            return;
        for (var i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null)
                continue;
            var on = i == selected;
            var colors = buttons[i].colors;
            colors.normalColor = on ? Palette.Accent : Palette.Wall;
            colors.highlightedColor = Color.Lerp(colors.normalColor, Palette.Ink, 0.18f);
            colors.pressedColor = Palette.Accent;
            colors.selectedColor = colors.normalColor;
            buttons[i].colors = colors;
            var label = buttons[i].GetComponentInChildren<TMPro.TMP_Text>();
            if (label != null)
                label.color = on ? Palette.Shadow : Palette.Ink;
        }
    }
}
