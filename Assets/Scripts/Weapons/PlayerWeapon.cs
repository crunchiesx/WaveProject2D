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

    [Header("Aim Correction Distances (world units from player)")]
    [Tooltip("Shoot straight along the barrel inside this radius, before weapon spread.")]
    [SerializeField, Min(0f)] private float straightShotDistance = 0.75f;
    [SerializeField, Min(0f)] private float closeAimDistance = 1f;
    [SerializeField, Min(0f)] private float mediumAimDistance = 2f;
    [SerializeField, Min(0f)] private float fullAimDistance = 3f;

    [Header("Aim Correction Limits (degrees)")]
    [SerializeField, Range(0f, 180f)] private float closeAimCorrection = 5f;
    [SerializeField, Range(0f, 180f)] private float mediumAimCorrection = 15f;
    [SerializeField, Range(0f, 180f)] private float maxAimCorrection = 30f;

    [Tooltip("Ignore cursor positions this close to the muzzle, in world units.")]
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

        LoadWeaponData();

        if (Player.Instance.GetCurrentPlayerWeaponTypeSO() != weaponTypeSO)
        {
            DestroyWeapon();
        }
    }

    private void LoadWeaponData()
    {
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

    private void OnValidate()
    {
        closeAimDistance = Mathf.Max(closeAimDistance, straightShotDistance + 0.01f);
        mediumAimDistance = Mathf.Max(mediumAimDistance, closeAimDistance + 0.01f);
        fullAimDistance = Mathf.Max(fullAimDistance, mediumAimDistance + 0.01f);
        mediumAimCorrection = Mathf.Min(mediumAimCorrection, maxAimCorrection);
        closeAimCorrection = Mathf.Min(closeAimCorrection, mediumAimCorrection);
    }

    private float GetAimLimit(float distance)
    {
        if (distance <= straightShotDistance) return 0f;

        if (distance < closeAimDistance)
        {
            float progress = Mathf.InverseLerp(straightShotDistance, closeAimDistance, distance);
            return Mathf.Lerp(0f, closeAimCorrection, progress);
        }

        if (distance < mediumAimDistance)
        {
            float progress = Mathf.InverseLerp(closeAimDistance, mediumAimDistance, distance);
            return Mathf.Lerp(closeAimCorrection, mediumAimCorrection, progress);
        }

        float fullProgress = Mathf.InverseLerp(mediumAimDistance, fullAimDistance, distance);
        return Mathf.Lerp(mediumAimCorrection, maxAimCorrection, fullProgress);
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

        // Use the player's center for range so every side-held weapon feels consistent.
        Vector2 cursor = ray.GetPoint(distance);
        float limit = GetAimLimit(Vector2.Distance(Player.Instance.transform.position, cursor));
        Vector2 toCursor = cursor - (Vector2)origin;

        if (limit <= 0f) return forward;
        if (toCursor.sqrMagnitude <= aimDeadZone * aimDeadZone) return forward;

        float angle = Vector2.SignedAngle(weaponFirePoint.up, toCursor);
        float correction = Mathf.Clamp(angle, -limit, limit);
        return Quaternion.Euler(0f, 0f, correction) * forward;
    }

    private void Shoot()
    {
        if (isReloading) return;

        if (!GameManager.Instance.IsGamePaused() && fireCooldown <= 0f && weaponData.currentMagazineAmmoCount > 0)
        {
            FireProjectiles();
            PlayShotSound();

            weaponData.currentMagazineAmmoCount--;
            WeaponManager.Instance.SetWeaponData(weaponTypeSO.weaponType, weaponData);

            fireCooldown = weaponTypeSO.weaponSettings.fireRate;
            OnWeaponShoot?.Invoke(this, EventArgs.Empty);
        }

        // An empty magazine can also trigger a reload without a shot on this frame.
        if (OptionsManager.Instance.GetAutoReloadState() && weaponData.currentMagazineAmmoCount == 0)
        {
            StartCoroutine(ReloadCurrentWeapon());
        }
    }

    private void FireProjectiles()
    {
        Quaternion shotRotation = GetShotRotation();

        for (int i = 0; i < weaponTypeSO.weaponSettings.bulletsPerShot; i++)
        {
            Transform projectile = WeaponManager.Instance.GetAvailableBullet();
            projectile.SetPositionAndRotation(weaponFirePoint.position, shotRotation);

            Bullet bullet = projectile.GetComponent<Bullet>();
            bullet.FireBullet(
                weaponTypeSO.bulletSettings,
                Player.Instance.GetTargetMask(),
                Player.Instance.transform.position);
        }
    }

    private void PlayShotSound()
    {
        var clips = weaponTypeSO.weaponSettings.audioClipList;
        int index = UnityEngine.Random.Range(0, clips.Count);

        SoundManager.Instance.PlaySound(clips[index], weaponFirePoint.position, weaponTypeSO.weaponSettings.audioVolume);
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

    public WeaponTypeSO GetWeaponTypeSO() => weaponTypeSO;
}
