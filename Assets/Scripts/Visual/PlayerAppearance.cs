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
    private MaterialPropertyBlock properties;
    private Player player;
    private GameManager game;
    private Damageable health;
    private int previousHealth;
    private float timeSinceBlood;
    private bool dirty;

    private void Start()
    {
        properties = new MaterialPropertyBlock();
        player = GetComponent<Player>();
        health = GetComponent<Damageable>();
        game = GameManager.Instance;
        previousHealth = health.GetCurrentHealth();
        player.OnCurrentWeaponChange += Refresh;
        health.OnHealthChanged += OnHealthChanged;
        health.OnDeath += OnDeath;
        if (game) game.OnEnemyKilled += OnKill;
        Refresh();
    }

    private void OnDestroy()
    {
        if (player) player.OnCurrentWeaponChange -= Refresh;
        if (game) game.OnEnemyKilled -= OnKill;
        if (!health) return;
        health.OnHealthChanged -= OnHealthChanged;
        health.OnDeath -= OnDeath;
    }

    private void OnValidate()
    {
        fullBloodDistance = Mathf.Min(fullBloodDistance, maximumBloodDistance);
        dirty = true;
    }

    private void LateUpdate()
    {
        // Scaled time stops during pause. Weapon changes only refresh the renderers.
        UpdateBloodDecay(Time.deltaTime);
        if (dirty) Refresh();
    }

    private void UpdateBloodDecay(float deltaTime)
    {
        if (!enableBloodDecay || deltaTime <= 0f || blood <= minimumBlood || health.IsDead()) return;

        timeSinceBlood += deltaTime;
        if (timeSinceBlood <= bloodDecayDelay || bloodDecayRate <= 0f) return;

        // Only fade for the part of this frame that falls after the delay.
        float fadeTime = Mathf.Min(deltaTime, timeSinceBlood - bloodDecayDelay);
        blood = Mathf.MoveTowards(blood, minimumBlood, bloodDecayRate * fadeTime);
        dirty = true;
    }

    public void SetOutfit(Beanie hat, Jacket coat, Bag satchel, Pants trousers, Boots shoes)
    {
        beanie = hat;
        jacket = coat;
        bag = satchel;
        pants = trousers;
        boots = shoes;
        dirty = true;
    }

    public void ClearBlood()
    {
        blood = 0;
        timeSinceBlood = 0f;
        dirty = true;
    }

    private void OnKill(Vector2 deathPosition)
    {
        if (health.IsDead()) return;

        float distance = Vector2.Distance(transform.position, deathPosition);
        if (distance >= maximumBloodDistance) return;

        float falloff = Mathf.InverseLerp(fullBloodDistance, maximumBloodDistance, distance);
        AddBlood(perKill * closeKillMultiplier * (1f - falloff));
    }

    private void OnHealthChanged(object sender, EventArgs args)
    {
        int current = health.GetCurrentHealth();
        if (current < previousHealth) AddBlood(perHit);
        previousHealth = current;
    }

    private void OnDeath(object sender, EventArgs args)
    {
        if (shadow) shadow.enabled = false;
    }

    private void AddBlood(float amount)
    {
        if (amount <= 0f) return;
        // Fresh splatter postpones fading even when already fully covered.
        timeSinceBlood = 0f;
        if (blood >= 1f) return;
        blood = Mathf.Clamp01(blood + amount);
        dirty = true;
    }

    private void Refresh(object sender = null, EventArgs args = null)
    {
        dirty = false;
        Apply(feet);
        Transform weapon = player.GetCurrentPlayerWeapon();
        if (weapon) Apply(weapon.GetComponent<SpriteRenderer>());
    }

    private void Apply(SpriteRenderer target)
    {
        if (!target) return;
        target.GetPropertyBlock(properties);
        properties.SetVector(OutfitId, new Vector4((int)beanie, (int)jacket, (int)bag, (int)pants));
        properties.SetFloat(BootsId, (int)boots);
        properties.SetFloat(BloodId, blood);
        target.SetPropertyBlock(properties);
    }
}
