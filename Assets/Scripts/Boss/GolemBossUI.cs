using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GolemBossUI : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private GolemBoss boss;
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private TMP_Text bossNameText;
    [SerializeField] private Slider healthSlider;

    [Header("Görünüm Ayarları")]
    [SerializeField] private string bossName = "GOLEM";
    [SerializeField, Min(0.1f)] private float smoothSpeed = 8f;
    [SerializeField] private bool hideAfterDeath = true;

    private float targetNormalizedHealth = 1f;
    private float displayedNormalizedHealth = 1f;

    private void Awake()
    {
        if (hudRoot == null)
            hudRoot = gameObject;

        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 1f;
            healthSlider.interactable = false;
        }
    }

    private void OnEnable()
    {
        if (boss == null)
            return;

        boss.OnHealthChanged += HandleHealthChanged;
        boss.OnDeathCompleted += HandleDeathCompleted;
    }

    private void OnDisable()
    {
        if (boss == null)
            return;

        boss.OnHealthChanged -= HandleHealthChanged;
        boss.OnDeathCompleted -= HandleDeathCompleted;
    }

    private void Start()
    {
        if (bossNameText != null)
            bossNameText.text = bossName;

        if (boss != null)
        {
            float normalized = boss.MaxHealth > 0f
                ? Mathf.Clamp01(boss.CurrentHealth / boss.MaxHealth)
                : 0f;

            targetNormalizedHealth = normalized;
            displayedNormalizedHealth = normalized;

            if (healthSlider != null)
                healthSlider.value = displayedNormalizedHealth;

            if (hudRoot != null)
                hudRoot.SetActive(true);
        }
    }

    private void Update()
    {
        if (healthSlider == null || Mathf.Approximately(displayedNormalizedHealth, targetNormalizedHealth))
            return;

        displayedNormalizedHealth = Mathf.MoveTowards(
            displayedNormalizedHealth,
            targetNormalizedHealth,
            smoothSpeed * Time.deltaTime);

        if (targetNormalizedHealth <= 0f && displayedNormalizedHealth < 0.001f)
            displayedNormalizedHealth = 0f;

        healthSlider.value = displayedNormalizedHealth;
    }

    private void HandleHealthChanged(float currentHealth, float maxHealth)
    {
        targetNormalizedHealth = maxHealth > 0f
            ? Mathf.Clamp01(currentHealth / maxHealth)
            : 0f;
    }

    private void HandleDeathCompleted()
    {
        targetNormalizedHealth = 0f;
        displayedNormalizedHealth = 0f;

        if (healthSlider != null)
            healthSlider.value = 0f;

        if (hideAfterDeath && hudRoot != null)
            hudRoot.SetActive(false);
    }
}
