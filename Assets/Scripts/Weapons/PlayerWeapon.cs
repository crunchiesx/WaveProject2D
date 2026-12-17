using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerWeapon : MonoBehaviour, IHasProgress
{

    public event EventHandler OnWeaponShoot;
    public event EventHandler<IHasProgress.OnProgressChangeEventArgs> OnProgressChange;

    [Header("Scriptable Objects")]
    [SerializeField] private WeaponTypeSO weaponTypeSO;

    [Header("References")]
    [SerializeField] private Transform weaponFirePoint;

    [Header("Cursor Aim")]
    [SerializeField, Range(0f, 180f)] private float maxAimCorrection = 30f;
    [SerializeField, Min(0f)] private float aimDeadZone = 0.1f;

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

    private Quaternion GetShotRotation()
    {
        Camera camera = Camera.main;
        Mouse mouse = Mouse.current;
        Quaternion forward = weaponFirePoint.rotation;
        if (camera == null || mouse == null) return forward;

        Vector3 origin = weaponFirePoint.position;
        Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
        Plane gameplayPlane = new Plane(Vector3.forward, origin);
        if (!gameplayPlane.Raycast(ray, out float distance)) return forward;

        Vector2 toCursor = ray.GetPoint(distance) - origin;
        if (toCursor.sqrMagnitude <= aimDeadZone * aimDeadZone) return forward;

        float angle = Vector2.SignedAngle(weaponFirePoint.up, toCursor);
        float correction = Mathf.Clamp(angle, -maxAimCorrection, maxAimCorrection);
        return Quaternion.Euler(0f, 0f, correction) * forward;
    }

    private void Shoot()
    {
        if (!isReloading)
        {
            if (!GameManager.Instance.IsGamePaused() && fireCooldown <= 0f && weaponData.currentMagazineAmmoCount > 0)
            {
                Quaternion shotRotation = GetShotRotation();
                for (int i = 0; i < weaponTypeSO.weaponSettings.bulletsPerShot; i++)
                {
                    Transform bulletTransform = WeaponManager.Instance.GetAvailableBullet();

                    bulletTransform.SetPositionAndRotation(weaponFirePoint.position, shotRotation);

                    Bullet bullet = bulletTransform.GetComponent<Bullet>();
                    bullet.FireBullet(weaponTypeSO.bulletSettings, Player.Instance.GetTargetMask(),
                        Player.Instance.transform.position);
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
