using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform bulletImpactPrefab;
    [SerializeField] private Transform bloodImpactPrefab;

    private BulletSettings bulletSettings;

    private float randomBulletSpeed;
    private float randomBulletLifeTime;
    private Rigidbody2D bulletRb;
    private LayerMask hitMask;
    private readonly RaycastHit2D[] barrelHit = new RaycastHit2D[1];

    private void Awake()
    {
        bulletRb = GetComponent<Rigidbody2D>();
    }

    public void FireBullet(BulletSettings bulletSettings, LayerMask layerMask, Vector2 shooterPosition)
    {
        SetBulletSettings(bulletSettings);
        SetHitMask(layerMask);

        randomBulletSpeed = Random.Range(bulletSettings.bulletSpeedMin, bulletSettings.bulletSpeedMax);
        randomBulletLifeTime = Random.Range(bulletSettings.bulletLifeTimeMin, bulletSettings.bulletLifeTimeMax);

        float randomAngle = Random.Range(-bulletSettings.spreadAngle, bulletSettings.spreadAngle);
        transform.rotation = Quaternion.Euler(0f, 0f, transform.eulerAngles.z + randomAngle);

        bulletRb.linearVelocity = Vector2.zero;
        bulletRb.angularVelocity = 0f;

        // The muzzle can already be inside or past a close target. Resolve the
        // first solid contact before launching, using the same damage path.
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(hitMask);
        if (Physics2D.Linecast(shooterPosition, transform.position, filter, barrelHit) > 0)
        {
            transform.position = barrelHit[0].point;
            Impact(barrelHit[0].collider.gameObject);
            return;
        }

        bulletRb.AddForce(transform.up * randomBulletSpeed, ForceMode2D.Impulse);
    }

    private void Update()
    {
        HandleLifeTime();
    }

    private void HandleLifeTime()
    {
        randomBulletLifeTime -= Time.deltaTime;

        if (randomBulletLifeTime <= 0f)
        {
            HideObject(bulletImpactPrefab);
        }
    }

    private void HideObject(Transform impactPrefab)
    {
        Transform ImpactTransform = Instantiate(impactPrefab, transform.position, Quaternion.identity);
        Destroy(ImpactTransform.gameObject, impactPrefab.GetComponent<Animator>().runtimeAnimatorController.animationClips[0].length);
        gameObject.SetActive(false);
    }

    public void SetBulletSettings(BulletSettings bulletSettings)
    {
        this.bulletSettings = bulletSettings;
    }

    public void SetHitMask(LayerMask hitMask)
    {
        this.hitMask = hitMask;
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        if (!gameObject.activeSelf || ((1 << other.gameObject.layer) & hitMask) == 0) return;
        Impact(other.gameObject);
    }

    private void Impact(GameObject target)
    {
        if (target.TryGetComponent(out IDamageable damageable))
        {
            damageable.TakeDamage(bulletSettings.damageProfile, transform);

            HideObject(bloodImpactPrefab);
        }
        else
        {
            HideObject(bulletImpactPrefab);
        }
    }
}
