using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EnemySpawn
{
    [Tooltip("Prefab musuh: Zone5_Guardian / Zone5_Wraith / Zone5_Vehicle (salinan musuh Zone 3)")]
    public GameObject prefab;
    [Tooltip("Jarak spawn ke kanan dari titik trigger (harus di luar layar, kira-kira 24+)")]
    public float xOffset = 28f;
    [Tooltip("Tinggi spawn di atas tanah. Musuh darat jatuh sendiri; Wraith melayang jadi butuh nilai besar")]
    public float yOffset = 3f;
}

// Satu pertempuran: pemain menyentuh trigger -> musuh muncul dari kanan, dinding energi
// di ujung arena menahan pemain sampai semua musuh kalah (gaya Metal Slug).
public class Zone5Encounter : MonoBehaviour
{
    [Header("Pengaturan")]
    [Tooltip("Urutan pertempuran (0, 1, 2, ...). Dipakai untuk melanjutkan dari checkpoint.")]
    public int order;
    public string label = "Gelombang";
    public EnemySpawn[] spawns;
    public float spawnInterval = 0.35f;
    [Tooltip("Dinding energi di ujung arena; aktif selama pertempuran")]
    public GameObject advanceBarrier;

    public bool IsActive { get; private set; }
    public bool IsCleared { get; private set; }

    private readonly List<GameObject> alive = new List<GameObject>();
    private bool started;
    private bool spawningDone;
    private int spawnedCount;

    // Jumlah musuh yang masih harus dikalahkan (termasuk yang belum muncul)
    public int Remaining
    {
        get
        {
            int pending = spawningDone ? 0 : (spawns != null ? spawns.Length - spawnedCount : 0);
            return CountAlive() + Mathf.Max(0, pending);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (started || !other.CompareTag("Player")) return;
        StartCoroutine(Begin());
    }

    private IEnumerator Begin()
    {
        started = true;
        IsActive = true;

        if (advanceBarrier != null) advanceBarrier.SetActive(true);
        if (Zone5Manager.Instance != null) Zone5Manager.Instance.NotifyEncounterStarted(this);

        float groundY = Zone5Manager.Instance != null ? Zone5Manager.Instance.groundY : transform.position.y;

        for (int i = 0; i < spawns.Length; i++)
        {
            spawnedCount++;

            if (spawns[i].prefab != null)
            {
                Vector3 pos = new Vector3(transform.position.x + spawns[i].xOffset, groundY + spawns[i].yOffset, 0f);
                alive.Add(Instantiate(spawns[i].prefab, pos, Quaternion.identity));
            }
            yield return new WaitForSeconds(spawnInterval);
        }

        spawningDone = true;
    }

    private void Update()
    {
        if (!IsActive || !spawningDone) return;

        if (CountAlive() == 0)
        {
            IsActive = false;
            IsCleared = true;

            if (advanceBarrier != null) advanceBarrier.SetActive(false);
            if (Zone5Manager.Instance != null) Zone5Manager.Instance.NotifyEncounterCleared(this);
        }
    }

    private int CountAlive()
    {
        alive.RemoveAll(IsGone);
        return alive.Count;
    }

    // Musuh dianggap selesai jika objeknya hilang atau penanda IsDead-nya true
    private static bool IsGone(GameObject enemy)
    {
        if (enemy == null) return true;

        IEncounterEnemy info = enemy.GetComponent<IEncounterEnemy>();
        return info != null && info.IsDead;
    }

    // Dipanggil Manager saat mengulang dari checkpoint: pertempuran sebelum checkpoint dilewati
    public void MarkClearedSilently()
    {
        started = true;
        spawningDone = true;
        IsActive = false;
        IsCleared = true;

        if (advanceBarrier != null) advanceBarrier.SetActive(false);

        Collider2D c = GetComponent<Collider2D>();
        if (c != null) c.enabled = false;
    }
}
