using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Peluru pemain untuk semua mode senjata. Perbedaan ada di data (prefab):
//  Pulse : cepat, 1 target
//  Pierce: menembus beberapa target + penetrasi armor
//  Arc   : meluncur ke atas lalu melengkung mengejar target terdekat di depan
[RequireComponent(typeof(Rigidbody2D))]
public class WeaponProjectile : MonoBehaviour
{
    // Daftar target yang bisa dikejar (diisi musuh & bos)
    public static readonly List<IAimTarget> Targets = new List<IAimTarget>();

    [Header("Senjata")]
    public WeaponMode mode = WeaponMode.Pulse;
    public float damage = 1f;
    [Range(0f, 1f)] public float armorPenetration = 0f;
    public float speed = 24f;
    public float lifeTime = 1.8f;
    [Tooltip("Jumlah target yang bisa ditembus (Pierce > 1)")]
    public int maxHits = 1;

    [Header("Musuh tim (sama dengan Bullet.cs)")]
    [Tooltip("Pengali damage ke GuardianAI (maxHP Guardian 150)")]
    public float guardianDamageScale = 15f;
    [Tooltip("Pengali damage ke WraithAI")]
    public float wraithDamageScale = 1f;

    [Header("Mengejar (Arc)")]
    public bool homing = false;
    [Tooltip("Derajat per detik")]
    public float turnRate = 240f;
    public float homingRange = 45f;
    [Tooltip("Target hanya dicari di dalam kerucut ini (derajat dari arah tembak)")]
    public float homingAngle = 80f;

    private Rigidbody2D rb;
    private Vector2 direction = Vector2.right;
    private int hits;
    private IAimTarget target;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 dir)
    {
        direction = dir.normalized;
        ApplyDirection();
        Destroy(gameObject, lifeTime);
    }

    private void ApplyDirection()
    {
        rb.velocity = direction * speed;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void FixedUpdate()
    {
        if (!homing) return;

        if (target == null || !target.IsAlive) target = FindTarget();
        if (target == null) return;

        Vector2 toTarget = (Vector2)target.AimPoint - (Vector2)transform.position;
        if (toTarget.sqrMagnitude < 0.01f) return;

        float current = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float wanted = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
        float maxStep = turnRate * Time.fixedDeltaTime;
        float step = Mathf.Clamp(Mathf.DeltaAngle(current, wanted), -maxStep, maxStep);

        float radians = (current + step) * Mathf.Deg2Rad;
        direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        ApplyDirection();
    }

    private IAimTarget FindTarget()
    {
        IAimTarget best = null;
        float bestDistance = homingRange * homingRange;
        float current = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        for (int i = 0; i < Targets.Count; i++)
        {
            IAimTarget candidate = Targets[i];
            if (candidate == null || !candidate.IsAlive) continue;

            Vector2 toCandidate = (Vector2)candidate.AimPoint - (Vector2)transform.position;
            float distance = toCandidate.sqrMagnitude;
            if (distance >= bestDistance) continue;

            float angle = Mathf.Abs(Mathf.DeltaAngle(current, Mathf.Atan2(toCandidate.y, toCandidate.x) * Mathf.Rad2Deg));
            if (angle > homingAngle) continue;

            best = candidate;
            bestDistance = distance;
        }

        return best;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) return;

        // 0) Musuh tim yang sudah teruji di Zone 3: GuardianAI (lemah Pierce) dan WraithAI (lemah Arc)
        GuardianAI guardian = other.GetComponentInParent<GuardianAI>();
        if (guardian != null)
        {
            bool weak = mode == WeaponMode.Pierce;
            float finalDamage = damage * guardianDamageScale;
            guardian.TakeDamage(finalDamage, ModeName());
            ShowTeamHit(other, finalDamage * (weak ? guardian.weaknessMultiplier : guardian.armorMultiplier), weak);
            RegisterHit();
            return;
        }

        WraithAI wraith = other.GetComponentInParent<WraithAI>();
        if (wraith != null)
        {
            bool weak = mode == WeaponMode.Arc;
            float finalDamage = damage * wraithDamageScale;
            wraith.TakeDamage(finalDamage, ModeName());
            ShowTeamHit(other, finalDamage * (weak ? wraith.weaknessMultiplier : wraith.resistMultiplier), weak);
            RegisterHit();
            return;
        }

        // 1) Target yang paham jenis senjata (musuh Zona 5, bagian bos)
        IWeaponDamageable weaponTarget = other.GetComponentInParent<IWeaponDamageable>();
        if (weaponTarget != null)
        {
            WeaponHit hit = new WeaponHit();
            hit.damage = damage;
            hit.mode = mode;
            hit.armorPenetration = armorPenetration;
            hit.point = transform.position;

            bool absorbed = weaponTarget.TakeWeaponDamage(hit);
            hits++;
            if (absorbed || hits >= maxHits) Hit();
            return;
        }

        // 2) Target lama (IDamageable biasa)
        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(damage)));
            hits++;
            if (hits >= maxHits) Hit();
            return;
        }

        // 3) Musuh Zona 1 / Kendaraan (EnemyHealth): tiap mode sama; Pierce boleh menembus
        EnemyHealth legacy = other.GetComponentInParent<EnemyHealth>();
        if (legacy != null)
        {
            int amount = Mathf.Max(1, Mathf.RoundToInt(damage));
            legacy.TakeDamage(amount);
            DamagePopup.Spawn(new Vector3(other.bounds.center.x, other.bounds.max.y, 0f), amount.ToString(), new Color(0.6f, 0.8f, 0.9f), 18f);
            FxBurst.Spawn(transform.position, WeaponModeInfo.ColorOf(mode), 4, 9f, 0.25f, 0.25f);
            Zone5Audio.Play(Sfx.Hit, transform.position);
            RegisterHit();
            return;
        }

        // Trigger lain (checkpoint, laser, peluru musuh) dilewati
        if (other.isTrigger) return;

        // 4) Benda padat (tanah, dinding, dinding energi)
        Hit();
    }

    // Nama mode untuk AI tim (string: "Pulse" / "Pierce" / "Arc")
    private string ModeName()
    {
        switch (mode)
        {
            case WeaponMode.Pierce: return "Pierce";
            case WeaponMode.Arc: return "Arc";
            default: return "Pulse";
        }
    }

    private void RegisterHit()
    {
        hits++;
        if (hits >= maxHits) Hit();
    }

    // Umpan balik yang sama dengan musuh Zona 5: angka damage, WEAK!, percikan, suara
    private void ShowTeamHit(Collider2D target, float shownDamage, bool weak)
    {
        Vector3 top = new Vector3(target.bounds.center.x, target.bounds.max.y, 0f);
        string number = shownDamage.ToString("0.#", CultureInfo.InvariantCulture);

        if (weak)
        {
            DamagePopup.Spawn(top, "WEAK! " + number, WeaponModeInfo.WeakColor, 26f);
            FxBurst.Spawn(transform.position, WeaponModeInfo.WeakColor, 9, 14f, 0.35f, 0.4f);
            Zone5Audio.Play(Sfx.WeakHit, transform.position);
        }
        else
        {
            DamagePopup.Spawn(top, number, new Color(0.6f, 0.8f, 0.9f), 18f);
            FxBurst.Spawn(transform.position, WeaponModeInfo.ColorOf(mode), 4, 9f, 0.25f, 0.25f);
            Zone5Audio.Play(Sfx.Hit, transform.position);
        }
    }

    private void Hit()
    {
        FxBurst.Spawn(transform.position, WeaponModeInfo.ColorOf(mode), 3, 8f, 0.22f, 0.2f);
        Destroy(gameObject);
    }
}
