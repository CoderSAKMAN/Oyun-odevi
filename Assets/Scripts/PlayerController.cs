using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float attackCooldown = 0.5f;
    [SerializeField] private float attackPower = 10f;
    [SerializeField] private float maxHp = 100f;
    [SerializeField] private float maxSp = 100f;
    [SerializeField] private float maxMp = 100f;
    [SerializeField] private float hpRegen = 0f;
    [SerializeField] private float spRegen = 0f;
    [SerializeField] private float mpRegen = 0f;
    [SerializeField] private float regenDelay = 2f;
    [SerializeField] private float runSpNeed = 10f;
    [SerializeField] private float attackSpNeed = 10f;
    [SerializeField] private float specialPowerMpNeed = 20f;
    [SerializeField] private float enemyDamage = 10f;
    [SerializeField] private Animator animator;
    [SerializeField] private string attackTrigger = "Attack";
    [SerializeField] private Image attackCooldownImage;
    [SerializeField] private Image defenceImage;
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Slider spSlider;
    [SerializeField] private Animator spSliderAnimator;
    [SerializeField] private Slider mpSlider;
    [SerializeField] private GameObject attackCollider;
    [SerializeField] private GameObject gameOverScreen;
    [SerializeField] private string sceneAfterGameOver;
    [SerializeField] private StatesController states;

    [SerializeField] private Renderer damageFlashRenderer;
    [SerializeField, Min(0)] private int damageFlashMaterialIndex;
    [SerializeField] private Color damageFlashColor = Color.red;
    [SerializeField, Min(0f)] private float damageFlashDuration = 0.1f;
    [SerializeField, Min(0f)] private float attackColliderDelay = 0.8f;

    private Material damageFlashMaterial;
    private int damageColorPropertyId;
    private Color originalDamageColor;
    private Coroutine damageFlashCoroutine;

    private const float FullSliderHideDelay = 5f;

    private CharacterController characterController;
    private float currentHp;
    private float currentSp;
    private float currentMp;
    private float verticalVelocity;
    private float cameraPitch;
    private float attackStartedAt;
    private float nextAttackTime;
    private float hpRegenStartTime;
    private float spRegenStartTime;
    private float mpRegenStartTime;
    private float hpFullDuration;
    private float spFullDuration;
    private float mpFullDuration;

    private float baseMaxHp;
    private float baseMaxSp;
    private float baseMaxMp;
    private float baseAttackPower;
    private float baseEnemyDamage;

    private bool appliedX2HP;
    private bool appliedX2SP;
    private bool appliedX2MP;
    private bool appliedX2Attack;
    private bool stateEffectsInitialized;

    private bool isGameOver;

    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    private void Start()
    {
        characterController = GetComponent<CharacterController>();

        maxHp = Mathf.Max(0f, maxHp);
        maxSp = Mathf.Max(0f, maxSp);
        maxMp = Mathf.Max(0f, maxMp);

        baseMaxHp = maxHp;
        baseMaxSp = maxSp;
        baseMaxMp = maxMp;
        baseAttackPower = attackPower;
        baseEnemyDamage = enemyDamage;

        RefreshStateEffects(false);

        currentHp = maxHp;
        currentSp = maxSp;
        currentMp = maxMp;

        InitializeSlider(hpSlider, maxHp, currentHp);
        InitializeSlider(spSlider, maxSp, currentSp);
        InitializeSlider(mpSlider, maxMp, currentMp);

        if (attackCooldownImage != null)
        {
            attackCooldownImage.fillAmount = 1f;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        InitializeDamageFlash();
    }

    private void Update()
    {
        if (isGameOver)
        {
            return;
        }

        RefreshStateEffects(true);

        Look();
        RegenerateResources();

        if (Input.GetMouseButtonDown(0))
        {
            Attack();
        }

        UpdateAttackCooldown();
        Move();
        UpdateResourceSliders();
        UpdateResourceSliderVisibility();
    }

    private void Look()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        cameraPitch = Mathf.Clamp(cameraPitch - mouseY, -85f, 85f);

        if (cameraPivot != null)
        {
            cameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    private void Move()
    {
        bool isAttacking = Time.time < nextAttackTime;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 direction = transform.right * horizontal + transform.forward * vertical;
        direction = Vector3.ClampMagnitude(direction, 1f);

        if (isAttacking)
        {
            direction = Vector3.zero;
        }

        bool isMoving = direction.sqrMagnitude > 0f;
        bool wantsToRun = isMoving && Input.GetKey(KeyCode.LeftShift);
        bool hasRunStamina = currentSp > 0f || runSpNeed <= 0f;
        bool isRunning = wantsToRun && hasRunStamina;
        bool isWalking = isMoving && !isRunning;
        bool isDefending = !isWalking && !isRunning && !isAttacking;

        float runCost = Mathf.Max(0f, runSpNeed) * Time.deltaTime;

        if (isRunning && runCost > 0f)
        {
            currentSp = Mathf.Max(0f, currentSp - runCost);
            spRegenStartTime = Time.time + Mathf.Max(0f, regenDelay);
        }

        if (animator != null)
        {
            animator.SetBool("Walk", isWalking);
            animator.SetBool("Run", isRunning);
        }

        bool isAttackColliderActive =
            isAttacking && Time.time >= attackStartedAt + attackColliderDelay;

        SetColliderActive(attackCollider, isAttackColliderActive);

        if (defenceImage != null)
        {
            defenceImage.enabled = isDefending;
        }

        float speed = isRunning ? runSpeed : moveSpeed;

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = direction * speed;
        velocity.y = verticalVelocity;

        characterController.Move(velocity * Time.deltaTime);
    }

    private void RegenerateResources()
    {
        if (Time.time >= hpRegenStartTime)
        {
            currentHp = Mathf.MoveTowards(
                currentHp,
                maxHp,
                Mathf.Max(0f, hpRegen) * Time.deltaTime);
        }

        if (Time.time >= spRegenStartTime)
        {
            currentSp = Mathf.MoveTowards(
                currentSp,
                maxSp,
                Mathf.Max(0f, spRegen) * Time.deltaTime);
        }

        if (Time.time >= mpRegenStartTime)
        {
            currentMp = Mathf.MoveTowards(
                currentMp,
                maxMp,
                Mathf.Max(0f, mpRegen) * Time.deltaTime);
        }
    }

    private void InitializeSlider(Slider slider, float maxValue, float currentValue)
    {
        if (slider == null)
        {
            return;
        }

        slider.minValue = 0f;
        slider.maxValue = maxValue;
        slider.value = currentValue;
    }

    private void UpdateResourceSliders()
    {
        if (hpSlider != null)
        {
            hpSlider.value = currentHp;
        }

        if (spSlider != null)
        {
            spSlider.value = currentSp;
        }

        if (mpSlider != null)
        {
            mpSlider.value = currentMp;
        }
    }

    private void UpdateResourceSliderVisibility()
    {
        UpdateSliderVisibility(hpSlider, currentHp, maxHp, ref hpFullDuration);
        UpdateSliderVisibility(spSlider, currentSp, maxSp, ref spFullDuration);
        UpdateSliderVisibility(mpSlider, currentMp, maxMp, ref mpFullDuration);
    }

    private void UpdateSliderVisibility(
        Slider slider,
        float currentValue,
        float maxValue,
        ref float fullDuration)
    {
        if (slider == null)
        {
            return;
        }

        bool isFull = currentValue >= maxValue;

        if (!isFull)
        {
            fullDuration = 0f;

            if (!slider.gameObject.activeSelf)
            {
                slider.gameObject.SetActive(true);
            }

            return;
        }

        fullDuration += Time.deltaTime;

        if (fullDuration >= FullSliderHideDelay && slider.gameObject.activeSelf)
        {
            slider.gameObject.SetActive(false);
        }
    }

    private void SetColliderActive(GameObject colliderObject, bool isActive)
    {
        if (colliderObject != null && colliderObject.activeSelf != isActive)
        {
            colliderObject.SetActive(isActive);
        }
    }

    private void Attack()
    {
        float attackCost = Mathf.Max(0f, attackSpNeed);

        if (Time.time < nextAttackTime)
        {
            return;
        }

        if (currentSp < attackCost)
        {
            if (spSliderAnimator != null)
            {
                spSliderAnimator.SetTrigger("NotEnough");
            }

            return;
        }

        if (attackCost > 0f)
        {
            currentSp = Mathf.Max(0f, currentSp - attackCost);
            spRegenStartTime = Time.time + Mathf.Max(0f, regenDelay);
        }

        attackStartedAt = Time.time;
        nextAttackTime = attackStartedAt + attackColliderDelay + Mathf.Max(0f, attackCooldown);

        if (animator != null && !string.IsNullOrEmpty(attackTrigger))
        {
            animator.SetTrigger(attackTrigger);
        }
    }

    private void UpdateAttackCooldown()
    {
        if (attackCooldownImage == null)
        {
            return;
        }

        float attackDuration = attackColliderDelay + Mathf.Max(0f, attackCooldown);

        if (attackDuration <= 0f)
        {
            attackCooldownImage.fillAmount = 1f;
            return;
        }

        attackCooldownImage.fillAmount = Mathf.Clamp01(
            (Time.time - attackStartedAt) / attackDuration);
    }

    public void TakeDamage(float amount)
    {
        if (isGameOver)
        {
            return;
        }

        float damage = Mathf.Max(0f, amount);

        if (damage > 0f)
        {
            currentHp = Mathf.Max(0f, currentHp - damage);
            hpRegenStartTime = Time.time + Mathf.Max(0f, regenDelay);
            PlayDamageFlash();
        }

        if (hpSlider != null && currentHp < maxHp)
        {
            hpFullDuration = 0f;
            hpSlider.gameObject.SetActive(true);
        }

        UpdateResourceSliders();

        if (currentHp <= 0f)
        {
            EndGame();
        }

        if (damageFlashRenderer != null)
        {
            PlayDamageFlash();
        }
    }

    private void EndGame()
    {
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;

        if (gameOverScreen != null)
        {
            gameOverScreen.SetActive(true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StartCoroutine(LoadSceneAfterGameOver());
    }

    private IEnumerator LoadSceneAfterGameOver()
    {
        yield return new WaitForSecondsRealtime(2f);

        if (!string.IsNullOrEmpty(sceneAfterGameOver))
        {
            SceneManager.LoadScene(sceneAfterGameOver);
        }
        else
        {
            Debug.LogWarning("Oyun sonu sahnesi PlayerController �zerinde ayarlanmam��.", this);
        }
    }

    public bool TryUseSpecialPower()
    {
        float mpCost = Mathf.Max(0f, specialPowerMpNeed);

        if (currentMp < mpCost)
        {
            return false;
        }

        if (mpCost > 0f)
        {
            currentMp = Mathf.Max(0f, currentMp - mpCost);
            mpRegenStartTime = Time.time + Mathf.Max(0f, regenDelay);
        }

        if (mpSlider != null && currentMp < maxMp)
        {
            mpFullDuration = 0f;
            mpSlider.gameObject.SetActive(true);
        }

        UpdateResourceSliders();
        return true;
    }

    private void RefreshStateEffects(bool updateCurrentValues)
    {
        bool newX2HP = states != null && states.X2HP;
        bool newX2SP = states != null && states.X2SP;
        bool newX2MP = states != null && states.X2MP;
        bool newX2Attack = states != null && states.X2Attack;

        if (stateEffectsInitialized &&
            appliedX2HP == newX2HP &&
            appliedX2SP == newX2SP &&
            appliedX2MP == newX2MP &&
            appliedX2Attack == newX2Attack)
        {
            return;
        }

        appliedX2HP = newX2HP;
        appliedX2SP = newX2SP;
        appliedX2MP = newX2MP;
        appliedX2Attack = newX2Attack;
        stateEffectsInitialized = true;

        maxHp = baseMaxHp * (appliedX2HP ? 2f : 1f);
        maxSp = baseMaxSp * (appliedX2SP ? 2f : 1f);
        maxMp = baseMaxMp * (appliedX2MP ? 2f : 1f);
        attackPower = baseAttackPower * (appliedX2Attack ? 2f : 1f);

        if (updateCurrentValues)
        {
            currentHp = Mathf.Min(currentHp, maxHp);
            currentSp = Mathf.Min(currentSp, maxSp);
            currentMp = Mathf.Min(currentMp, maxMp);
        }

        UpdateSliderMaximum(hpSlider, maxHp);
        UpdateSliderMaximum(spSlider, maxSp);
        UpdateSliderMaximum(mpSlider, maxMp);
    }

    private void UpdateSliderMaximum(Slider slider, float maxValue)
    {
        if (slider != null)
        {
            slider.maxValue = maxValue;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isGameOver)
        {
            return;
        }

        if (other.gameObject.layer == LayerMask.NameToLayer("Water"))
        {
            currentHp = 0f;
            UpdateResourceSliders();
            EndGame();
            return;
        }

        if (!other.CompareTag("EnemyAttack"))
        {
            return;
        }

        bool isDefending = defenceImage != null &&
                           defenceImage.enabled &&
                           defenceImage.gameObject.activeInHierarchy;

        TakeDamage(isDefending ? enemyDamage * 0.5f : enemyDamage);
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Enemy") || isGameOver)
        {
            return;
        }

        Enemy enemy = other.GetComponentInParent<Enemy>();

        if (enemy != null &&
            attackCollider != null &&
            attackCollider.activeInHierarchy &&
            Time.time < nextAttackTime &&
            hitEnemies.Add(enemy))
        {
            enemy.TakeDamage(attackPower);
        }
    }

    public void SetScore(int score)
    {
        enemyDamage = baseEnemyDamage + Mathf.Max(0, score);
    }

    public float AttackPower => attackPower;

    public bool IsDefending => defenceImage != null &&
                               defenceImage.enabled &&
                               defenceImage.gameObject.activeInHierarchy;

    private void InitializeDamageFlash()
    {
        if (damageFlashRenderer == null)
            return;

        Material[] materials = damageFlashRenderer.materials;

        if (damageFlashMaterialIndex < 0 ||
            damageFlashMaterialIndex >= materials.Length)
        {
            Debug.LogWarning("Hasar efekti i�in ge�ersiz materyal indeksi.", this);
            return;
        }

        damageFlashMaterial = materials[damageFlashMaterialIndex];

        int baseColorId = Shader.PropertyToID("_BaseColor");
        int colorId = Shader.PropertyToID("_Color");

        if (damageFlashMaterial.HasProperty(baseColorId))
            damageColorPropertyId = baseColorId;
        else if (damageFlashMaterial.HasProperty(colorId))
            damageColorPropertyId = colorId;
        else
        {
            damageFlashMaterial = null;
            Debug.LogWarning("Se�ili materyalde renk �zelli�i bulunamad�.", this);
            return;
        }

        originalDamageColor = damageFlashMaterial.GetColor(damageColorPropertyId);
    }

    private void PlayDamageFlash()
    {
        if (damageFlashMaterial == null)
            return;

        if (damageFlashCoroutine != null)
        {
            StopCoroutine(damageFlashCoroutine);
            damageFlashMaterial.SetColor(damageColorPropertyId, originalDamageColor);
        }

        damageFlashCoroutine = StartCoroutine(FlashDamage());
    }

    private IEnumerator FlashDamage()
    {
        damageFlashMaterial.SetColor(damageColorPropertyId, damageFlashColor);
        yield return new WaitForSecondsRealtime(damageFlashDuration);

        if (damageFlashMaterial != null)
            damageFlashMaterial.SetColor(damageColorPropertyId, originalDamageColor);

        damageFlashCoroutine = null;
    }
}
