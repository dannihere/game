using UnityEngine;

[CreateAssetMenu(menuName = "Demo/Weapon")]
public class WeaponDef : ScriptableObject
{
    public string displayName;
    public string description;
    public BuildTag tag;
    public WeaponKind kind;
    public int damage = 1;
    public float cooldown = 0.34f;
    public float range = 1.45f;
    public float radius = 1.05f;
    public float arcDegrees = 110f;
    public float shotSpeed = 11f;
    public float explosionRadius = 1.55f;
    public int shotCount = 1;
    public float spreadDegrees;
    public bool pierce;
    public int orbitCount = 1;
    public float knock = 1f;
    public bool linger;
    public bool rush;
    public bool push;
    public int price = 20;
    public WeaponFamily family;
}
