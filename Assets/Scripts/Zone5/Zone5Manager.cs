using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pengatur alur Zona 5: HUD, checkpoint, Game Over, pertempuran, bos, dan Zone Clear.
public class Zone5Manager : MonoBehaviour
{
    public static Zone5Manager Instance { get; private set; }

    [Header("Referensi (diisi otomatis oleh Zone5SceneBuilder)")]
    public Zone5Hud hud;
    public Zone5Boss boss;
    public Zone5Encounter[] encounters;
    public Zone5Checkpoint[] checkpoints;

    [Header("Pengaturan")]
    [Tooltip("Y permukaan tanah (tempat musuh & bos berpijak)")]
    public float groundY;
    [Tooltip("0 = pakai HP pemain dari scene (sama seperti Zone 1 / Zone 3). Isi angka untuk menimpa.")]
    public int playerMaxHealth = 0;
    public string zoneTitle = "ZONA 5";
    public string mainMenuScene = "MainMenu";

    // Progres checkpoint bertahan saat scene dimuat ulang (static)
    private static int savedCheckpoint = -1;
    private static int savedClearedEncounters;
    private static bool restarting;

    private static readonly Color Teal = new Color(0.17f, 0.85f, 0.76f, 1f);
    private static readonly Color Orange = new Color(1f, 0.57f, 0.30f, 1f);

    private PlayerHealth playerHealth;
    private PlayerWeapon playerWeapon;
    private PlayerDodge playerDodge;
    private Transform playerTransform;
    private int lastHealth;
    private bool gameOver;
    private bool bossStarted;
    private bool bossDefeated;
    private float nextObjectiveRefresh;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        // Masuk dari menu = mulai baru; dimuat ulang oleh Retry = lanjut dari checkpoint
        if (!restarting) ResetProgress();
        restarting = false;
    }

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
            playerHealth = player.GetComponent<PlayerHealth>();
            playerWeapon = player.GetComponent<PlayerWeapon>();
            playerDodge = player.GetComponent<PlayerDodge>();
        }

        if (playerHealth != null)
        {
            if (playerMaxHealth > 0) playerHealth.SetMaxHealth(playerMaxHealth, true);
            lastHealth = playerHealth.CurrentHealth;
            playerHealth.OnHealthChanged += OnPlayerHealthChanged;
            playerHealth.OnDied += OnPlayerDied;
            playerHealth.OnDamageAvoided += OnDamageAvoided;
        }

        if (playerWeapon != null) playerWeapon.ModeChanged += OnWeaponChanged;

        PlayerProgress.OnFragmentsChanged += OnFragmentsChanged;

        if (boss != null)
        {
            boss.HealthChanged += OnBossHealthChanged;
            boss.PhaseChanged += OnBossPhaseChanged;
            boss.CoreChanged += OnBossCoreChanged;
            boss.Defeated += OnBossDefeated;
            boss.WeaknessChanged += OnBossWeaknessChanged;
        }

        if (hud != null)
        {
            hud.retryButton.onClick.AddListener(() => { Zone5Audio.Play(Sfx.UiClick); Retry(); });
            hud.gameOverMenuButton.onClick.AddListener(() => { Zone5Audio.Play(Sfx.UiClick); BackToMenu(); });
            hud.clearRetryButton.onClick.AddListener(() => { Zone5Audio.Play(Sfx.UiClick); RestartZone(); });
            hud.clearMenuButton.onClick.AddListener(() => { Zone5Audio.Play(Sfx.UiClick); BackToMenu(); });
            if (hud.clearNextButton != null)
            {
                hud.clearNextButton.onClick.AddListener(() => { Zone5Audio.Play(Sfx.UiClick); LoadNextZone(); });
            }

            hud.SetFragments(PlayerProgress.EchoFragments);
            if (playerHealth != null) hud.SetPlayerHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            if (playerWeapon != null) hud.SetWeapon(playerWeapon.Current);
            hud.SetDodge(1f);
            hud.ShowControls(12f);
        }

        RestoreCheckpoint();

        if (hud != null)
        {
            hud.ShowMessage(zoneTitle + " - TEROBOS PERTAHANAN ORACLE", 2.5f, Teal);
        }

        Zone5Audio.Music(MusicTrack.Zone);
    }

    private void OnDestroy()
    {
        PlayerProgress.OnFragmentsChanged -= OnFragmentsChanged;

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= OnPlayerHealthChanged;
            playerHealth.OnDied -= OnPlayerDied;
            playerHealth.OnDamageAvoided -= OnDamageAvoided;
        }

        if (playerWeapon != null) playerWeapon.ModeChanged -= OnWeaponChanged;

        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // Pintasan keyboard (dicek tiap frame agar tidak terlewat)
        if ((gameOver || bossDefeated) && Input.GetKeyDown(KeyCode.R))
        {
            if (gameOver) Retry();
            else RestartZone();
            return;
        }

        // Bar cooldown Dodge diperbarui tiap frame
        if (hud != null && playerDodge != null) hud.SetDodge(playerDodge.ReadyRatio);

        if (hud == null || Time.unscaledTime < nextObjectiveRefresh) return;
        nextObjectiveRefresh = Time.unscaledTime + 0.2f;

        RefreshObjective();
    }

    private void RefreshObjective()
    {
        if (bossDefeated)
        {
            hud.SetObjective(zoneTitle + " SELESAI");
            return;
        }

        if (bossStarted && boss != null)
        {
            hud.SetObjective("Kalahkan " + boss.bossName + " - tembak INTI saat berkedip oranye");
            return;
        }

        for (int i = 0; i < encounters.Length; i++)
        {
            if (encounters[i] != null && encounters[i].IsActive)
            {
                hud.SetObjective("Habisi musuh: " + encounters[i].Remaining + " tersisa");
                return;
            }
        }

        hud.SetObjective(zoneTitle + " - Maju ke kanan");
    }

    // ---------------------------------------------------------------- Checkpoint

    private void RestoreCheckpoint()
    {
        if (savedCheckpoint < 0) return;

        Zone5Checkpoint target = null;
        for (int i = 0; i < checkpoints.Length; i++)
        {
            if (checkpoints[i] == null) continue;
            if (checkpoints[i].index <= savedCheckpoint) checkpoints[i].MarkReached();
            if (checkpoints[i].index == savedCheckpoint) target = checkpoints[i];
        }

        for (int i = 0; i < encounters.Length; i++)
        {
            if (encounters[i] != null && encounters[i].order < savedClearedEncounters)
            {
                encounters[i].MarkClearedSilently();
            }
        }

        if (target != null && playerTransform != null)
        {
            Vector3 pos = playerTransform.position;
            pos.x = target.transform.position.x;
            playerTransform.position = pos;

            // Kamera langsung pindah (tanpa meluncur dari awal level)
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 camPos = cam.transform.position;
                camPos.x = pos.x + 2f;
                cam.transform.position = camPos;
            }
        }
    }

    public void ReachCheckpoint(Zone5Checkpoint checkpoint)
    {
        savedCheckpoint = checkpoint.index;

        int cleared = 0;
        for (int i = 0; i < encounters.Length; i++)
        {
            if (encounters[i] != null && encounters[i].IsCleared) cleared++;
        }
        savedClearedEncounters = cleared;

        if (playerHealth != null) playerHealth.SetMaxHealth(playerHealth.MaxHealth, true);
        if (hud != null) hud.ShowMessage("CHECKPOINT - HP PULIH", 1.8f, Teal);
        Zone5Audio.Play(Sfx.Checkpoint);
    }

    private static void ResetProgress()
    {
        savedCheckpoint = -1;
        savedClearedEncounters = 0;
    }

    // ---------------------------------------------------------------- Notifikasi dari objek lain

    public void NotifyEncounterStarted(Zone5Encounter encounter)
    {
        if (hud != null) hud.ShowMessage("MUSUH TERDETEKSI!", 1.5f, Orange);
    }

    public void NotifyEncounterCleared(Zone5Encounter encounter)
    {
        if (hud == null) return;

        hud.ShowMessage("AREA AMAN", 1.5f, Teal);
        hud.ShowGoArrow(4f);
    }

    public void NotifyBossStart()
    {
        bossStarted = true;
        if (boss == null || hud == null) return;

        hud.ShowBoss(boss.bossName);
        hud.ShowMessage("PERINGATAN!  " + boss.bossName, 2.2f, Orange);

        // Alarm bahaya + musik pertarungan bos (Audio Feedback di GDD)
        Zone5Audio.Play(Sfx.Alarm);
        Zone5Audio.Music(MusicTrack.Boss);
    }

    private void OnPlayerHealthChanged(int current, int max)
    {
        if (hud != null) hud.SetPlayerHealth(current, max);

        // HP berkurang = terkena serangan
        if (current < lastHealth && current > 0) Zone5Audio.Play(Sfx.PlayerHurt);
        lastHealth = current;
    }

    private void OnDamageAvoided()
    {
        if (playerTransform == null) return;

        Vector3 pos = playerTransform.position + Vector3.up * 6f;
        DamagePopup.Spawn(pos, "DODGE!", Teal, 24f);
        Zone5Audio.Play(Sfx.DodgeAvoid);
    }

    private void OnWeaponChanged(WeaponMode mode)
    {
        if (hud != null) hud.SetWeapon(mode);
    }

    private void OnBossWeaknessChanged(WeaponMode mode)
    {
        if (hud != null) hud.SetBossWeakness(mode);
    }

    private void OnFragmentsChanged(int total)
    {
        if (hud != null) hud.SetFragments(total);
    }

    private void OnBossHealthChanged(float current, float max)
    {
        if (hud != null) hud.SetBossHealth(current, max);
    }

    private void OnBossPhaseChanged(int phase)
    {
        if (hud == null) return;

        hud.SetBossPhase(phase);
        hud.ShowMessage("FASE " + phase + "  -  KELEMAHAN BERUBAH", 1.8f, Orange);
    }

    private void OnBossCoreChanged(bool open)
    {
        if (hud != null && open && !bossDefeated)
        {
            hud.ShowMessage("INTI TERBUKA - TEMBAK!", 1.2f, Orange);
            Zone5Audio.Play(Sfx.CoreOpen);
        }
    }

    // ---------------------------------------------------------------- Game Over / Zone Clear

    private void OnPlayerDied()
    {
        if (gameOver || bossDefeated) return;
        gameOver = true;

        // Matikan kontrol pemain
        PlayerMovement movement = playerTransform.GetComponent<PlayerMovement>();
        if (movement != null) movement.enabled = false;
        PlayerShoot shoot = playerTransform.GetComponent<PlayerShoot>();
        if (shoot != null) shoot.enabled = false;
        if (playerWeapon != null) playerWeapon.enabled = false;
        if (playerDodge != null) playerDodge.enabled = false;

        Rigidbody2D rb = playerTransform.GetComponent<Rigidbody2D>();
        if (rb != null) rb.velocity = Vector2.zero;

        string reason = bossStarted
            ? "Kaeleen tumbang melawan " + (boss != null ? boss.bossName : "bos") + "."
            : "Kaeleen tumbang di tengah pertahanan Oracle.";

        if (hud != null) hud.ShowGameOver(reason + "\nUlangi dari checkpoint terakhir?");

        Zone5Audio.Music(MusicTrack.None);
        Zone5Audio.Play(Sfx.GameOver);
        Time.timeScale = 0f;
    }

    private void OnBossDefeated()
    {
        if (bossDefeated) return;
        bossDefeated = true;

        if (hud != null) hud.HideBoss();
        Zone5Audio.Music(MusicTrack.None);
        StartCoroutine(ZoneClearRoutine());
    }

    private IEnumerator ZoneClearRoutine()
    {
        if (hud != null) hud.ShowMessage("BOS DIKALAHKAN!", 2.5f, Teal);
        yield return new WaitForSeconds(3f);

        Zone5Audio.Play(Sfx.ZoneClear);

        // Catat kemajuan (dipakai menu Zone Select nanti) dan cek apakah masih ada misi berikutnya
        string scene = SceneManager.GetActiveScene().name;
        ZoneRoute.MarkCleared(scene);
        string next = ZoneRoute.NextOf(scene);
        bool hasNext = !string.IsNullOrEmpty(next);

        if (hud != null)
        {
            string summary = hasNext
                ? zoneTitle + " SELESAI\nEcho Fragments terkumpul: " + PlayerProgress.EchoFragments + "\nMisi berikutnya: " + next
                : "ORACLE TELAH DIKALAHKAN\nKota kembali bebas. ECHO BREAKER TAMAT.\nEcho Fragments terkumpul: " + PlayerProgress.EchoFragments;

            hud.ShowZoneClear(summary, hasNext);
        }
    }

    // ---------------------------------------------------------------- Tombol

    public void Retry()
    {
        restarting = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void RestartZone()
    {
        ResetProgress();
        restarting = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Lanjut ke misi berikutnya sesuai urutan ZoneRoute
    public void LoadNextZone()
    {
        string next = ZoneRoute.NextOf(SceneManager.GetActiveScene().name);
        Time.timeScale = 1f;
        SceneManager.LoadScene(string.IsNullOrEmpty(next) ? mainMenuScene : next);
    }

    public void BackToMenu()
    {
        ResetProgress();
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }
}
