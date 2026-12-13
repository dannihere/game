using UnityEngine;

public class TouchControlsGate : MonoBehaviour
{
    public bool ForceVisible;
    public GameObject root;

    void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (root != null)
            root.SetActive(ForceVisible || Application.isMobilePlatform);
    }
}
