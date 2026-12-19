using System;
using UnityEngine;

public class EnemyVisual : MonoBehaviour
{
    private static readonly int ENEMY_MOVEMENT_HASH = Animator.StringToHash("Movement");
    private static readonly int ENEMY_HIT_HASH = Animator.StringToHash("Hit");
    private static readonly int ENEMY_ATTACK_HASH = Animator.StringToHash("Attack");
    private static readonly int ENEMY_DEATH_HASH = Animator.StringToHash("Death");

    [SerializeField] private EnemyAI enemyAI;
    [SerializeField] private Damageable damageable;

    private Animator animator;
    private SpriteRenderer sprite;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        damageable.OnHealthChanged += Damageable_OnHealthChanged;
        damageable.OnDeath += Damageable_OnDeath;
        enemyAI.OnEnemyAttack += EnemyAI_OnEnemyAttack;
    }

    private void Update()
    {
        animator.SetBool(ENEMY_MOVEMENT_HASH, enemyAI.IsMoving());
    }

    private void Damageable_OnHealthChanged(object sender, EventArgs e)
    {
        if (damageable.IsDead()) return;

        animator.SetTrigger(ENEMY_HIT_HASH);
    }

    private void EnemyAI_OnEnemyAttack(object sender, EventArgs e)
    {
        animator.SetTrigger(ENEMY_ATTACK_HASH);
    }

    private void Damageable_OnDeath(object sender, EventArgs e)
    {
        sprite.sortingOrder = 0;

        animator.ResetTrigger(ENEMY_HIT_HASH);
        animator.ResetTrigger(ENEMY_ATTACK_HASH);
        animator.SetTrigger(ENEMY_DEATH_HASH);
    }

    // Called by the attack and death animation clips.
    public void OnAnimationHit() => enemyAI.AttackTargetBox();

    public void OnAnimationDeath() => enemyAI.DestroyEnemy();
}
