using System.Collections;
using System.Globalization;
using UnityEngine;

public enum EnemyAttackStyle
{
    Melee,   // Scout, Guardian: mengejar lalu menyerang jarak dekat
    Ranged   // Wraith: menjaga jarak dan menembak
}

// Satu skrip untuk semua musuh biasa Zona 5. Perbedaan Scout / Guardian / Wraith
// hanya pada data (EnemyData), kecepatan, jangkauan, dan sprite.
[RequireComponent(typeof(Rigidbody2D))]
public class Zone5Enemy : MonoBehaviour, IDamageable, IWeaponDamageable, IAimTarget, IEncounterEnemy
{
    [Header("Data (ScriptableObject proyek)")]
    public EnemyData data;
    public string displayName = "Enemy";
    public EnemyAttackStyle style = EnemyAttackStyle.Melee;

    [Header("Konversi data -> gameplay Zona 5")]
    [Tooltip("HP di EnemyData dibagi angka ini = jumlah tembakan (peluru pemain damage 1)")]
    public float hpDivisor = 20f;
    [Tooltip("Zona lanjutan lebih keras (GDD: HP & damage meningkat bertahap)")]
    public float zoneHpMultiplier = 1.3f;
    public int damageToPlayer = 1;
    [Tooltip("Dipakai jika EnemyData kosong, atau dikalikan dengan cooldown EnemyData")]
    public float attackCooldown = 1f;
    public float cooldownMultiplier = 1f;

    [Header("Gerak")]
    public float moveSpeed = 4f;

    [Header("Serangan")]
    [Tooltip("Jarak tepi-ke-tepi untuk mulai menyerang (Melee)")]
    public float attackReach = 3f;
    public string attackClip = "attack";
    [Tooltip("Frame ke berapa serangan benar-benar mengenai / menembak")]
    public int hitFrame = 2;

    [Header("Khusus Ranged")]
    public float minDistance = 14f;
    public float maxDistance = 24f;
    public EnemyProjectile projectilePrefab;
    [Tooltip("Posisi moncong (lokal, belum terkena skala root)")]
    public Vector2 muzzleOffset = new Vector2(0.12f, 0.28f);
    public float projectileSpeed = 11f;

    [Header("Visual")]
    public SpriteFrameAnimator anim;
    public Sprite hurtFlashSprite;

    public bool IsDead { get; private set; }
    public float Health { get; private set; }
    // Mode senjata yang jadi kelemahan musuh ini (dari EnemyData.weakness)
    public WeaponMode Weakness { get; private set; }

    private enum State { Chase, Attacking }

    private Rigidbody2D rb;
    private Collider2D col;
    private Collider2D playerCol;
    private State state = State.Chase;
    private float maxHealth;
    private float armor;
    private int reward;
    private float cooldown;
    private float nextAttackTime;
    private float desiredVelX;
    private GameObject weaknessMarker;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        if (anim == null) anim = GetComponentInChildren<SpriteFrameAnimator>();
    }

    private void OnEnable()
    {
        WeaponProjectile.Targets.Add(this);
    }

    private void OnDisable()
    {
        WeaponProjectile.Targets.Remove(this);
    }

    private void Start()
    {
        Weakness = data != null ? data.weakness : WeaponMode.Pulse;
        CreateWeaknessMarker();

        float baseHp = data != null ? data.hp : 60f;
        maxHealth = Mathf.Max(1f, baseHp / hpDivisor * zoneHpMultiplier);
        Health = maxHealth;

        armor = data != null ? Mathf.Clamp01(data.armor) : 0f;
        reward = data != null ? data.reward : 10;
        cooldown = ((data != null && data.cooldown > 0f) ? data.cooldown : attackCooldown) * cooldownMultiplier;
        nextAttackTime = Time.time + 0.8f;

        FindPlayer();

        // Musuh tidak menghalangi pemain secara fisik (gaya Metal Slug)
        if (playerCol != null)
        {
            Collider2D[] playerColliders = playerCol.GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < playerColliders.Length; i++)
            {
                Physics2D.IgnoreCollision(col, playerColliders[i], true);
            }
        }
    }

    // Penanda kecil di atas kepala: warnanya = mode senjata yang jadi kelemahan musuh
    private void CreateWeaknessMarker()
    {
        BoxCollider2D box = col as BoxCollider2D;
        float topLocal = box != null ? box.offset.y + box.size.y * 0.5f : 0.5f;

        weaknessMarker = new GameObject("WeaknessMarker");
        weaknessMarker.transform.SetParent(transform, false);
        weaknessMarker.transform.localPosition = new Vector3(0f, topLocal + 0.12f, 0f);
        weaknessMarker.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        weaknessMarker.transform.localScale = new Vector3(0.09f, 0.09f, 1f);

        SpriteRenderer sr = weaknessMarker.AddComponent<SpriteRenderer>();
        sr.sprite = Zone5Util.Square;
        sr.color = WeaponModeInfo.ColorOf(Weakness);
        sr.sortingOrder = 2;
    }

    private void FindPlayer()
    {
        playerCol = Zone5Util.FindPlayerCollider();
    }

    private void Update()
    {
        if (IsDead) return;

        if (playerCol == null)
        {
            FindPlayer();
            desiredVelX = 0f;
            return;
        }

        if (state == State.Attacking)
        {
            desiredVelX = 0f;
            return;
        }

        float dir = Mathf.Sign(playerCol.bounds.center.x - col.bounds.center.x);
        SetFacing(dir);

        if (style == EnemyAttackStyle.Melee)
        {
            float gap = HorizontalGap();

            if (gap <= attackReach && Time.time >= nextAttackTime)
            {
                StartCoroutine(AttackRoutine());
                desiredVelX = 0f;
            }
            else if (gap > attackReach * 0.7f)
            {
                desiredVelX = dir * moveSpeed;
            }
            else
            {
                desiredVelX = 0f;
            }
        }
        else
        {
            float dist = Mathf.Abs(playerCol.bounds.center.x - col.bounds.center.x);

            if (dist < minDistance) desiredVelX = -dir * moveSpeed;      // terlalu dekat: mundur
            else if (dist > maxDistance) desiredVelX = dir * moveSpeed;  // terlalu jauh: maju
            else desiredVelX = 0f;

            if (dist <= maxDistance + 4f && Time.time >= nextAttackTime)
            {
                StartCoroutine(AttackRoutine());
                desiredVelX = 0f;
            }
        }

        if (anim != null)
        {
            anim.Play(Mathf.Abs(desiredVelX) > 0.1f ? "walk" : "idle");
        }
    }

    private void FixedUpdate()
    {
        if (IsDead) return;

        float vx = state == State.Attacking ? 0f : desiredVelX;
        rb.velocity = new Vector2(vx, rb.velocity.y);
    }

    private IEnumerator AttackRoutine()
    {
        state = State.Attacking;

        if (playerCol != null)
        {
            SetFacing(Mathf.Sign(playerCol.bounds.center.x - col.bounds.center.x));
        }

        float fps = 10f;
        float duration = 0.5f;

        if (anim != null && anim.Has(attackClip))
        {
            anim.PlayOnce(attackClip);
            fps = anim.GetFps(attackClip);
            duration = anim.GetDuration(attackClip);
        }

        float hitTime = Mathf.Min(duration, hitFrame / Mathf.Max(0.01f, fps));
        yield return new WaitForSeconds(hitTime);

        if (!IsDead && playerCol != null)
        {
            if (style == EnemyAttackStyle.Melee) MeleeHit();
            else FireProjectile();
        }

        yield return new WaitForSeconds(Mathf.Max(0.05f, duration - hitTime));

        nextAttackTime = Time.time + cooldown;
        state = State.Chase;
    }

    private void MeleeHit()
    {
        // Kena jika pemain masih dalam jangkauan saat frame serangan tiba (ada toleransi kecil)
        bool inRange = HorizontalGap() <= attackReach + 1f;
        bool sameHeight = Mathf.Abs(playerCol.bounds.center.y - col.bounds.center.y)
                          < playerCol.bounds.extents.y + col.bounds.extents.y;

        if (inRange && sameHeight)
        {
            Zone5Util.DamagePlayer(playerCol, damageToPlayer);
        }
    }

    private void FireProjectile()
    {
        if (projectilePrefab == null) return;

        Vector3 origin = transform.TransformPoint(new Vector3(muzzleOffset.x, muzzleOffset.y, 0f));
        Vector2 aim = playerCol.bounds.center;
        Vector2 dir = (aim - (Vector2)origin).normalized;

        EnemyProjectile.Spawn(projectilePrefab, origin, dir, damageToPlayer, projectileSpeed);
        Zone5Audio.Play(Sfx.EnemyShot, origin);
    }

    private float HorizontalGap()
    {
        Bounds a = col.bounds;
        Bounds b = playerCol.bounds;
        return Mathf.Abs(b.center.x - a.center.x) - a.extents.x - b.extents.x;
    }

    private void SetFacing(float dir)
    {
        if (Mathf.Abs(dir) < 0.01f) return;

        Vector3 s = transform.localScale;
        if (Mathf.Sign(s.x) == Mathf.Sign(dir)) return;

        s.x = Mathf.Abs(s.x) * Mathf.Sign(dir);
        transform.localScale = s;
    }

    // ---------------------------------------------------------------- Damage

    // IAimTarget: dipakai peluru Arc yang mengejar musuh
    public Vector3 AimPoint
    {
        get { return col != null ? col.bounds.center : transform.position; }
    }

    public bool IsAlive
    {
        get { return this != null && !IsDead && isActiveAndEnabled; }
    }

    // Tembakan lama (Bullet.cs): damage netral, tanpa efek kelemahan
    public void TakeDamage(int damage)
    {
        WeaponHit hit = new WeaponHit();
        hit.damage = damage;
        hit.mode = WeaponMode.Pulse;
        hit.neutral = true;
        hit.point = AimPoint;
        TakeWeaponDamage(hit);
    }

    // Tembakan mode senjata (WeaponProjectile). Mengembalikan false: tembakan boleh menembus.
    public bool TakeWeaponDamage(WeaponHit hit)
    {
        if (IsDead || hit.damage <= 0f) return false;

        bool weak = !hit.neutral && hit.mode == Weakness;
        float dealt = WeaponModeInfo.ComputeEnemyDamage(hit.damage, armor, hit.armorPenetration, weak);
        Health -= dealt;

        Vector3 top = col.bounds.center + new Vector3(0f, col.bounds.extents.y, 0f);
        string number = dealt.ToString("0.#", CultureInfo.InvariantCulture);
        Color modeColor = hit.neutral ? Color.white : WeaponModeInfo.ColorOf(hit.mode);

        if (weak)
        {
            // Weakness Feedback (GDD): teks WEAK!, percikan oranye, suara khusus
            DamagePopup.Spawn(top, "WEAK! " + number, WeaponModeInfo.WeakColor, 26f);
            FxBurst.Spawn(hit.point, WeaponModeInfo.WeakColor, 9, 14f, 0.35f, 0.4f);
            Zone5Audio.Play(Sfx.WeakHit, transform.position);
        }
        else
        {
            // Armor yang masih efektif membuat angka berwarna abu-biru (damage teredam)
            float effectiveArmor = armor * (1f - hit.armorPenetration);
            Color popupColor = effectiveArmor >= 0.3f ? new Color(0.6f, 0.8f, 0.9f) : Color.Lerp(modeColor, Color.white, 0.5f);
            DamagePopup.Spawn(top, number, popupColor);
            FxBurst.Spawn(hit.point, modeColor, 4, 9f, 0.25f, 0.25f);
            Zone5Audio.Play(Sfx.Hit, transform.position);
        }

        if (anim != null && hurtFlashSprite != null)
        {
            anim.Flash(hurtFlashSprite, 0.08f);
        }

        if (Health <= 0f) Die();
        return false;
    }

    private void Die()
    {
        IsDead = true;
        StopAllCoroutines();

        Vector3 center = col.bounds.center;
        Vector3 top = center + new Vector3(0f, col.bounds.extents.y, 0f);

        rb.velocity = Vector2.zero;
        rb.simulated = false;

        PlayerProgress.AddFragments(reward);
        DamagePopup.Spawn(top, "+" + reward + " EF", new Color(0.17f, 0.85f, 0.76f), 16f);

        Zone5Audio.Play(Sfx.EnemyDeath, transform.position);
        FxBurst.Spawn(center, WeaponModeInfo.ColorOf(Weakness), 14, 16f, 0.5f, 0.55f);

        if (weaknessMarker != null) weaknessMarker.SetActive(false);

        float lifetime = 0.5f;
        if (anim != null && anim.Has("death"))
        {
            anim.PlayOnce("death", null, true);
            lifetime = anim.GetDuration("death") + 1f;
        }

        Destroy(gameObject, lifetime);
    }
}
