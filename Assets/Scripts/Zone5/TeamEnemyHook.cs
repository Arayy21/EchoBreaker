using UnityEngine;

public enum TeamEnemyKind
{
    Guardian,   // GuardianAI (Enemy2)
    Wraith,     // WraithAI   (Enemy3)
    Vehicle     // Kendaraan  (Enemy1 + EnemyVehicleAI + EnemyHealth)
}

// Dipasang oleh Zone5SceneBuilder pada salinan musuh Zone 3 yang dipakai ulang di Zona 5.
// Skrip AI asli (GuardianAI, WraithAI, EnemyVehicleAI) TIDAK diubah; komponen ini hanya menambah:
//  - IsDead untuk Zone5Encounter (menentukan pertempuran selesai)
//  - sasaran bagi peluru Arc yang mengejar
//  - penanda kelemahan (wajik berwarna) di atas kepala
//  - efek, suara, dan hadiah Echo Fragments saat musuh mati
public class TeamEnemyHook : MonoBehaviour, IEncounterEnemy, IAimTarget
{
    public TeamEnemyKind kind;
    [Tooltip("Mode senjata yang menjadi kelemahan (hanya untuk penanda visual)")]
    public WeaponMode weakness = WeaponMode.Pulse;
    public int reward = 20;

    private static bool quitting;

    private GuardianAI guardian;
    private WraithAI wraith;
    private Collider2D col;
    private GameObject marker;
    private bool seenAlive;
    private bool dead;

    public bool IsDead { get { return dead; } }
    public bool IsAlive { get { return this != null && !dead && isActiveAndEnabled; } }

    public Vector3 AimPoint
    {
        get { return col != null ? col.bounds.center : transform.position; }
    }

    private void Awake()
    {
        guardian = GetComponent<GuardianAI>();
        wraith = GetComponent<WraithAI>();
        col = GetComponentInChildren<Collider2D>();
    }

    private void OnEnable()
    {
        WeaponProjectile.Targets.Add(this);
    }

    private void OnDisable()
    {
        WeaponProjectile.Targets.Remove(this);
    }

    private void OnApplicationQuit()
    {
        quitting = true;
    }

    private void Start()
    {
        CreateMarker();
    }

    private void Update()
    {
        if (dead || kind == TeamEnemyKind.Vehicle) return;

        // currentHP baru terisi setelah Start milik AI; matikan hanya jika pernah terlihat hidup
        float hp = kind == TeamEnemyKind.Guardian
            ? (guardian != null ? guardian.currentHP : 1f)
            : (wraith != null ? wraith.currentHP : 1f);

        if (hp > 0f) seenAlive = true;
        else if (seenAlive) HandleDeath();
    }

    // Kendaraan tidak punya HP yang bisa dibaca: EnemyHealth langsung menghancurkan objeknya saat mati
    private void OnDestroy()
    {
        if (kind != TeamEnemyKind.Vehicle || dead || quitting) return;
        if (!gameObject.scene.isLoaded) return;

        HandleDeath();
    }

    private void HandleDeath()
    {
        dead = true;
        WeaponProjectile.Targets.Remove(this);

        Vector3 center = AimPoint;

        PlayerProgress.AddFragments(reward);
        DamagePopup.Spawn(center + Vector3.up * 3f, "+" + reward + " EF", new Color(0.17f, 0.85f, 0.76f), 16f);
        Zone5Audio.Play(Sfx.EnemyDeath, center);
        FxBurst.Spawn(center, WeaponModeInfo.ColorOf(weakness), 14, 16f, 0.5f, 0.55f);

        if (marker != null) marker.SetActive(false);
    }

    // Wajik kecil di atas kepala; warnanya = mode senjata yang jadi kelemahan musuh
    private void CreateMarker()
    {
        marker = new GameObject("WeaknessMarker");
        marker.transform.SetParent(transform, false);

        Vector3 top = col != null
            ? new Vector3(col.bounds.center.x, col.bounds.max.y + 1.3f, transform.position.z)
            : transform.position + Vector3.up * 5f;
        marker.transform.position = top;
        marker.transform.rotation = Quaternion.Euler(0f, 0f, 45f);

        // ukuran dunia ± 0.9 unit, apa pun skala induknya
        Vector3 parentScale = transform.lossyScale;
        float sx = 0.9f / Mathf.Max(0.01f, Mathf.Abs(parentScale.x));
        float sy = 0.9f / Mathf.Max(0.01f, Mathf.Abs(parentScale.y));
        marker.transform.localScale = new Vector3(sx, sy, 1f);

        SpriteRenderer sr = marker.AddComponent<SpriteRenderer>();
        sr.sprite = Zone5Util.Square;
        sr.color = WeaponModeInfo.ColorOf(weakness);
        sr.sortingOrder = 8;
    }
}
