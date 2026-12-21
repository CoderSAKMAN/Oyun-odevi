using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour
{
    [Header("Görüþ")]
    [SerializeField] private Transform visionOrigin;
    [SerializeField] private float visionRange = 10f;
    [SerializeField, Range(0f, 360f)] private float visionAngle = 110f;
    [SerializeField] private float visionCheckInterval = 0.2f;
    [SerializeField] private LayerMask visionMask = ~0;
    [SerializeField] private int maxVisionColliders = 32;

    [Header("Takip ve saldýrý")]
    [SerializeField] private float attackDistance = 1.5f;
    [SerializeField] private float attackInterval = 1.5f;
    [SerializeField] private float repathInterval = 0.25f;
    [SerializeField] private float repathDistance = 0.5f;

    [Header("Devriye ve duraklama")]
    [SerializeField] private float sampleDistance = 2f;
    [SerializeField] private float minPauseInterval = 3f;
    [SerializeField] private float maxPauseInterval = 8f;
    [SerializeField] private float minPauseDuration = 1f;
    [SerializeField] private float maxPauseDuration = 3f;
    [SerializeField] private float destinationRetryInterval = 1f;

    [Header("Can")]
    [SerializeField, Min(0.01f)] private float maxHealth = 100f;

    private NavMeshAgent agent;
    private Animator animator;
    private NavMeshPath path;
    private EnemyController controller;
    private Collider[] visionResults;
    private Transform playerTarget;
    private PlayerController playerController;

    private int destinationIndex;
    private float pauseTimer;
    private float pauseRemaining;
    private float destinationRetryTimer;
    private float nextVisionCheckTime;
    private float nextRepathTime;
    private float nextAttackTime;
    private float originalStoppingDistance;
    private Vector3 lastChaseDestination;

    private bool initialized;
    private bool isAttacking;

    private float currentHealth;
    private bool isDead;

    private float baseMaxHealth;
    private int appliedScore;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        path = new NavMeshPath();
        visionResults = new Collider[Mathf.Max(1, maxVisionColliders)];
        currentHealth = Mathf.Max(0.01f, maxHealth);

        originalStoppingDistance = agent.stoppingDistance;

        if (visionOrigin == null)
            visionOrigin = transform;
    }

    internal void Initialize(
        EnemyController enemyController,
        int initialDestinationIndex,
        PlayerController player)
    {
        controller = enemyController;
        playerController = player;
        destinationIndex = initialDestinationIndex;
        initialized = true;

        ResetPauseTimer();
        RequestNextDestination();
    }

    private void Update()
    {
        if (!initialized || !agent.isOnNavMesh)
            return;

        if (playerTarget == null && Time.time >= nextVisionCheckTime)
        {
            nextVisionCheckTime = Time.time + visionCheckInterval;
            playerTarget = FindVisiblePlayer();

            if (playerTarget != null)
                BeginChase();
        }

        if (playerTarget != null)
        {
            UpdateChase();
            UpdateAnimation();
            return;
        }

        UpdatePatrol();
        UpdateAnimation();
    }

    private void UpdatePatrol()
    {
        isAttacking = false;

        if (pauseRemaining > 0f)
        {
            pauseRemaining -= Time.deltaTime;

            if (pauseRemaining <= 0f)
            {
                agent.isStopped = false;
                ResetPauseTimer();
            }

            return;
        }

        if (agent.pathPending)
            return;

        if (agent.hasPath)
        {
            if (agent.remainingDistance <= agent.stoppingDistance)
            {
                RequestNextDestination();
                return;
            }

            pauseTimer -= Time.deltaTime;

            if (pauseTimer <= 0f)
            {
                pauseRemaining = Random.Range(
                    Mathf.Min(minPauseDuration, maxPauseDuration),
                    Mathf.Max(minPauseDuration, maxPauseDuration));

                agent.isStopped = true;
            }

            return;
        }

        destinationRetryTimer -= Time.deltaTime;

        if (destinationRetryTimer <= 0f)
            RequestNextDestination();
    }

    private void BeginChase()
    {
        pauseRemaining = 0f;
        isAttacking = false;

        agent.isStopped = false;
        agent.updateRotation = true;
        agent.stoppingDistance = Mathf.Max(0f, attackDistance);

        nextRepathTime = 0f;
        nextAttackTime = 0f;
    }

    private void UpdateChase()  
    {
        if (playerTarget == null)
        {
            EndChase();
            return;
        }

        Vector3 toPlayer = playerTarget.position - transform.position;
        toPlayer.y = 0f;

        float attackDistanceSqr = attackDistance * attackDistance;

        if (toPlayer.sqrMagnitude <= attackDistanceSqr)
        {
            StopAndFacePlayer(toPlayer);
            TryAttack();
            return;
        }

        isAttacking = false;
        agent.updateRotation = true;
        agent.stoppingDistance = Mathf.Max(0f, attackDistance);
        agent.isStopped = false;

        bool playerMovedEnough =
            (playerTarget.position - lastChaseDestination).sqrMagnitude >=
            repathDistance * repathDistance;

        if (Time.time >= nextRepathTime || playerMovedEnough)
        {
            agent.SetDestination(playerTarget.position);
            lastChaseDestination = playerTarget.position;
            nextRepathTime = Time.time + repathInterval;
        }
    }

    private void StopAndFacePlayer(Vector3 toPlayer)
    {
        isAttacking = true;
        agent.isStopped = true;
        agent.ResetPath();
        agent.updateRotation = false;

        if (toPlayer.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(toPlayer);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                agent.angularSpeed * Time.deltaTime);
        }
    }

    private void TryAttack()
    {
        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + Mathf.Max(0.1f, attackInterval);

        if (animator != null)
            animator.SetTrigger("attack");
    }

    private void EndChase()
    {
        playerTarget = null;
        isAttacking = false;

        agent.updateRotation = true;
        agent.isStopped = false;
        agent.stoppingDistance = originalStoppingDistance;
        agent.ResetPath();

        ResetPauseTimer();
        RequestNextDestination();
    }

    private Transform FindVisiblePlayer()
    {
        int count = Physics.OverlapSphereNonAlloc(
            visionOrigin.position,
            visionRange,
            visionResults,
            visionMask,
            QueryTriggerInteraction.Ignore);

        Transform nearestPlayer = null;
        float nearestDistanceSqr = float.MaxValue;
        float minimumForwardDot = Mathf.Cos(visionAngle * 0.5f * Mathf.Deg2Rad);

        for (int i = 0; i < count; i++)
        {
            Collider candidate = visionResults[i];

            if (candidate == null || candidate.transform.IsChildOf(transform))
                continue;

            Transform candidatePlayer = FindPlayerTransform(candidate.transform);

            if (candidatePlayer == null)
                continue;

            Vector3 targetPoint = candidate.ClosestPoint(visionOrigin.position);
            Vector3 direction = targetPoint - visionOrigin.position;
            float distanceSqr = direction.sqrMagnitude;

            if (distanceSqr <= 0.001f || distanceSqr >= nearestDistanceSqr)
                continue;

            float distance = Mathf.Sqrt(distanceSqr);
            Vector3 directionNormalized = direction / distance;

            if (Vector3.Dot(visionOrigin.forward, directionNormalized) < minimumForwardDot)
                continue;

            if (!Physics.Raycast(
                    visionOrigin.position,
                    directionNormalized,
                    out RaycastHit hit,
                    distance + 0.05f,
                    visionMask,
                    QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            if (FindPlayerTransform(hit.transform) != candidatePlayer)
                continue;

            nearestPlayer = candidatePlayer;
            nearestDistanceSqr = distanceSqr;
        }

        return nearestPlayer;
    }

    private Transform FindPlayerTransform(Transform current)
    {
        while (current != null)
        {
            if (current.CompareTag("Player"))
                return current;

            current = current.parent;
        }

        return null;
    }

    internal bool TrySetDestination(Transform destination)
    {
        if (destination == null || !agent.isOnNavMesh)
            return false;

        if (!NavMesh.SamplePosition(
                destination.position,
                out NavMeshHit hit,
                sampleDistance,
                agent.areaMask))
        {
            return false;
        }

        if (!NavMesh.CalculatePath(
                agent.transform.position,
                hit.position,
                agent.areaMask,
                path))
        {
            return false;
        }

        if (path.status != NavMeshPathStatus.PathComplete)
            return false;

        agent.isStopped = false;
        return agent.SetDestination(hit.position);
    }

    private void RequestNextDestination()
    {
        destinationRetryTimer = destinationRetryInterval;

        if (controller != null)
            controller.AssignNextDestination(this, ref destinationIndex);
    }

    private void ResetPauseTimer()
    {
        pauseTimer = Random.Range(
            Mathf.Min(minPauseInterval, maxPauseInterval),
            Mathf.Max(minPauseInterval, maxPauseInterval));
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        bool isWalking = !isAttacking &&
                         !agent.isStopped &&
                         agent.velocity.sqrMagnitude > 0.01f;

        animator.SetBool("walk", isWalking);
    }

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);

        if (currentHealth > 0f)
            return;

        isDead = true;

        if (controller != null)
            controller.RegisterEnemyDeath(this);

        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isDead ||
            playerController == null ||
            !other.CompareTag("PlayerAttack"))
        {
            return;
        }

        TakeDamage(playerController.AttackPower);
    }

    internal void ApplyScoreBonus(int score)
    {
        score = Mathf.Max(0, score);
        int scoreDifference = score - appliedScore;

        if (scoreDifference <= 0)
            return;

        maxHealth = baseMaxHealth + score;
        currentHealth = Mathf.Min(maxHealth, currentHealth + scoreDifference);
        appliedScore = score;
    }
}
