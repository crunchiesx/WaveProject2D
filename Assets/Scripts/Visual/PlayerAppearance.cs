using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Player), typeof(Damageable))]
public sealed class PlayerAppearance : MonoBehaviour
{
    public enum Beanie { Red, Black, Blue, Olive }
    public enum Jacket { Charcoal, Navy, Brown, ArmyGreen }
    public enum Bag { Navy, Tan, Black, Olive }
    public enum Pants { Gray, Denim, Black }
    public enum Boots { Brown, Black }

    [Header("Courier outfit")]
    [SerializeField] private Beanie beanie;
    [SerializeField] private Jacket jacket;
    [SerializeField] private Bag bag;
    [SerializeField] private Pants pants;
    [SerializeField] private Boots boots;

    [Header("Blood buildup")]
    [SerializeField, Range(0, 1)] private float blood;
    [SerializeField, Range(0, 1)] private float perHit = .16f;
    [SerializeField, Range(0, 1)] private float perKill = .045f;

    [Tooltip("Kills at or beyond this distance in world units add no blood.")]
    [SerializeField, Min(0f)] private float maximumBloodDistance = 2.5f;

    [Tooltip("Within this distance the full close kill multiplier applies.")]
    [SerializeField, Min(0f)] private float fullBloodDistance = .5f;
    [SerializeField, Min(0f)] private float closeKillMultiplier = 2f;

    [Header("Blood decay")]
    [SerializeField] private bool enableBloodDecay = true;

    [Tooltip("Seconds after a hit or nearby kill before blood starts fading.")]
    [SerializeField, Min(0f)] private float bloodDecayDelay = 10f;

    [Tooltip("Blood removed per second. 0.02 removes two percentage points.")]
    [SerializeField, Min(0f)] private float bloodDecayRate = .02f;

    [Tooltip("Automatic fading stops here. ClearBlood still removes all blood.")]
    [SerializeField, Range(0, 1)] private float minimumBlood = 0f;

    [Header("Renderers")]
    [SerializeField] private SpriteRenderer feet;
    [SerializeField] private SpriteRenderer shadow;

    private static readonly int OutfitId = Shader.PropertyToID("_Outfit");
    private static readonly int BootsId = Shader.PropertyToID("_Boots");
    private static readonly int BloodId = Shader.PropertyToID("_Blood");
    private static readonly int BloodMapId = Shader.PropertyToID("_BloodMap");

    private CourierBloodMap bloodMap;
    private SpriteRenderer upper;
    private MaterialPropertyBlock properties;

    private Player player;
    private GameManager game;
    private Damageable health;

    private int previousHealth;
    private float timeSinceBlood;
    private float syncedBlood;
    private bool needsRefresh;

    public float BloodLevel => blood;

    private void Start()
    {
        properties = new MaterialPropertyBlock();
        bloodMap = new CourierBloodMap();

        player = GetComponent<Player>();
        health = GetComponent<Damageable>();
        game = GameManager.Instance;
        previousHealth = health.GetCurrentHealth();

        player.OnCurrentWeaponChange += OnWeaponChanged;
        health.OnHealthChanged += OnHealthChanged;
        health.OnDeath += OnDeath;
        if (game) game.OnEnemyKilled += OnKill;

        SyncBloodLevel();
        bloodMap.Flush();

        OnWeaponChanged(this, EventArgs.Empty);
    }

    private void OnDestroy()
    {
        bloodMap?.Dispose();

        if (player) player.OnCurrentWeaponChange -= OnWeaponChanged;
        if (game) game.OnEnemyKilled -= OnKill;

        if (!health) return;

        health.OnHealthChanged -= OnHealthChanged;
        health.OnDeath -= OnDeath;
    }

    private void OnValidate()
    {
        fullBloodDistance = Mathf.Min(fullBloodDistance, maximumBloodDistance);
        needsRefresh = true;
    }

    private void LateUpdate()
    {
        SyncBloodLevel();

        // Scaled time stops during pause. Weapon changes only refresh the renderers.
        UpdateBloodDecay(Time.deltaTime);
        syncedBlood = blood;

        bloodMap.Flush();

        if (needsRefresh) Refresh();
    }

    // Starting values and Inspector edits bypass AddBlood. Only generate missing
    // coverage on increases. Decreases use the same thresholds as normal decay.
    private void SyncBloodLevel()
    {
        if (blood == syncedBlood) return;

        if (blood == 0f)
        {
            bloodMap.Clear();
        }
        else if (blood > syncedBlood)
        {
            bloodMap.FillTo(syncedBlood, blood);
        }

        syncedBlood = blood;
        timeSinceBlood = 0f;
        needsRefresh = true;
    }

    private void UpdateBloodDecay(float deltaTime)
    {
        if (!enableBloodDecay || deltaTime <= 0f || blood <= minimumBlood || health.IsDead()) return;

        timeSinceBlood += deltaTime;

        if (timeSinceBlood <= bloodDecayDelay || bloodDecayRate <= 0f) return;

        // Only fade for the part of this frame that falls after the delay.
        float fadeTime = Mathf.Min(deltaTime, timeSinceBlood - bloodDecayDelay);
        blood = Mathf.MoveTowards(blood, minimumBlood, bloodDecayRate * fadeTime);
        needsRefresh = true;
    }

    public void SetOutfit(Beanie hat, Jacket coat, Bag satchel, Pants trousers, Boots shoes)
    {
        beanie = hat;
        jacket = coat;
        bag = satchel;
        pants = trousers;
        boots = shoes;
        needsRefresh = true;
    }

    public void ClearBlood()
    {
        bloodMap?.Clear();

        blood = 0f;
        syncedBlood = 0f;
        timeSinceBlood = 0f;
        needsRefresh = true;
    }

    private void OnKill(Vector2 deathPosition)
    {
        if (health.IsDead()) return;

        Vector2 offset = deathPosition - (Vector2)transform.position;
        if (offset.sqrMagnitude >= maximumBloodDistance * maximumBloodDistance) return;

        float falloff = Mathf.InverseLerp(fullBloodDistance, maximumBloodDistance, offset.magnitude);
        float amount = perKill * closeKillMultiplier * (1f - falloff);

        AddBlood(amount, offset);
    }

    private void OnHealthChanged(object sender, EventArgs args)
    {
        int current = health.GetCurrentHealth();

        if (current < previousHealth)
        {
            AddBlood(perHit, health.LastDamagePosition - (Vector2)transform.position);
        }

        previousHealth = current;
    }

    private void OnDeath(object sender, EventArgs args)
    {
        if (shadow) shadow.enabled = false;
    }

    private void AddBlood(float amount, Vector2 worldOffset)
    {
        if (amount <= 0f) return;

        SyncBloodLevel();

        // Fresh splatter postpones fading even when already fully covered.
        timeSinceBlood = 0f;

        float before = blood;
        blood = Mathf.Clamp01(blood + amount);
        syncedBlood = blood;

        Vector2 localDirection = transform.InverseTransformDirection(worldOffset);
        bloodMap.Splash(localDirection, amount, before, blood);
        needsRefresh = true;
    }

    private void OnWeaponChanged(object sender, EventArgs args)
    {
        Transform weapon = player.GetCurrentPlayerWeapon();
        upper = weapon ? weapon.GetComponent<SpriteRenderer>() : null;
        Refresh();
    }

    private void Refresh()
    {
        needsRefresh = false;
        Apply(feet);
        Apply(upper);
    }

    private void Apply(SpriteRenderer target)
    {
        if (!target) return;

        target.GetPropertyBlock(properties);
        properties.SetVector(OutfitId, new Vector4((int)beanie, (int)jacket, (int)bag, (int)pants));
        properties.SetFloat(BootsId, (int)boots);
        properties.SetFloat(BloodId, blood);
        properties.SetTexture(BloodMapId, bloodMap.Texture);
        target.SetPropertyBlock(properties);
    }
}
