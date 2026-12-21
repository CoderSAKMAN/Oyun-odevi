using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(Animator))]
public class GolemBoss : MonoBehaviour
{
    public enum BossState
    {
        Idle,
        Chasing,
        Attacking,
        Dying
    }

    private enum AttackType
    {
        None,
        Swiping,
        JumpAttack,
        Roar
    }

    [Header("Referanslar")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Animator animator;

    [Header("Can ve Ölüm")]
    [SerializeField, Min(1f)] private float maxHealth = 500f;
    [SerializeField] private float currentHealth;
    [SerializeField] private bool destroyOnDeath = false;
    [SerializeField, Min(0.1f)] private float deathFallbackDuration = 5f;

    [Header("Algılama ve Hareket")]
    [SerializeField, Min(0.1f)] private float movementSpeed = 6f;
    [SerializeField, Min(10f)] private float rotationSpeed = 360f;
    [SerializeField, Min(1f)] private float detectionRange = 60f;
    [SerializeField, Min(0.5f)] private float stoppingDistance = 6f;
    [SerializeField, Min(0f)] private float movementUpdateInterval = 0.05f;

    [Header("Fizik, Engel ve Zemin Kontrolü")]
    [SerializeField, Min(0.5f)] private float obstacleDetectionDistance = 4.5f;
    [SerializeField, Min(0.2f)] private float obstacleDetectionRadius = 2.2f;
    [SerializeField, Min(0.2f)] private float groundCheckDistance = 3f;
    [SerializeField] private LayerMask groundLayerMask = ~0;
    [SerializeField] private float gravity = -20f;

    [Header("Saldırı 1: Swiping (Yakın Dövüş)")]
    [SerializeField, Min(0f)] private float swipingDamage = 15f;
    [SerializeField, Min(0.1f)] private float swipingCooldown = 2.5f;
    [SerializeField, Min(0.5f)] private float swipingRange = 6.5f;
    [SerializeField, Min(0.5f)] private float swipingImpactRadius = 7.5f;
    [SerializeField, Range(0.05f, 0.95f)] private float swipingHitNormalizedTime = 0.45f;

    [Header("Saldırı 2: JumpAttack (Güçlü Saldırı)")]
    [SerializeField, Min(0f)] private float jumpAttackDamage = 30f;
    [SerializeField, Min(0.1f)] private float jumpAttackCooldown = 6f;
    [SerializeField, Min(0f)] private float jumpAttackMinRange = 4f;
    [SerializeField, Min(1f)] private float jumpAttackMaxRange = 14f;
    [SerializeField, Min(0.5f)] private float jumpAttackImpactRadius = 10f;
    [SerializeField, Range(0.05f, 0.95f)] private float jumpAttackHitNormalizedTime = 0.55f;

    [Header("Saldırı 3: Roar (Alan Saldırısı)")]
    [SerializeField, Min(0f)] private float roarDamage = 20f;
    [SerializeField, Min(0.1f)] private float roarCooldown = 8f;
    [SerializeField, Min(0f)] private float roarMinRange = 0f;
    [SerializeField, Min(1f)] private float roarMaxRange = 12f;
    [SerializeField, Min(0.5f)] private float roarImpactRadius = 12f;
    [SerializeField, Range(0.05f, 0.95f)] private float roarHitNormalizedTime = 0.4f;

    [Header("Animasyon Güvenlik Süresi")]
    [SerializeField, Min(0.5f)] private float attackFallbackTimeout = 5f;

    private const float StoppingHysteresis = 0.5f;
    private const float GroundProbeStartHeight = 1.5f;
    private const float GroundSnapThreshold = 0.25f;

    private static readonly int RunParam = Animator.StringToHash("Run");
    private static readonly int SwipingTrigger = Animator.StringToHash("Swiping");
    private static readonly int JumpAttackTrigger = Animator.StringToHash("JumpAttack");
    private static readonly int RoarTrigger = Animator.StringToHash("Roar");
    private static readonly int DyingTrigger = Animator.StringToHash("Dying");

    private static readonly int IdleStateHash = Animator.StringToHash("Idle");
    private static readonly int SwipingStateHash = Animator.StringToHash("Swiping");
    private static readonly int JumpAttackStateHash = Animator.StringToHash("Jump Attack");
    private static readonly int RoarStateHash = Animator.StringToHash("Roar");
    private static readonly int DyingStateHash = Animator.StringToHash("Dying");

    private Rigidbody rb;
    private CapsuleCollider bodyCollider;
    private PlayerController playerController;

    private BossState currentState = BossState.Idle;
    private AttackType activeAttack = AttackType.None;
    private AttackType lastAttack = AttackType.None;

    private Vector3 cachedTargetPosition;
    private float nextTargetSampleTime;
    private bool shouldMoveInFixedUpdate;
    private float verticalVelocity;

    private float nextSwipingTime;
    private float nextJumpAttackTime;
    private float nextRoarTime;

    private float attackStartTime;
    private bool attackStateEntered;
    private bool hasDealtDamageThisAttack;

    private float dyingStartTime;
    private float dyingStateEnteredTime;
    private bool dyingStateEntered;
    private bool deathCompleted;

    private Collider activePlayerAttackCollider;
    private bool playerAttackHitRegistered;

    private readonly List<AttackType> candidateAttacks = new List<AttackType>(3);
    private readonly RaycastHit[] groundHits = new RaycastHit[4];
    private readonly RaycastHit[] obstacleHits = new RaycastHit[8];

    public event Action<float, float> OnHealthChanged;
    public event Action OnDeathCompleted;

    public BossState CurrentState => currentState;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        bodyCollider = GetComponent<CapsuleCollider>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator != null)
            animator.applyRootMotion = false;

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        maxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = maxHealth;
    }

    private void Start()
    {
        ResolvePlayerReference();

        if (playerTransform != null)
            cachedTargetPosition = playerTransform.position;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Update()
    {
        ResetPlayerAttackLockIfEnded();

        if (currentState == BossState.Dying)
        {
            shouldMoveInFixedUpdate = false;
            UpdateDying();
            return;
        }

        if (playerTransform == null)
        {
            ResolvePlayerReference();
            if (playerTransform == null)
            {
                EnterIdle();
                return;
            }
        }

        SampleTargetPosition();

        switch (currentState)
        {
            case BossState.Idle:
                UpdateIdle();
                break;

            case BossState.Chasing:
                UpdateChasing();
                break;

            case BossState.Attacking:
                UpdateAttacking();
                break;
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
            return;

        Vector3 currentPos = rb.position;
        float nextY = ComputeNextVerticalPosition(currentPos);

        if (currentState != BossState.Chasing || !shouldMoveInFixedUpdate || playerTransform == null)
        {
            if (!Mathf.Approximately(nextY, currentPos.y))
                rb.MovePosition(new Vector3(currentPos.x, nextY, currentPos.z));

            if (currentState == BossState.Chasing && !shouldMoveInFixedUpdate && playerTransform != null)
                RotateTowardsTargetInFixedUpdate(cachedTargetPosition - currentPos);

            return;
        }

        Vector3 toTarget = cachedTargetPosition - currentPos;
        toTarget.y = 0f;
        float horizontalDistance = toTarget.magnitude;

        if (horizontalDistance <= stoppingDistance)
        {
            shouldMoveInFixedUpdate = false;
            SetRunAnimation(false);
            RotateTowardsTargetInFixedUpdate(toTarget);

            if (!Mathf.Approximately(nextY, currentPos.y))
                rb.MovePosition(new Vector3(currentPos.x, nextY, currentPos.z));

            return;
        }

        Vector3 desiredDir = toTarget / horizontalDistance;
        Vector3 moveDir = ResolveSteeredDirection(currentPos, desiredDir, out float maxAllowedStep);

        float desiredStep = Mathf.Min(movementSpeed * Time.fixedDeltaTime, Mathf.Max(0f, horizontalDistance - stoppingDistance));
        float actualStep = Mathf.Min(desiredStep, maxAllowedStep);

        Vector3 nextPosition = new Vector3(
            currentPos.x + moveDir.x * actualStep,
            nextY,
            currentPos.z + moveDir.z * actualStep);

        rb.MovePosition(nextPosition);

        Vector3 faceDir = moveDir.sqrMagnitude > 0.0001f ? moveDir : desiredDir;
        RotateTowardsTargetInFixedUpdate(faceDir);
    }

    private void SampleTargetPosition()
    {
        if (Time.time < nextTargetSampleTime)
            return;

        cachedTargetPosition = playerTransform.position;
        nextTargetSampleTime = Time.time + movementUpdateInterval;
    }

    private void ResolvePlayerReference()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                playerTransform = playerObj.transform;
        }

        if (playerController == null && playerTransform != null)
            playerController = playerTransform.GetComponent<PlayerController>();
    }

    private float GetHorizontalDistanceToTarget()
    {
        Vector3 delta = cachedTargetPosition - transform.position;
        delta.y = 0f;
        return delta.magnitude;
    }

    private void RotateTowardsTargetInFixedUpdate(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        Quaternion nextRotation = Quaternion.RotateTowards(
            rb.rotation,
            targetRotation,
            rotationSpeed * Time.fixedDeltaTime);

        rb.MoveRotation(nextRotation);
    }

    private float ComputeNextVerticalPosition(Vector3 currentPos)
    {
        Vector3 rayOrigin = currentPos + Vector3.up * GroundProbeStartHeight;
        float maxRayDistance = GroundProbeStartHeight + groundCheckDistance;

        int hitCount = Physics.RaycastNonAlloc(
            rayOrigin,
            Vector3.down,
            groundHits,
            maxRayDistance,
            groundLayerMask,
            QueryTriggerInteraction.Ignore);

        bool foundGround = false;
        float closestGroundY = float.MinValue;
        float shortestDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = groundHits[i];
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.distance < shortestDistance)
            {
                shortestDistance = hit.distance;
                closestGroundY = hit.point.y;
                foundGround = true;
            }
        }

        if (foundGround)
        {
            float heightAboveGround = currentPos.y - closestGroundY;

            if (heightAboveGround <= GroundSnapThreshold && verticalVelocity <= 0f)
            {
                verticalVelocity = 0f;
                return closestGroundY;
            }

            verticalVelocity += gravity * Time.fixedDeltaTime;
            float nextY = currentPos.y + verticalVelocity * Time.fixedDeltaTime;

            if (nextY <= closestGroundY)
            {
                verticalVelocity = 0f;
                return closestGroundY;
            }

            return nextY;
        }

        verticalVelocity += gravity * Time.fixedDeltaTime;
        return currentPos.y + verticalVelocity * Time.fixedDeltaTime;
    }

    private Vector3 ResolveSteeredDirection(Vector3 currentPos, Vector3 desiredDir, out float maxAllowedStep)
    {
        maxAllowedStep = float.MaxValue;
        Vector3 castOrigin = currentPos + Vector3.up * (obstacleDetectionRadius + 0.25f);

        if (!TryGetBlockingHit(castOrigin, desiredDir, obstacleDetectionDistance, out RaycastHit directHit))
            return desiredDir;

        float safeBuffer = 0.2f;
        maxAllowedStep = Mathf.Max(0f, directHit.distance - safeBuffer);

        Vector3 slideDir = Vector3.ProjectOnPlane(desiredDir, directHit.normal);
        slideDir.y = 0f;

        if (slideDir.sqrMagnitude > 0.01f)
        {
            slideDir.Normalize();
            if (!TryGetBlockingHit(castOrigin, slideDir, obstacleDetectionDistance * 0.75f, out _))
            {
                maxAllowedStep = float.MaxValue;
                return slideDir;
            }
        }

        float[] steerAngles = { 45f, -45f, 75f, -75f };
        for (int i = 0; i < steerAngles.Length; i++)
        {
            Vector3 candidateDir = Quaternion.Euler(0f, steerAngles[i], 0f) * desiredDir;
            candidateDir.y = 0f;
            candidateDir.Normalize();

            if (!TryGetBlockingHit(castOrigin, candidateDir, obstacleDetectionDistance * 0.75f, out _))
            {
                maxAllowedStep = float.MaxValue;
                return candidateDir;
            }
        }

        return desiredDir;
    }

    private bool TryGetBlockingHit(Vector3 origin, Vector3 direction, float distance, out RaycastHit closestHit)
    {
        closestHit = default;
        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            obstacleDetectionRadius,
            direction,
            obstacleHits,
            distance,
            groundLayerMask,
            QueryTriggerInteraction.Ignore);

        bool found = false;
        float minDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = obstacleHits[i];
            if (hit.collider == null)
                continue;

            Transform hitTransform = hit.collider.transform;
            if (hitTransform.IsChildOf(transform) || hitTransform.CompareTag("Player"))
                continue;

            if (hit.distance < minDistance)
            {
                minDistance = hit.distance;
                closestHit = hit;
                found = true;
            }
        }

        return found;
    }

    private void EnterIdle()
    {
        currentState = BossState.Idle;
        shouldMoveInFixedUpdate = false;
        SetRunAnimation(false);
    }

    private void UpdateIdle()
    {
        shouldMoveInFixedUpdate = false;
        SetRunAnimation(false);

        float distance = GetHorizontalDistanceToTarget();
        if (distance > detectionRange)
            return;

        if (TryStartBestAttack(distance))
            return;

        if (distance > stoppingDistance + StoppingHysteresis)
            currentState = BossState.Chasing;
    }

    private void UpdateChasing()
    {
        float distance = GetHorizontalDistanceToTarget();

        if (distance > detectionRange)
        {
            EnterIdle();
            return;
        }

        if (TryStartBestAttack(distance))
            return;

        if (distance <= stoppingDistance)
        {
            shouldMoveInFixedUpdate = false;
            SetRunAnimation(false);
            return;
        }

        shouldMoveInFixedUpdate = true;
        SetRunAnimation(true);
    }

    private bool TryStartBestAttack(float distance)
    {
        AttackType selected = SelectAttack(distance);
        if (selected == AttackType.None)
            return false;

        StartAttack(selected);
        return true;
    }

    private AttackType SelectAttack(float distance)
    {
        candidateAttacks.Clear();

        bool swipingReady = Time.time >= nextSwipingTime && distance <= swipingRange;
        bool jumpReady = Time.time >= nextJumpAttackTime &&
                         distance >= jumpAttackMinRange &&
                         distance <= jumpAttackMaxRange;
        bool roarReady = Time.time >= nextRoarTime &&
                         distance >= roarMinRange &&
                         distance <= roarMaxRange;

        if (swipingReady) candidateAttacks.Add(AttackType.Swiping);
        if (jumpReady) candidateAttacks.Add(AttackType.JumpAttack);
        if (roarReady) candidateAttacks.Add(AttackType.Roar);

        if (candidateAttacks.Count == 0)
            return AttackType.None;

        if (candidateAttacks.Count == 1)
            return candidateAttacks[0];

        if (lastAttack != AttackType.None && candidateAttacks.Contains(lastAttack))
            candidateAttacks.Remove(lastAttack);

        if (swipingReady && distance <= swipingRange * 0.75f && candidateAttacks.Contains(AttackType.Swiping))
            return AttackType.Swiping;

        int randomIndex = UnityEngine.Random.Range(0, candidateAttacks.Count);
        return candidateAttacks[randomIndex];
    }

    private void StartAttack(AttackType attackType)
    {
        currentState = BossState.Attacking;
        shouldMoveInFixedUpdate = false;
        activeAttack = attackType;
        lastAttack = attackType;

        attackStartTime = Time.time;
        attackStateEntered = false;
        hasDealtDamageThisAttack = false;

        SetRunAnimation(false);

        Vector3 lookDir = cachedTargetPosition - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(lookDir);

        switch (attackType)
        {
            case AttackType.Swiping:
                nextSwipingTime = Time.time + swipingCooldown;
                animator.ResetTrigger(SwipingTrigger);
                animator.SetTrigger(SwipingTrigger);
                break;

            case AttackType.JumpAttack:
                nextJumpAttackTime = Time.time + jumpAttackCooldown;
                animator.ResetTrigger(JumpAttackTrigger);
                animator.SetTrigger(JumpAttackTrigger);
                break;

            case AttackType.Roar:
                nextRoarTime = Time.time + roarCooldown;
                animator.ResetTrigger(RoarTrigger);
                animator.SetTrigger(RoarTrigger);
                break;
        }
    }

    private void UpdateAttacking()
    {
        shouldMoveInFixedUpdate = false;
        SetRunAnimation(false);

        int expectedStateHash = GetAttackStateHash(activeAttack);
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        bool inExpectedState = stateInfo.shortNameHash == expectedStateHash;

        if (inExpectedState)
        {
            attackStateEntered = true;

            float hitThreshold = GetAttackHitNormalizedTime(activeAttack);
            if (!hasDealtDamageThisAttack && stateInfo.normalizedTime >= hitThreshold)
                ApplyAttackDamage(activeAttack);

            if (!animator.IsInTransition(0) && stateInfo.normalizedTime >= 0.96f)
            {
                FinishAttack();
                return;
            }
        }
        else if (attackStateEntered && !animator.IsInTransition(0))
        {
            FinishAttack();
            return;
        }

        if (Time.time - attackStartTime >= attackFallbackTimeout)
            FinishAttack();
    }

    private void FinishAttack()
    {
        activeAttack = AttackType.None;
        attackStateEntered = false;
        hasDealtDamageThisAttack = false;

        if (playerTransform == null)
        {
            EnterIdle();
            return;
        }

        cachedTargetPosition = playerTransform.position;
        float distance = GetHorizontalDistanceToTarget();

        if (distance <= detectionRange)
            currentState = BossState.Chasing;
        else
            EnterIdle();
    }

    private void ApplyAttackDamage(AttackType attackType)
    {
        hasDealtDamageThisAttack = true;

        if (playerTransform == null || playerController == null)
            return;

        Vector3 delta = playerTransform.position - transform.position;
        delta.y = 0f;
        float distance = delta.magnitude;
        float impactRadius = GetAttackImpactRadius(attackType);

        if (distance > impactRadius)
            return;

        float rawDamage = GetAttackRawDamage(attackType);
        if (rawDamage <= 0f)
            return;

        float finalDamage = playerController.IsDefending ? rawDamage * 0.5f : rawDamage;
        playerController.TakeDamage(finalDamage);
    }

    private int GetAttackStateHash(AttackType attackType)
    {
        switch (attackType)
        {
            case AttackType.Swiping: return SwipingStateHash;
            case AttackType.JumpAttack: return JumpAttackStateHash;
            case AttackType.Roar: return RoarStateHash;
            default: return IdleStateHash;
        }
    }

    private float GetAttackHitNormalizedTime(AttackType attackType)
    {
        switch (attackType)
        {
            case AttackType.Swiping: return swipingHitNormalizedTime;
            case AttackType.JumpAttack: return jumpAttackHitNormalizedTime;
            case AttackType.Roar: return roarHitNormalizedTime;
            default: return 0.5f;
        }
    }

    private float GetAttackImpactRadius(AttackType attackType)
    {
        switch (attackType)
        {
            case AttackType.Swiping: return swipingImpactRadius;
            case AttackType.JumpAttack: return jumpAttackImpactRadius;
            case AttackType.Roar: return roarImpactRadius;
            default: return stoppingDistance;
        }
    }

    private float GetAttackRawDamage(AttackType attackType)
    {
        switch (attackType)
        {
            case AttackType.Swiping: return swipingDamage;
            case AttackType.JumpAttack: return jumpAttackDamage;
            case AttackType.Roar: return roarDamage;
            default: return 0f;
        }
    }

    public void TakeDamage(float damage)
    {
        if (currentState == BossState.Dying || damage <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
            EnterDying();
    }

    private void EnterDying()
    {
        if (currentState == BossState.Dying)
            return;

        currentState = BossState.Dying;
        shouldMoveInFixedUpdate = false;
        activeAttack = AttackType.None;
        attackStateEntered = false;
        hasDealtDamageThisAttack = false;
        dyingStartTime = Time.time;
        dyingStateEntered = false;
        deathCompleted = false;

        SetRunAnimation(false);

        if (bodyCollider != null)
            bodyCollider.enabled = false;

        animator.ResetTrigger(SwipingTrigger);
        animator.ResetTrigger(JumpAttackTrigger);
        animator.ResetTrigger(RoarTrigger);
        animator.SetTrigger(DyingTrigger);
    }

    private void UpdateDying()
    {
        if (deathCompleted)
            return;

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.shortNameHash == DyingStateHash)
        {
            if (!dyingStateEntered)
            {
                dyingStateEntered = true;
                dyingStateEnteredTime = Time.time;
            }

            if (!animator.IsInTransition(0) && stateInfo.normalizedTime >= 0.98f)
            {
                CompleteDeath();
                return;
            }

            if (Time.time - dyingStateEnteredTime >= deathFallbackDuration)
                CompleteDeath();
        }
        else if (dyingStateEntered && !animator.IsInTransition(0))
        {
            CompleteDeath();
        }
        else if (!dyingStateEntered && Time.time - dyingStartTime >= deathFallbackDuration + attackFallbackTimeout)
        {
            CompleteDeath();
        }
    }

    private void CompleteDeath()
    {
        if (deathCompleted)
            return;

        deathCompleted = true;
        OnDeathCompleted?.Invoke();

        if (destroyOnDeath)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryReceivePlayerAttack(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryReceivePlayerAttack(other);
    }

    private void TryReceivePlayerAttack(Collider other)
    {
        if (currentState == BossState.Dying ||
            playerAttackHitRegistered ||
            other == null ||
            !other.CompareTag("PlayerAttack"))
        {
            return;
        }

        playerAttackHitRegistered = true;
        activePlayerAttackCollider = other;

        float incomingDamage = playerController != null ? playerController.AttackPower : 25f;
        TakeDamage(incomingDamage);
    }

    private void ResetPlayerAttackLockIfEnded()
    {
        if (!playerAttackHitRegistered)
            return;

        if (activePlayerAttackCollider == null || !activePlayerAttackCollider.gameObject.activeInHierarchy)
        {
            playerAttackHitRegistered = false;
            activePlayerAttackCollider = null;
        }
    }

    private void SetRunAnimation(bool isRunning)
    {
        if (animator != null)
            animator.SetBool(RunParam, isRunning);
    }
}
