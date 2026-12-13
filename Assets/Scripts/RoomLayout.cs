using UnityEngine;

public enum RoomShape
{
    Hall,
    Corridor,
    Obstacle
}

public class RoomLayout : MonoBehaviour
{
    public Transform floor;
    public Transform north;
    public Transform south;
    public Transform east;
    public Transform west;
    public Transform obstacle;
    public Transform door;

    void Start()
    {
        PixelArt.DressRoom(this);
    }

    public void Apply(RoomShape shape)
    {
        var hall = shape != RoomShape.Corridor;
        if (floor != null)
            floor.localScale = hall ? new Vector3(18f, 11f, 1f) : new Vector3(20f, 5.2f, 1f);
        if (north != null)
        {
            north.localPosition = new Vector3(0f, hall ? 5.5f : 2.6f, 0f);
            north.localScale = new Vector3(hall ? 18f : 20f, 1f, 1f);
        }
        if (south != null)
        {
            south.localPosition = new Vector3(0f, hall ? -5.5f : -2.6f, 0f);
            south.localScale = new Vector3(hall ? 18f : 20f, 1f, 1f);
        }
        if (east != null)
        {
            east.localPosition = new Vector3(hall ? 9f : 10f, 0f, 0f);
            east.localScale = new Vector3(1f, hall ? 12f : 6.2f, 1f);
        }
        if (west != null)
        {
            west.localPosition = new Vector3(hall ? -9f : -10f, 0f, 0f);
            west.localScale = new Vector3(1f, hall ? 12f : 6.2f, 1f);
        }
        if (obstacle != null)
            obstacle.gameObject.SetActive(shape == RoomShape.Obstacle);
        if (door != null)
            door.position = new Vector3(hall ? 7.3f : 8.2f, 0f, 0f);
        PixelArt.DressRoom(this);
    }
}
