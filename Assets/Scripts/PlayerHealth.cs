using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    [Header("Pengaturan Nyawa")]
    [SerializeField] private int maxHealth = 5;
    [SerializeField] private float invulnerabilityDuration = 1f;
    private int currentHealth;
    private float lastHitTime;

    [Header("UI Health Bar (Opsional)")]
    [SerializeField] private Slider healthSlider;

    private void Start()
    {
        currentHealth = maxHealth;

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
    }

    public void TakeDamage(int damage)
    {
        // Cegah damage beruntun dalam waktu singkat
        if (Time.time < lastHitTime + invulnerabilityDuration) return;

        lastHitTime = Time.time;
        currentHealth = Mathf.Clamp(currentHealth - damage, 0, maxHealth);

        if (healthSlider != null)
        {
            healthSlider.value = currentHealth;
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        // Restart scene Zone1 saat darah habis
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}