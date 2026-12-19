using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(110)]
public sealed class WeaponHotbarUI : MonoBehaviour
{
    [Serializable]
    private class Slot
    {
        public WeaponTypeSO weapon;
        public Button button;
        public GameObject circle;
    }

    private const float SlotLiftDuration = 0.2f;
    private const float SlotLiftHeight = 12f;
    private const float AmmoPulseDuration = 0.12f;

    private static readonly Color32 EmptyAmmoColor = new Color32(248, 92, 69, 255);
    private static readonly Color32 NormalAmmoColor = new Color32(255, 235, 198, 255);

    [Header("Weapons")]
    [SerializeField] private Slot[] slots;
    [SerializeField] private TMP_Text magazine;
    [SerializeField] private TMP_Text reserve;
    [SerializeField] private RawImage reloadPaint;

    private GameManager game;
    private GameInput input;
    private WeaponManager weapons;

    private Player player;
    private PlayerWeapon activeWeapon;
    private HUDBrushFill reloadBar;

    private int previousAmmo = -1;
    private float pulseTimeRemaining;

    private RectTransform selectedCard;
    private Vector2 cardRestPosition;
    private float liftTimeRemaining;

    private void Start()
    {
        game = GameManager.Instance;
        input = GameInput.Instance;
        weapons = WeaponManager.Instance;
        player = Player.Instance;
        reloadBar = new HUDBrushFill(reloadPaint);

        BindWeaponButtons();
        SubscribeToEvents();
        RefreshWeapon();
    }

    private void LateUpdate()
    {
        if (game.IsGamePaused()) return;

        UpdateSlotLift();
        UpdateAmmoPulse();
        UpdateReloadBar();
    }

    private void BindWeaponButtons()
    {
        foreach (Slot slot in slots)
        {
            slot.button.onClick.AddListener(() => Equip(slot));
        }
    }

    private void SubscribeToEvents()
    {
        player.OnCurrentWeaponChange += OnWeaponChanged;
        weapons.OnWeaponDataDictionaryChange += OnAmmoChanged;

        input.OnHotbar_1_Performed += EquipFirstSlot;
        input.OnHotbar_2_Performed += EquipSecondSlot;
        input.OnHotbar_3_Performed += EquipThirdSlot;
        input.OnHotbar_4_Performed += EquipFourthSlot;
    }

    private void OnDestroy()
    {
        if (player) player.OnCurrentWeaponChange -= OnWeaponChanged;
        if (weapons) weapons.OnWeaponDataDictionaryChange -= OnAmmoChanged;

        if (!input) return;

        input.OnHotbar_1_Performed -= EquipFirstSlot;
        input.OnHotbar_2_Performed -= EquipSecondSlot;
        input.OnHotbar_3_Performed -= EquipThirdSlot;
        input.OnHotbar_4_Performed -= EquipFourthSlot;
    }

    private void OnWeaponChanged(object sender, EventArgs e) => RefreshWeapon();

    private void OnAmmoChanged(object sender, EventArgs e) => RefreshAmmo();

    // Weapon selection

    private void EquipFirstSlot(object sender, EventArgs e) => Equip(slots[0]);

    private void EquipSecondSlot(object sender, EventArgs e) => Equip(slots[1]);

    private void EquipThirdSlot(object sender, EventArgs e) => Equip(slots[2]);

    private void EquipFourthSlot(object sender, EventArgs e) => Equip(slots[3]);

    private void Equip(Slot slot)
    {
        if (!game.IsGamePlaying() || game.IsGamePaused()) return;

        player.SetCurrentPlayerWeapon(slot.weapon);
    }

    private void RefreshWeapon()
    {
        activeWeapon = player.GetCurrentPlayerWeapon().GetComponent<PlayerWeapon>();
        SelectCard(activeWeapon.GetWeaponTypeSO());

        previousAmmo = -1;
        pulseTimeRemaining = 0f;
        magazine.transform.localScale = Vector3.one;
        reloadPaint.enabled = false;

        RefreshAmmo();
    }

    private void SelectCard(WeaponTypeSO equipped)
    {
        // A second selection can interrupt the previous card's lift.
        if (selectedCard)
        {
            selectedCard.anchoredPosition = cardRestPosition;
        }

        selectedCard = null;

        foreach (Slot slot in slots)
        {
            bool isEquipped = slot.weapon == equipped;
            slot.circle.SetActive(isEquipped);

            if (!isEquipped) continue;

            selectedCard = (RectTransform)slot.button.transform;
            cardRestPosition = selectedCard.anchoredPosition;
            liftTimeRemaining = SlotLiftDuration;
        }
    }

    private void UpdateSlotLift()
    {
        if (!selectedCard || liftTimeRemaining <= 0f) return;

        liftTimeRemaining = Mathf.Max(0f, liftTimeRemaining - Time.deltaTime);

        float phase = liftTimeRemaining / SlotLiftDuration;
        float height = SlotLiftHeight * Mathf.Sin(phase * Mathf.PI);

        selectedCard.anchoredPosition = cardRestPosition + Vector2.up * height;
    }

    // Ammunition and reloading

    private void RefreshAmmo()
    {
        if (!activeWeapon) return;

        WeaponTypeSO weapon = activeWeapon.GetWeaponTypeSO();

        if (!weapons.HasWeaponData(weapon.weaponType)) return;

        WeaponManager.WeaponData data = weapons.GetWeaponData(weapon.weaponType);
        int count = data.currentMagazineAmmoCount;

        if (count < previousAmmo)
        {
            pulseTimeRemaining = AmmoPulseDuration;
        }

        previousAmmo = count;

        magazine.SetText("{0}/{1}", (float)count, weapon.weaponSettings.fullMagazineAmmoCount);
        magazine.color = count == 0 ? EmptyAmmoColor : NormalAmmoColor;

        if (weapon.weaponSettings.isAmmoInfinite)
        {
            reserve.text = "INF";
        }
        else
        {
            reserve.SetText("{0}", data.totalAmmoCount);
        }
    }

    private void UpdateAmmoPulse()
    {
        if (pulseTimeRemaining <= 0f) return;

        pulseTimeRemaining = Mathf.Max(0f, pulseTimeRemaining - Time.deltaTime);
        magazine.transform.localScale = Vector3.one * (1f + pulseTimeRemaining);
    }

    private void UpdateReloadBar()
    {
        if (!activeWeapon || !activeWeapon.IsReloading)
        {
            if (reloadPaint.enabled) reloadPaint.enabled = false;
            return;
        }

        reloadBar.SetFill(activeWeapon.ReloadProgress);
    }
}
