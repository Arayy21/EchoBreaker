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
    }

    public void TakeDamage(int damage)
    {
        if (Time.time < lastHitTime + invulnerabilityDuration) return;

        lastHitTime = Time.time;
        currentHealth = Mathf.Clamp(currentHealth - damage, 0, maxHealth);

        if (healthSlider != null)
        {
            healthSlider.value = currentHealth;
        }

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

    private void Die()
    {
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