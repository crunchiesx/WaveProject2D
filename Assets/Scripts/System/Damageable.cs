using System;
using UnityEngine;

public class Damageable : MonoBehaviour, IDamageable
{
    public event EventHandler OnHealthChanged;
    public event EventHandler OnDeath;

    public Vector2 LastDamagePosition { get; private set; }

    [SerializeField] private int maxHealth = 10;

    private int currentHealth;
    private bool isDead;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(DamageProfile damageProfile, Transform damager)
    {
        if (isDead) return;

        LastDamagePosition = damager.position;
        currentHealth = Mathf.Max(currentHealth - damageProfile.damage, 0);

        KnockBack(damageProfile.knockBackPower, damager.up);

        if (currentHealth <= 0f)
        {
            Die();
        }

        OnHealthChanged?.Invoke(this, EventArgs.Empty);
    }

    public void KnockBack(float knockBackPower, Vector2 damagePosition)
    {
        if (TryGetComponent(out Rigidbody2D rigidbody2D))
        {
            rigidbody2D.AddForce(damagePosition * knockBackPower, ForceMode2D.Impulse);
        }
    }

    public void AddHealth(int amount)
    {
        if (isDead) return;

        int oldHealth = currentHealth;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);

        if (currentHealth != oldHealth)
        {
            OnHealthChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Die()
    {
        isDead = true;

        OnDeath?.Invoke(this, EventArgs.Empty);
    }

    public bool IsDead() => isDead;

    public int GetMaxHealth() => maxHealth;

    public int GetCurrentHealth() => currentHealth;
}
