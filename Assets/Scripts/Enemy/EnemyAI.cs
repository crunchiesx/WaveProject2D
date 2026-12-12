using System;
using System.Collections;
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
    private bool isAttacking;
    private Damageable enemyDamageable;
    private float destinationUpdateTimer = 0.5f;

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

    private void GameManager_OnStateChanged(object sender, EventArgs e)
    {
        if (GameManager.Instance.IsGameOver())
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

        if (enemyAgent.remainingDistance <= enemyAgent.stoppingDistance && !enemyAgent.pathPending)
        {
            if (!isAttacking)
            {
                StartCoroutine(AttackTarget());
            }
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

    public void AttackTargetBox()
    {
        Collider2D[] targets = Physics2D.OverlapCircleAll(hitPoint.position, attackCircle, targetMask);

        foreach (Collider2D target in targets)
        {
            if (!target.TryGetComponent(out Damageable damageable)) continue;

            damageable.TakeDamage(damageProfile, transform);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(hitPoint.position, attackCircle);
    }

    public void SetTarget(Transform target) => this.target = target;

    private void EnemyDamageable_OnDeath(object sender, EventArgs e)
    {
        GameManager.Instance.AddEnemyKilled();

        int randomTimeToSpawn = UnityEngine.Random.Range(lootSpawnMin, lootSpawnMax + 1);
        SpawnManager.Instance.SpawnLoot(randomTimeToSpawn, lootSpawnChance, transform.position);
        SpawnManager.Instance.RemoveEnemyFromList(transform);

        Destroy(gameObject);
    }
}
