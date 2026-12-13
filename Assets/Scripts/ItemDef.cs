using UnityEngine;

[CreateAssetMenu(menuName = "Demo/Item")]
public class ItemDef : ScriptableObject
{
    public string displayName;
    public string description;
    public BuildTag tag;
    public ItemEffect effect;
    public float amount = 1f;
    public int price = 20;
}
