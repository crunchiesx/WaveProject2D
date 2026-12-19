using UnityEngine;

public class AmmoPickup : BasePickup
{
    [Space]
    [SerializeField] private WeaponTypeSO weaponTypeSO;

    [Space]
    [SerializeField] private int ammoToGiveMax = 5;
    [SerializeField] private int ammoToGiveMin = 10;

    [Space]
    [SerializeField] private SpriteRenderer ammoVisual;

    protected override void Setup()
    {
        ammoVisual.sprite = weaponTypeSO.weaponAmmoSprite;
    }

    protected override void PickUp()
    {
        WeaponManager.WeaponData weaponData = WeaponManager.Instance.GetWeaponData(weaponTypeSO.weaponType);

        int ammoToGive = Random.Range(ammoToGiveMin, ammoToGiveMax + 1);
        weaponData.totalAmmoCount = Mathf.Min(weaponData.totalAmmoCount + ammoToGive, 999);

        WeaponManager.Instance.SetWeaponData(weaponTypeSO.weaponType, weaponData);

        DestroyPickUp();
    }

    protected override void DestroyPickUp()
    {
        Destroy(gameObject);
    }
}
