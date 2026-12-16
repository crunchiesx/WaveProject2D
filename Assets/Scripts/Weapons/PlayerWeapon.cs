using System;
using System.Collections;
using UnityEngine;

public class PlayerWeapon : MonoBehaviour, IHasProgress
{

    public event EventHandler OnWeaponShoot;
    public event EventHandler<IHasProgress.OnProgressChangeEventArgs> OnProgressChange;

    [Header("Scriptable Objects")]
    [SerializeField] private WeaponTypeSO weaponTypeSO;

    [Header("References")]
    [SerializeField] private Transform weaponFirePoint;

    private float fireCooldown;
    private float reloadTimer;
    private bool isShooting;
    private bool isReloading;
    public bool IsReloading => isReloading;
    public float ReloadProgress => isReloading && weaponTypeSO.weaponSettings.reloadTime > 0f
        ? Mathf.Clamp01(1f - reloadTimer / weaponTypeSO.weaponSettings.reloadTime)
        : 0f;

    private WeaponManager.WeaponData weaponData;

    private void Start()
    {
        GameInput.Instance.OnMouseLeftClick += GameInput_OnMouseLeftClick;
        GameInput.Instance.OnReloadPerformed += GameInput_OnReloadPerformed;

        if (WeaponManager.Instance.HasWeaponData(weaponTypeSO.weaponType))
        {
            weaponData = WeaponManager.Instance.GetWeaponData(weaponTypeSO.weaponType);
        }
        else
        {
            WeaponManager.WeaponData addedWeaponData = new WeaponManager.WeaponData
            {
                currentMagazineAmmoCount =
                    weaponTypeSO.weaponSettings.isAmmoInfinite ? weaponTypeSO.weaponSettings.fullMagazineAmmoCount : 0,

                totalAmmoCount =
                    weaponTypeSO.weaponSettings.isAmmoInfinite ? int.MaxValue : 0,
            };

            WeaponManager.Instance.AddWeaponData(weaponTypeSO.weaponType, addedWeaponData);
            weaponData = WeaponManager.Instance.GetWeaponData(weaponTypeSO.weaponType);
        }

        if (Player.Instance.GetCurrentPlayerWeaponTypeSO() != weaponTypeSO)
        {
            DestroyWeapon();
        }
    }

    private void GameInput_OnReloadPerformed(object sender, EventArgs e)
    {
        if (!isReloading && weaponData.currentMagazineAmmoCount != weaponTypeSO.weaponSettings.fullMagazineAmmoCount)
        {
            StartCoroutine(ReloadCurrentWeapon());
        }
    }

    private void GameInput_OnMouseLeftClick(object sender, GameInput.OnMouseLeftClickEventArgs e)
    {
        isShooting = e.isPerformed;
    }

    private void Update()
    {
        fireCooldown = Mathf.Max(fireCooldown - Time.deltaTime, 0f);

        if (isShooting && GameManager.Instance.IsGamePlaying())
        {
            Shoot();
        }
    }

    private void Shoot()
    {
        if (!isReloading)
        {
            if (!GameManager.Instance.IsGamePaused() && fireCooldown <= 0f && weaponData.currentMagazineAmmoCount > 0)
            {
                for (int i = 0; i < weaponTypeSO.weaponSettings.bulletsPerShot; i++)
                {
                    Transform bulletTransform = WeaponManager.Instance.GetAvailableBullet();

                    bulletTransform.SetPositionAndRotation(weaponFirePoint.position, weaponFirePoint.rotation);

                    Bullet bullet = bulletTransform.GetComponent<Bullet>();
                    bullet.FireBullet(weaponTypeSO.bulletSettings, Player.Instance.GetTargetMask());
                }

                SoundManager.Instance.PlaySound
                (
                    weaponTypeSO.weaponSettings.audioClipList
                    [
                        UnityEngine.Random.Range
                        (
                            0, weaponTypeSO.weaponSettings.audioClipList.Count
                        )
                    ],
                    weaponFirePoint.position,
                    weaponTypeSO.weaponSettings.audioVolume
                );

                weaponData.currentMagazineAmmoCount--;

                WeaponManager.Instance.SetWeaponData(weaponTypeSO.weaponType, weaponData);

                fireCooldown = weaponTypeSO.weaponSettings.fireRate;

                OnWeaponShoot?.Invoke(this, EventArgs.Empty);
            }

            if (OptionsManager.Instance.GetAutoReloadState() && weaponData.currentMagazineAmmoCount == 0)
            {
                StartCoroutine(ReloadCurrentWeapon());
            }
        }
    }

    private IEnumerator ReloadCurrentWeapon()
    {
        if (WeaponManager.Instance.GetWeaponData(weaponTypeSO.weaponType).totalAmmoCount <= 0) yield break;

        isReloading = true;

        reloadTimer = weaponTypeSO.weaponSettings.reloadTime;
        while (reloadTimer > 0f)
        {
            reloadTimer -= Time.deltaTime;
            OnProgressChange?.Invoke(this, new IHasProgress.OnProgressChangeEventArgs
            {
                progressNormalized = ReloadProgress
            });
            yield return null;
        }
        reloadTimer = 0f;

        int spaceLeft = weaponTypeSO.weaponSettings.fullMagazineAmmoCount - weaponData.currentMagazineAmmoCount;
        int bulletsToReload = Mathf.Min(spaceLeft, weaponData.totalAmmoCount);

        weaponData.currentMagazineAmmoCount += bulletsToReload;
        weaponData.totalAmmoCount -= bulletsToReload;

        WeaponManager.Instance.SetWeaponData(weaponTypeSO.weaponType, weaponData);

        isReloading = false;
    }

    public void DestroyWeapon()
    {
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        GameInput.Instance.OnMouseLeftClick -= GameInput_OnMouseLeftClick;
        GameInput.Instance.OnReloadPerformed -= GameInput_OnReloadPerformed;
    }

    // public Transform GetWeaponFirePoint() => weaponFirePoint;

    public WeaponTypeSO GetWeaponTypeSO() => weaponTypeSO;
}
