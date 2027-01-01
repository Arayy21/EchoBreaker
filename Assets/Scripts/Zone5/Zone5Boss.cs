using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Bos Zona 5: ORACLE ENFORCER (truk tempur Oracle).
//
// Pola (sesuai GDD: beberapa fase, pola berbeda, titik kelemahan):
//  - Bos bertarung dalam "ronde": beberapa serangan -> jendela OVERHEAT.
//  - Saat serangan berlangsung inti (titik kelemahan di depan truk) TERTUTUP: tembakan hampir tak berefek.
//  - Saat overheat inti TERBUKA (berkedip oranye): tembakan ke inti berdamage besar + muncul "WEAK!".
//  - Fase 2 (HP <= 66%) menambah Orbital Strike, fase 3 (HP <= 33%) menambah panggilan Kendaraan (musuh Zone 3 versi kecil).
public class Zone5Boss : MonoBehaviour, IAimTarget
{
    private enum Pattern { Burst, Wave, Strike, Summon }

    [Header("Identitas")]
    public string bossName = "ORACLE ENFORCER";

    [Header("Stat")]
    public float maxHealth = 150f;
    [Tooltip("Pengali damage saat mengenai badan truk")]
    public float bodyDamageFactor = 0.4f;
    [Tooltip("Pengali damage ke inti saat inti TERTUTUP")]
    public float coreClosedFactor = 0.2f;
    [Tooltip("Pengali damage ke inti saat inti TERBUKA (titik kelemahan)")]
    public float coreOpenFactor = 2f;
    public int fragmentReward = 300;

    [Header("Kelemahan senjata per fase [fase 1, 2, 3]")]
    public WeaponMode[] phaseWeakness = { WeaponMode.Pulse, WeaponMode.Pierce, WeaponMode.Arc };

    [Header("Fase (rasio HP)")]
    public float phase2Threshold = 0.66f;
    public float phase3Threshold = 0.33f;
    public float introDelay = 2.2f;

    [Header("Ritme per fase [fase 1, 2, 3]")]
    public int[] attacksPerRound = { 2, 3, 3 };
    public float[] attackGap = { 1.8f, 1.4f, 1.0f };
    public float[] overheatTime = { 3.4f, 2.8f, 2.4f };

    [Header("Serangan")]
    public EnemyProjectile projectilePrefab;
    public EnemyProjectile wavePrefab;
    [Tooltip("Musuh yang dipanggil di fase 3 (Kendaraan Zone 3 versi kecil)")]
    public GameObject summonPrefab;
    public Transform muzzle;
    public Collider2D coreCollider;
    public int projectileDamage = 1;
    public float projectileSpeed = 13f;
    public int waveDamage = 2;
    public float waveSpeed = 22f;
    public float waveHeight = 1.4f;
    public int strikeDamage = 2;
    public float strikeWidth = 6f;
    public int maxSummons = 2;

    [Header("Visual")]
    public SpriteFrameAnimator anim;
    public SpriteRenderer coreMarker;
    public Sprite hurtFlashSprite;

    // Event untuk HUD / Manager
    public event Action<float, float> HealthChanged;   // (HP, HP maks)
    public event Action<int> PhaseChanged;             // 2, 3
    public event Action<bool> CoreChanged;             // true = terbuka
    public event Action Defeated;
    public event Action<WeaponMode> WeaknessChanged;   // kelemahan fase berubah (untuk HUD)

    public bool IsActive { get; private set; }
    public bool IsDead { get; private set; }
    public bool CoreOpen { get; private set; }
    public float Health { get; private set; }

    // Mode senjata yang jadi kelemahan bos pada fase sekarang
    public WeaponMode CurrentWeakness
    {
        get { return phaseWeakness[Mathf.Clamp(phase, 0, phaseWeakness.Length - 1)]; }
    }

    // IAimTarget: peluru Arc mengejar inti truk
    public Vector3 AimPoint
    {
        get { return coreCollider != null ? coreCollider.bounds.center : transform.position + Vector3.up * 4f; }
    }

    public bool IsAlive
    {
        get { return this != null && IsActive && !IsDead; }
    }

    private static readonly Color Teal = new Color(0.17f, 0.85f, 0.76f, 1f);
    private static readonly Color Orange = new Color(1f, 0.57f, 0.30f, 1f);

    private Collider2D playerCol;
    private float arenaMinX;
    private float arenaMaxX;
    private float groundY;
    private int phase;                       // 0, 1, 2
    private Pattern lastPattern = Pattern.Summon;
    private readonly List<GameObject> summoned = new List<GameObject>();
    private Vector3 markerBaseScale = Vector3.one;

    private void Awake()
    {
        if (anim == null) anim = GetComponentInChildren<SpriteFrameAnimator>();
        if (coreMarker != null) markerBaseScale = coreMarker.transform.localScale;
        Health = maxHealth;
    }

    private void Update()
    {
        UpdateCoreMarker();
    }

    // Dipanggil Zone5BossArena saat pemain masuk arena
    public void Activate(float minX, float maxX, float groundSurfaceY)
    {
        if (IsActive || IsDead) return;

        arenaMinX = minX;
        arenaMaxX = maxX;
        groundY = groundSurfaceY;
        playerCol = Zone5Util.FindPlayerCollider();
        Health = maxHealth;
        IsActive = true;
        WeaponProjectile.Targets.Add(this);

        if (HealthChanged != null) HealthChanged(Health, maxHealth);
        if (WeaknessChanged != null) WeaknessChanged(CurrentWeakness);

        StartCoroutine(BossRoutine());
    }

    // ---------------------------------------------------------------- Damage

    // Dipanggil BossHurtbox. 'hit' membawa mode senjata, damage, dan penetrasi armor.
    public void ReceiveHit(WeaponHit hit, bool isCore, Vector3 popupPos)
    {
        if (!IsActive || IsDead || introRunning) return;

        // Faktor dasar: inti terbuka = titik lemah, inti tertutup = perisai, badan = berlapis armor
        float factor;
        if (isCore) factor = CoreOpen ? coreOpenFactor : coreClosedFactor;
        else factor = WeaponModeInfo.PenetrateFactor(bodyDamageFactor, hit.armorPenetration);   // Pierce menembus armor badan

        // Kelemahan fase ini (GDD: Enemy Counter) memberi x1.5
        bool matchesWeakness = !hit.neutral && hit.mode == CurrentWeakness;
        if (matchesWeakness) factor *= WeaponModeInfo.WeaknessMultiplier;

        float dealt = hit.damage * factor;
        Health = Mathf.Max(0f, Health - dealt);

        string number = dealt.ToString("0.#", CultureInfo.InvariantCulture);
        Color modeColor = hit.neutral ? Color.white : WeaponModeInfo.ColorOf(hit.mode);
        bool showWeak = matchesWeakness || (isCore && CoreOpen);

        if (showWeak)
        {
            DamagePopup.Spawn(popupPos, "WEAK! " + number, WeaponModeInfo.WeakColor, 26f);
            FxBurst.Spawn(hit.point, WeaponModeInfo.WeakColor, 9, 14f, 0.35f, 0.4f);
            Zone5Audio.Play(Sfx.WeakHit, popupPos);
        }
        else
        {
            DamagePopup.Spawn(popupPos, number, new Color(0.6f, 0.8f, 0.9f), 18f);
            FxBurst.Spawn(hit.point, modeColor, 4, 9f, 0.25f, 0.25f);
            Zone5Audio.Play(Sfx.Hit, popupPos);
        }

        if (anim != null && hurtFlashSprite != null) anim.Flash(hurtFlashSprite, 0.06f);

        if (HealthChanged != null) HealthChanged(Health, maxHealth);

        if (Health <= 0f)
        {
            Die();
            return;
        }

        CheckPhase();
    }

    private void CheckPhase()
    {
        float ratio = Health / maxHealth;
        int newPhase = ratio <= phase3Threshold ? 2 : (ratio <= phase2Threshold ? 1 : 0);

        if (newPhase > phase)
        {
            phase = newPhase;
            ClearEnemyProjectiles();
            if (PhaseChanged != null) PhaseChanged(phase + 1);
            if (WeaknessChanged != null) WeaknessChanged(CurrentWeakness);
            Zone5Audio.Play(Sfx.BossPhase);
            StartCoroutine(PhaseShiftFx());
        }
    }

    private IEnumerator PhaseShiftFx()
    {
        if (anim != null) anim.PlayOnce("special");
        yield return null;
    }

    // ---------------------------------------------------------------- Alur utama

    private bool introRunning;

    private IEnumerator BossRoutine()
    {
        introRunning = true;
        SetCore(false);
        yield return new WaitForSeconds(introDelay);
        introRunning = false;

        while (!IsDead)
        {
            // 1) Ronde serangan: inti tertutup
            SetCore(false);
            int attacks = attacksPerRound[Mathf.Clamp(phase, 0, attacksPerRound.Length - 1)];

            for (int i = 0; i < attacks && !IsDead; i++)
            {
                yield return StartCoroutine(PerformAttack());
                yield return new WaitForSeconds(attackGap[Mathf.Clamp(phase, 0, attackGap.Length - 1)]);
            }

            if (IsDead) yield break;

            // 2) Overheat: bos berhenti menyerang, inti terbuka
            SetCore(true);
            if (anim != null) anim.Play("idle");
            yield return new WaitForSeconds(overheatTime[Mathf.Clamp(phase, 0, overheatTime.Length - 1)]);
        }
    }

    private IEnumerator PerformAttack()
    {
        List<Pattern> pool = new List<Pattern> { Pattern.Burst, Pattern.Wave };
        if (phase >= 1) pool.Add(Pattern.Strike);
        if (phase >= 2) pool.Add(Pattern.Summon);

        // Hindari mengulang pola yang sama berturut-turut
        if (pool.Count > 1) pool.Remove(lastPattern);

        Pattern chosen = pool[UnityEngine.Random.Range(0, pool.Count)];
        lastPattern = chosen;

        switch (chosen)
        {
            case Pattern.Burst: yield return StartCoroutine(BurstAttack()); break;
            case Pattern.Wave: yield return StartCoroutine(GroundWaveAttack()); break;
            case Pattern.Strike: yield return StartCoroutine(OrbitalStrikeAttack()); break;
            case Pattern.Summon: yield return StartCoroutine(SummonAttack()); break;
        }
    }

    // ---------------------------------------------------------------- Pola serangan

    // Tembakan beruntun ke arah pemain (fase 3: 3 arah)
    private IEnumerator BurstAttack()
    {
        int shots = 3 + phase;

        for (int i = 0; i < shots && !IsDead; i++)
        {
            if (anim != null) anim.PlayOnce(i % 2 == 0 ? "attack1" : "attack2");
            yield return new WaitForSeconds(0.18f);

            FireAimed(phase >= 2 ? 3 : 1);
            yield return new WaitForSeconds(0.38f);
        }
    }

    private void FireAimed(int count)
    {
        if (projectilePrefab == null) return;

        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 8f;
        Vector2 aim = playerCol != null ? (Vector2)playerCol.bounds.center : (Vector2)origin + Vector2.left * 12f;
        Vector2 dir = (aim - (Vector2)origin).normalized;

        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0f : Mathf.Lerp(-14f, 14f, i / (float)(count - 1));
            Vector2 d = Quaternion.Euler(0f, 0f, angle) * dir;
            EnemyProjectile.Spawn(projectilePrefab, origin, d, projectileDamage, projectileSpeed);
        }

        Zone5Audio.Play(Sfx.EnemyShot, origin);
    }

    // Gelombang energi yang menyusuri tanah: pemain harus melompat
    private IEnumerator GroundWaveAttack()
    {
        if (wavePrefab == null) yield break;

        float y = groundY + waveHeight * 0.5f + 0.1f;
        float startX = (coreCollider != null ? coreCollider.bounds.min.x : transform.position.x) - 1f;
        float length = Mathf.Max(2f, startX - arenaMinX);

        SpriteRenderer warning = Zone5Util.MakeBox(
            "WaveWarning",
            new Vector2(arenaMinX + length * 0.5f, y),
            new Vector2(length, waveHeight),
            new Color(1f, 0.57f, 0.30f, 0.3f), 3);

        if (anim != null) anim.PlayOnce("attack2");
        yield return StartCoroutine(Blink(warning, 0.9f));
        if (warning != null) Destroy(warning.gameObject);

        if (!IsDead)
        {
            EnemyProjectile.Spawn(wavePrefab, new Vector3(startX, y, 0f), Vector2.left, waveDamage, waveSpeed);
            Zone5Audio.Play(Sfx.LaserOn, new Vector3(startX, y, 0f));
        }
    }

    // Serangan dari langit di beberapa titik (ada garis peringatan di tanah)
    private IEnumerator OrbitalStrikeAttack()
    {
        int count = 2 + phase;
        float[] xs = new float[count];
        float playerX = playerCol != null ? playerCol.bounds.center.x : (arenaMinX + arenaMaxX) * 0.5f;

        // Serangan hanya jatuh di sisi pemain (di depan inti truk), bukan di atas badan bos
        float minStrikeX = arenaMinX + strikeWidth * 0.5f;
        float maxStrikeX = (coreCollider != null ? coreCollider.bounds.min.x : arenaMaxX) - strikeWidth * 0.5f;
        maxStrikeX = Mathf.Max(minStrikeX, maxStrikeX);

        xs[0] = Mathf.Clamp(playerX, minStrikeX, maxStrikeX);
        for (int i = 1; i < count; i++)
        {
            xs[i] = UnityEngine.Random.Range(minStrikeX, maxStrikeX);
        }

        if (anim != null) anim.PlayOnce("special");

        SpriteRenderer[] warnings = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            warnings[i] = Zone5Util.MakeBox(
                "StrikeWarning",
                new Vector2(xs[i], groundY + 0.4f),
                new Vector2(strikeWidth, 0.8f),
                new Color(1f, 0.2f, 0.2f, 0.5f), 3);
        }

        float t = 0f;
        while (t < 1.2f)
        {
            t += Time.deltaTime;
            for (int i = 0; i < count; i++)
            {
                if (warnings[i] == null) continue;
                float p = Mathf.PingPong(t * 6f, 1f);
                warnings[i].color = Color.Lerp(new Color(1f, 0.2f, 0.2f, 0.25f), new Color(1f, 0.2f, 0.2f, 0.9f), p);
            }
            yield return null;
        }

        Zone5Audio.Play(Sfx.BossStrike);

        for (int i = 0; i < count; i++)
        {
            if (warnings[i] != null) Destroy(warnings[i].gameObject);

            SpriteRenderer beam = Zone5Util.MakeBox(
                "OrbitalStrike",
                new Vector2(xs[i], groundY + 10f),
                new Vector2(strikeWidth, 20f),
                new Color(1f, 0.85f, 0.6f, 0.9f), 6);
            Destroy(beam.gameObject, 0.3f);

            if (playerCol != null)
            {
                Bounds zone = new Bounds(new Vector3(xs[i], groundY + 10f, 0f), new Vector3(strikeWidth, 20f, 10f));
                if (playerCol.bounds.Intersects(zone))
                {
                    Zone5Util.DamagePlayer(playerCol, strikeDamage);
                }
            }
        }

        yield return new WaitForSeconds(0.4f);
    }

    // Memanggil Kendaraan kecil dari depan truk bos (fase 3)
    private IEnumerator SummonAttack()
    {
        summoned.RemoveAll(s => s == null);
        int free = maxSummons - summoned.Count;
        if (summonPrefab == null || free <= 0) yield break;

        if (anim != null) anim.PlayOnce("special");
        yield return new WaitForSeconds(0.6f);

        int spawnCount = Mathf.Min(2, free);
        for (int i = 0; i < spawnCount && !IsDead; i++)
        {
            // Muncul di depan truk bos (bukan di atas pemain) dan jatuh sedikit ke tanah
            float frontX = coreCollider != null ? coreCollider.bounds.min.x : arenaMaxX - 14f;
            Vector3 pos = new Vector3(frontX - 3f - i * 5f, groundY + 4f, 0f);
            summoned.Add(Instantiate(summonPrefab, pos, Quaternion.identity));
        }
    }

    private IEnumerator Blink(SpriteRenderer sr, float duration)
    {
        Color a = new Color(1f, 0.57f, 0.30f, 0.2f);
        Color b = new Color(1f, 0.2f, 0.2f, 0.85f);
        float t = 0f;

        while (t < duration && sr != null)
        {
            t += Time.deltaTime;
            sr.color = Color.Lerp(a, b, Mathf.PingPong(t * 6f, 1f));
            yield return null;
        }
    }

    // ---------------------------------------------------------------- Inti & kematian

    private void SetCore(bool open)
    {
        if (CoreOpen == open) return;
        CoreOpen = open;
        if (CoreChanged != null) CoreChanged(open);
    }

    private void UpdateCoreMarker()
    {
        if (coreMarker == null || IsDead) return;

        if (CoreOpen)
        {
            float p = Mathf.PingPong(Time.time * 5f, 1f);
            coreMarker.color = Color.Lerp(Orange, Color.white, p);
            coreMarker.transform.localScale = markerBaseScale * (1f + 0.3f * p);
        }
        else
        {
            coreMarker.color = new Color(Teal.r, Teal.g, Teal.b, 0.35f);
            coreMarker.transform.localScale = markerBaseScale;
        }
    }

    private void ClearEnemyProjectiles()
    {
        EnemyProjectile[] all = FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Destroy(all[i].gameObject);
        }
    }

    private void Die()
    {
        IsDead = true;
        IsActive = false;
        WeaponProjectile.Targets.Remove(this);
        StopAllCoroutines();

        ClearEnemyProjectiles();

        for (int i = 0; i < summoned.Count; i++)
        {
            if (summoned[i] != null) Destroy(summoned[i]);
        }
        summoned.Clear();

        if (coreMarker != null) coreMarker.gameObject.SetActive(false);

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }

        if (anim != null) anim.PlayOnce("death", null, true);

        Zone5Audio.Play(Sfx.BossStrike);
        FxBurst.Spawn(AimPoint, WeaponModeInfo.WeakColor, 24, 22f, 0.7f, 0.9f);

        PlayerProgress.AddFragments(fragmentReward);
        DamagePopup.Spawn(transform.position + Vector3.up * 8f, "+" + fragmentReward + " EF", Teal, 30f);

        if (CoreChanged != null) CoreChanged(false);
        if (Defeated != null) Defeated();
    }
}
