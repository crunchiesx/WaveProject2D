using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(110)]
public sealed class HealthBarUI : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private RawImage healthPaint;
    [SerializeField, Range(0, 1)] private float criticalLevel = 0.25f;

    [Header("Portrait")]
    [SerializeField] private GameObject[] portraits;
    [SerializeField] private RawImage blood;
    [SerializeField] private RawImage bloodHeavy;

    private Damageable health;
    private PlayerAppearance appearance;
    private HUDBrushFill healthBar;

    private int displayedBloodPercent = -1;
    private bool isHealthCritical;

    private void Start()
    {
        Player player = Player.Instance;
        health = player.GetPlayerDamageable();
        appearance = player.GetComponent<PlayerAppearance>();
        healthBar = new HUDBrushFill(healthPaint);

        health.OnHealthChanged += OnHealthChanged;

        RefreshHealth();
    }

    private void OnDestroy()
    {
        if (health) health.OnHealthChanged -= OnHealthChanged;
    }

    private void LateUpdate()
    {
        if (GameManager.Instance.IsGamePaused()) return;

        UpdatePortraitBlood();
        UpdateHealthWarning();
    }

    private void OnHealthChanged(object sender, EventArgs e) => RefreshHealth();

    private void RefreshHealth()
    {
        int current = health.GetCurrentHealth();
        int maximum = health.GetMaxHealth();
        float ratio = Mathf.Clamp01((float)current / Mathf.Max(1, maximum));

        healthText.SetText("{0}/{1}", (float)current, maximum);
        healthBar.SetFill(ratio);

        isHealthCritical = ratio <= criticalLevel;
        healthPaint.color = Color.white;

        int portraitIndex = GetPortraitIndex(ratio);

        for (int i = 0; i < portraits.Length; i++)
        {
            portraits[i].SetActive(i == portraitIndex);
        }
    }

    private int GetPortraitIndex(float healthRatio)
    {
        // The prefab orders portraits from healthy to critical.
        if (isHealthCritical) return 3;
        if (healthRatio <= 0.5f) return 2;
        if (healthRatio <= 0.75f) return 1;

        return 0;
    }

    private void UpdateHealthWarning()
    {
        if (!isHealthCritical) return;

        float opacity = 0.74f + 0.26f * Mathf.Cos(Time.time * 8f);
        healthPaint.color = new Color(1f, 1f, 1f, opacity);
    }

    private void UpdatePortraitBlood()
    {
        int percent = appearance ? Mathf.RoundToInt(appearance.BloodLevel * 100f) : 0;

        if (displayedBloodPercent == percent) return;

        displayedBloodPercent = percent;

        float lightOpacity = Mathf.Clamp01(percent * 0.018f);
        float heavyOpacity = Mathf.InverseLerp(30f, 100f, percent);

        blood.color = new Color(1f, 1f, 1f, lightOpacity);
        bloodHeavy.color = new Color(0.55f, 0.42f, 0.42f, heavyOpacity);
    }
}
