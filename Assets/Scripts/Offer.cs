public class Offer
{
    public WeaponDef weapon;
    public ItemDef item;

    public bool IsWeapon => weapon != null;
    public string Name => IsWeapon ? weapon.displayName : item.displayName;
    public string Description => IsWeapon ? weapon.description : item.description;
    public int Price => IsWeapon ? weapon.price : item.price;
    public BuildTag Tag => IsWeapon ? weapon.tag : item.tag;

    public static Offer FromWeapon(WeaponDef def)
    {
        return new Offer { weapon = def };
    }

    public static Offer FromItem(ItemDef def)
    {
        return new Offer { item = def };
    }
}
