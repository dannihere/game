using UnityEngine;

public class RoomDoor : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() == null)
            return;
        var flow = FindAnyObjectByType<RunFlow>();
        if (flow != null)
            flow.UseDoor();
    }
}
