using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    [Header("Pengaturan Nyawa")]
    [SerializeField] private int maxHealth = 5;
    [SerializeField] private float invulnerabilityDuration = 1f;
    private int currentHealth;
    private float lastHitTime = -999f;

    [Header("Efek Hurt (Kedip Merah)")]
    [SerializeField] private Color hurtColor = new Color(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private float flashInterval = 0.1f;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Coroutine flashCoroutine;

    [Header("UI Health Bar & Game Over")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private GameObject gameOverPanel;

    // ---- [Zona 5] Kait tambahan; Zone 1 & Zone 3 tidak terpengaruh ----
    // Jika OnDied punya pendengar (Zone5Manager), Game Over ditangani pendengar itu.
    public event Action<int, int> OnHealthChanged;   // (HP sekarang, HP maksimum)
    public event Action OnDied;
    public event Action OnDamageAvoided;             // serangan dihindari saat i-frame Dodge

    public int CurrentHealth { get { return currentHealth; } }
    public int MaxHealth { get { return maxHealth; } }
    public bool IsDead { get; private set; }

    private float invulnerableUntil;
    private float lastAvoidTime = -10f;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        currentHealth = maxHealth;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        NotifyHealthChanged();
    }

    public void TakeDamage(int damage)
    {
        if (IsDead) return;

        // [Zona 5] Kebal sementara (Dodge): serangan dihindari
        if (Time.time < invulnerableUntil)
        {
            if (OnDamageAvoided != null && Time.time - lastAvoidTime > 0.35f)
            {
                lastAvoidTime = Time.time;
                OnDamageAvoided();
            }
            return;
        }

        if (Time.time < lastHitTime + invulnerabilityDuration) return;

        lastHitTime = Time.time;
        currentHealth = Mathf.Clamp(currentHealth - damage, 0, maxHealth);

        if (healthSlider != null)
        {
            healthSlider.value = currentHealth;
        }

        NotifyHealthChanged();

        // Jalankan efek kedip hurt
        if (spriteRenderer != null)
        {
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(HurtFlash());
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private IEnumerator HurtFlash()
    {
        float endTime = Time.time + invulnerabilityDuration;

        while (Time.time < endTime)
        {
            spriteRenderer.color = hurtColor;
            yield return new WaitForSeconds(flashInterval);
            spriteRenderer.color = originalColor;
            yield return new WaitForSeconds(flashInterval);
        }

        spriteRenderer.color = originalColor;
    }

    // [Zona 5] Dipakai Dodge: kebal selama 'seconds' detik
    public void GrantInvulnerability(float seconds)
    {
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    // [Zona 5] Dipakai checkpoint / pickup
    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        if (healthSlider != null) healthSlider.value = currentHealth;
        NotifyHealthChanged();
    }

    // [Zona 5] Dipakai Zone5Manager untuk menyesuaikan / memulihkan HP
    public void SetMaxHealth(int value, bool refill)
    {
        maxHealth = Mathf.Max(1, value);
        currentHealth = refill ? maxHealth : Mathf.Min(currentHealth, maxHealth);

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
        NotifyHealthChanged();
    }

    private void NotifyHealthChanged()
    {
        if (OnHealthChanged != null) OnHealthChanged(currentHealth, maxHealth);
    }

    private void Die()
    {
        IsDead = true;

        // [Zona 5] Pendengar (Zone5Manager) yang mengatur Game Over / ulang dari checkpoint
        if (OnDied != null)
        {
            OnDied();
            return;
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            Time.timeScale = 0f;
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void RetryLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}