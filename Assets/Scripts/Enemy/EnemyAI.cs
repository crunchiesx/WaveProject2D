using System;
using System.Collections;
using NavMeshPlus.Extensions;
using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public event EventHandler OnEnemyAttack;

    [Header("Attack Settings")]
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private float attackCircle;
    [SerializeField] private LayerMask targetMask;

    [Space]
    [SerializeField] private DamageProfile damageProfile;

    [Header("Loot Settings")]
    [SerializeField] private int lootSpawnMin;
    [SerializeField] private int lootSpawnMax;
    [Range(0.0f, 1.0f)][SerializeField] private float lootSpawnChance;

    [Header("References")]
    [SerializeField] private Transform hitPoint;

    private Transform target;
    private NavMeshAgent enemyAgent;
    private Damageable enemyDamageable;

    private float destinationUpdateTimer = 0.5f;

    private bool isAttacking;

    private void Awake()
    {
        enemyAgent = GetComponent<NavMeshAgent>();
        enemyDamageable = GetComponent<Damageable>();
    }

    private void Start()
    {
        enemyDamageable.OnDeath += EnemyDamageable_OnDeath;

        GameManager.Instance.OnStateChanged += GameManager_OnStateChanged;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= GameManager_OnStateChanged;
        }
    }

    private void GameManager_OnStateChanged(object sender, EventArgs e)
    {
        if (GameManager.Instance.IsGameOver() && enemyAgent.isOnNavMesh)
        {
            enemyAgent.isStopped = true;
        }
    }

    private void Update()
    {
        destinationUpdateTimer -= Time.deltaTime;

        if (GameManager.Instance.IsGamePlaying() && target != null && destinationUpdateTimer <= 0)
        {
            enemyAgent.SetDestination(target.position);
            destinationUpdateTimer = 0.5f;
        }

        bool inAttackRange = enemyAgent.remainingDistance <= enemyAgent.stoppingDistance;

        if (inAttackRange && !enemyAgent.pathPending && !isAttacking)
        {
            StartCoroutine(AttackTarget());
        }
    }

    private IEnumerator AttackTarget()
    {
        isAttacking = true;
        enemyAgent.isStopped = true;

        OnEnemyAttack?.Invoke(this, EventArgs.Empty);

        yield return new WaitForSeconds(attackCooldown);

        isAttacking = false;
        enemyAgent.isStopped = false;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(hitPoint.position, attackCircle);
    }

    private void EnemyDamageable_OnDeath(object sender, EventArgs e)
    {
        StopMovementAndCollisions();

        GameManager.Instance.AddEnemyKilled(transform.position);

        int lootCount = UnityEngine.Random.Range(lootSpawnMin, lootSpawnMax + 1);
        SpawnManager.Instance.SpawnLoot(lootCount, lootSpawnChance, transform.position);
        SpawnManager.Instance.RemoveEnemyFromList(transform);

        enabled = false;
    }

    private void StopMovementAndCollisions()
    {
        StopAllCoroutines();

        if (TryGetComponent(out AgentOverride2d navigation))
        {
            navigation.StopAllCoroutines();
            navigation.enabled = false;
        }

        enemyAgent.enabled = false;

        GetComponent<Collider2D>().enabled = false;
        GetComponent<Rigidbody2D>().simulated = false;
    }

    public void AttackTargetBox()
    {
        if (enemyDamageable.IsDead()) return;

        Collider2D[] targets = Physics2D.OverlapCircleAll(hitPoint.position, attackCircle, targetMask);

        foreach (Collider2D target in targets)
        {
            if (!target.TryGetComponent(out Damageable damageable)) continue;

            damageable.TakeDamage(damageProfile, transform);
        }
    }

    public void SetTarget(Transform target) => this.target = target;

    public bool IsMoving() => enemyAgent.isActiveAndEnabled && enemyAgent.velocity.sqrMagnitude > 0.01f;

    public void DestroyEnemy() => Destroy(gameObject);
}
