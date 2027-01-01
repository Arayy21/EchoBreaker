using UnityEngine;
using UnityEngine.SceneManagement;

public class FinishGate : MonoBehaviour
{
    [Header("Panel UI Stage Clear")]
    [SerializeField] private GameObject stageClearPanel;

    [Header("Zona Berikutnya (opsional)")]
    [Tooltip("Kosong = otomatis memakai urutan ZoneRoute (Zone1 -> Zone3 -> Zone5 ...)")]
    [SerializeField] private string nextSceneName = "";
    [Tooltip("Jika tidak ada panel Stage Clear, langsung pindah ke zona berikutnya")]
    [SerializeField] private bool autoLoadNextWhenNoPanel = true;

    [Header("Kunci Portal (Wajib Kalahkan Semua Musuh)")]
    [SerializeField] private bool requireAllEnemiesDefeated = true;
    [SerializeField] private string enemyTag = "Enemy";

    private SpriteRenderer spriteRenderer;
    private BoxCollider2D boxCollider;
    private bool isUnlocked = false;
    private bool hasTriggered = false;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        boxCollider = GetComponent<BoxCollider2D>();

        if (stageClearPanel != null)
        {
            stageClearPanel.SetActive(false);
        }

        if (requireAllEnemiesDefeated)
        {
            // Sembunyikan portal & matikan collider di awal
            SetPortalVisible(false);
        }
        else
        {
            isUnlocked = true;
            SetPortalVisible(true);
        }
    }

    private void Update()
    {
        if (!requireAllEnemiesDefeated || isUnlocked) return;

        // Cek sisa musuh yang masih hidup di scene berdasarkan Tag "Enemy"
        GameObject[] remainingEnemies = GameObject.FindGameObjectsWithTag(enemyTag);
        if (remainingEnemies.Length == 0)
        {
            UnlockPortal();
        }
    }

    private void UnlockPortal()
    {
        isUnlocked = true;
        SetPortalVisible(true);
        Debug.Log("Semua musuh kalah! Portal FinishGate sekarang muncul.");
    }

    private void SetPortalVisible(bool visible)
    {
        if (spriteRenderer != null) spriteRenderer.enabled = visible;
        if (boxCollider != null) boxCollider.enabled = visible;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isUnlocked || hasTriggered) return;

        if (collision.CompareTag("Player"))
        {
            hasTriggered = true;
            ZoneRoute.MarkCleared(SceneManager.GetActiveScene().name);

            // Tanpa panel (mis. Zone 3 yang belum punya UI): langsung lanjut ke misi berikutnya
            if (stageClearPanel == null && autoLoadNextWhenNoPanel && !string.IsNullOrEmpty(ResolveNextScene()))
            {
                GoToNextZone();
                return;
            }

            if (stageClearPanel != null)
            {
                stageClearPanel.SetActive(true);
            }

            Time.timeScale = 0f; // Pause game saat layar Stage Clear muncul
        }
    }

    private string ResolveNextScene()
    {
        if (!string.IsNullOrEmpty(nextSceneName)) return nextSceneName;
        return ZoneRoute.NextOf(SceneManager.GetActiveScene().name);
    }

    // Bisa dipasang ke tombol "Lanjut" pada panel Stage Clear
    public void GoToNextZone()
    {
        Time.timeScale = 1f;

        string next = ResolveNextScene();
        if (string.IsNullOrEmpty(next))
        {
            SceneManager.LoadScene("MainMenu");
            return;
        }

        SceneManager.LoadScene(next);
    }

    public void PlayAgain()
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