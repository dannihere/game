using UnityEngine;

[CreateAssetMenu(menuName = "Demo/Character")]
public class CharacterDef : ScriptableObject
{
    public string displayName;
    public string blurb;
    public int maxHp = 5;
    public float move = 1f;
    public float attack = 1f;
    public float dodge = 1f;
    public CharacterRole role;
    public WeaponDef startingWeapon;
}

public enum CharacterRole
{
    Warrior,
    Archer,
    Mage
}
