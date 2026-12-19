using System;
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Animator), typeof(PlayerWeapon))]
public class PlayerVisual : MonoBehaviour
{
    private static readonly int Shoot = Animator.StringToHash("Shoot");
    private static readonly int ReloadProgress = Animator.StringToHash("ReloadProgress");
    private static readonly int Reloading = Animator.StringToHash("IsReloading");
    private static readonly int Dead = Animator.StringToHash("IsDead");
    private static readonly int Hit = Animator.StringToHash("Hit");

    private Animator animator;
    private PlayerWeapon weapon;
    private Player player;
    private Damageable health;
    private int previousHealth;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        weapon = GetComponent<PlayerWeapon>();

        player = Player.Instance;
        health = player.GetPlayerDamageable();
    }

    private void OnEnable()
    {
        previousHealth = health.GetCurrentHealth();

        weapon.OnWeaponShoot += HandleShoot;
        health.OnHealthChanged += HandleHealthChanged;
        health.OnDeath += HandleDeath;

        animator.SetBool(Dead, health.IsDead());
    }

    private void OnDisable()
    {
        weapon.OnWeaponShoot -= HandleShoot;
        health.OnHealthChanged -= HandleHealthChanged;
        health.OnDeath -= HandleDeath;
    }

    private void Update()
    {
        if (health.IsDead()) return;

        animator.SetBool(Reloading, weapon.IsReloading);

        if (weapon.IsReloading)
        {
            animator.SetFloat(ReloadProgress, weapon.ReloadProgress);
        }
    }

    private void HandleShoot(object sender, EventArgs e)
    {
        if (!health.IsDead()) animator.SetTrigger(Shoot);
    }

    private void HandleHealthChanged(object sender, EventArgs e)
    {
        int currentHealth = health.GetCurrentHealth();

        if (currentHealth < previousHealth && !health.IsDead())
        {
            animator.SetTrigger(Hit);
        }

        previousHealth = currentHealth;
    }

    private void HandleDeath(object sender, EventArgs e)
    {
        animator.ResetTrigger(Shoot);
        animator.ResetTrigger(Hit);
        animator.SetBool(Dead, true);
    }
}
