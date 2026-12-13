using UnityEngine;

[CreateAssetMenu(menuName = "Demo/Catalog")]
public class ContentCatalog : ScriptableObject
{
    public WeaponDef[] weapons;
    public ItemDef[] items;
}
