using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Rigidbody2D))]
public class GuardianAI : MonoBehaviour
{
    [Header("Stats (Sesuai GDD)")]
    public float maxHP = 150f;
    public float currentHP;
    [Range(0.05f, 1f)] public float armorMultiplier = 0.4f;
    public float weaknessMultiplier = 1.5f;
    public bool specialBoostsArmor = true;

    [Header("Facing (Paksa di LateUpdate)")]
    [Tooltip("Centang jika Guardian membelakangi Kaeleen (kiri/kanan).")]
    public bool invertFacing = true;
    public bool lockFacingDuringAttack = true;

    [Header("Patrol & Detection")]
    public Transform player;
    public bool alwaysEngageIfPlayerFound = true;
    public bool enablePatrol = true;
    public float patrolSpeed = 2.5f;
    public float patrolDistance = 5f;
    public float chaseSpeed = 2.5f;
    public float detectRange = 30f;
    public float loseRange = 35f;
    public float attackRange = 6.5f;
    public float verticalAttackTolerance = 6f;

    [Header("Attack (Terus-Menerus & Mematikan)")]
    public bool sequentialCombo = true;
    public float attackDuration = 0.65f;
    public float comboGap = 0.15f;
    public float cycleCooldown = 0.65f;
    [Range(1, 4)] public int attacksPerCycle = 4;
    public float attackDamage = 25f;
    [Tooltip("Jika aktif, damage ke Kaeleen dihitung dari % maxHealth (0.25 = 25% per serangan).")]
    public bool usePercentMaxHP = true;
    [Range(0.05f, 1f)] public float damagePercentOfPlayerHP = 0.25f;
    [Tooltip("Aktifkan agar damage ke Kaeleen keluar otomatis di tengah ayunan (tanpa bergantung Animation Event).")]
    public bool autoDealMeleeDamage = true;
    [Range(0.1f, 0.9f)] public float hitNormalizedPoint = 0.45f;
    public bool useAnimatorTrigger = true;
    [Tooltip("Jika true, animasi Attack dipaksa masuk ulang ke state Attack1-4 bila trigger sempat ketelan.")]
    public bool forcePlayAttackState = true;
    [Tooltip("Terus lanjutkan siklus serangan selama Kaeleen masih di dalam attackRange.")]
    public bool keepAttackingInRange = true;

    [Header("Defense / Hurt / Death Reaction")]
    public float specialCooldown = 2.5f;
    public bool triggerSpecialOnArmorHit = true;
    public float guardFlashDuration = 0.25f;
    public Color guardFlashColor = new Color(0.2f, 0.85f, 1f, 1f);
    public Color pierceFlashColor = new Color(1f, 0.55f, 0.2f, 1f);
    public SpriteRenderer spriteRenderer;
    public GameObject echoFragmentPrefab;
    public int echoFragmentCount = 12;
    public float destroyAfterDeathDelay = 1.8f;

    [Header("Fallback Bullet Detection")]
    public bool acceptGenericBulletTag = true;
    public string bulletTag = "Bullet";
    public string pierceTag = "PierceBullet";
    public float fallbackBulletDamage = 15f;

    [Header("Debug")]
    public bool logCombatEvents = true;

    private Animator anim;
    private Rigidbody2D rb;
    private Collider2D col;
    private Color originalColor;
    private float flashTimer = 0f;
    private float nextDiagLogTime = 0f;

    private Vector3 startPos;
    private float baseAbsScaleX = 1f;
    private int patrolDir = 1;

    private bool isAttacking = false;
    private bool dealtDamageThisSwing = false;
    private float attackTimer = 0f;
    private float nextAttackTime = 0f;
    private int comboStepInCycle = 0;
    private int currentAttackIndex = 0;

    private float nextSpecialTime = 0f;
    private bool isSpecialTriggered = false;
    private bool isDead = false;
    private bool isChasing = false;

    void Awake()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;

        baseAbsScaleX = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.x));
    }

    void Start()
    {
        startPos = transform.position;
        currentHP = maxHP;
        ResolvePlayerReference();
        nextAttackTime = Time.time;
    }

    void ResolvePlayerReference()
    {
        if (player != null) return;

        GameObject p = GameObject.Find("Kaeleen");
        if (p != null)
        {
            player = p.transform;
            return;
        }

        p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            return;
        }

        PlayerHealth ph = FindObjectOfType<PlayerHealth>();
        if (ph != null)
        {
            player = ph.transform;
        }
    }

    void Update()
    {
        if (isDead) return;

        if (Input.GetKeyDown(KeyCode.H)) TriggerDefenseSpecial(forceArmorBoost: false);
        if (Input.GetKeyDown(KeyCode.K)) Die();

        UpdateFlash();

        if (player == null)
        {
            ResolvePlayerReference();
            if (player == null)
            {
                if (logCombatEvents && Time.time >= nextDiagLogTime)
                {
                    nextDiagLogTime = Time.time + 1.5f;
                    Debug.LogWarning("[Guardian] Player (Kaeleen) belum ditemukan; patroli saja.");
                }
                DoPatrol();
                return;
            }
        }

        float distX = Mathf.Abs(player.position.x - transform.position.x);
        float dist = Vector2.Distance(transform.position, player.position);

        if (alwaysEngageIfPlayerFound)
        {
            isChasing = true;
        }
        else
        {
            if (dist < detectRange) isChasing = true;
            else if (dist > loseRange) isChasing = false;
        }

        if (isAttacking)
        {
            SetHorizontalVelocity(0f);
            anim.SetFloat("Speed", 0f);

            attackTimer -= Time.deltaTime;
            float elapsedRatio = 1f - Mathf.Clamp01(attackTimer / Mathf.Max(0.01f, attackDuration));

            if (autoDealMeleeDamage && !dealtDamageThisSwing && elapsedRatio >= hitNormalizedPoint)
            {
                dealtDamageThisSwing = true;
                DealMeleeDamageToPlayer();
            }

            if (attackTimer <= 0f)
            {
                isAttacking = false;
                comboStepInCycle++;

                int clampedCycle = Mathf.Clamp(attacksPerCycle, 1, 4);
                if (comboStepInCycle < clampedCycle)
                {
                    nextAttackTime = Time.time + Mathf.Max(0.02f, comboGap);
                }
                else
                {
                    comboStepInCycle = 0;
                    nextAttackTime = Time.time + (keepAttackingInRange && IsPlayerInAttackRange()
                        ? Mathf.Min(cycleCooldown, Mathf.Max(0.05f, comboGap))
                        : cycleCooldown);
                }
            }
            return;
        }

        if (IsPlayerInAttackRange())
        {
            SetHorizontalVelocity(0f);
            anim.SetFloat("Speed", 0f);

            if (Time.time >= nextAttackTime)
            {
                ExecuteNextAttack();
            }
        }
        else if (isChasing || distX <= loseRange)
        {
            comboStepInCycle = 0;
            float dir = Mathf.Sign(player.position.x - transform.position.x);
            SetHorizontalVelocity(dir * chaseSpeed);
            anim.SetFloat("Speed", chaseSpeed);

            if (logCombatEvents && Time.time >= nextDiagLogTime)
            {
                nextDiagLogTime = Time.time + 1.5f;
                Debug.Log($"[Guardian] Mengejar Kaeleen | distX={distX:F2}, distY={Mathf.Abs(player.position.y - transform.position.y):F2}, attackRange={attackRange}");
            }
        }
        else
        {
            comboStepInCycle = 0;
            DoPatrol();
        }
    }

    void LateUpdate()
    {
        if (isDead) return;

        if (player != null && (isChasing || IsPlayerInAttackRange() || (isAttacking && lockFacingDuringAttack)))
        {
            ApplyFacing(player.position.x - transform.position.x);
        }
        else if (player == null || (!isChasing && !IsPlayerInAttackRange()))
        {
            ApplyFacing(patrolDir);
        }
    }

    void ApplyFacing(float deltaX)
    {
        if (Mathf.Abs(deltaX) < 0.05f) return;

        bool faceRight = deltaX > 0f;
        if (invertFacing) faceRight = !faceRight;

        if (spriteRenderer != null) spriteRenderer.flipX = false;

        Vector3 s = transform.localScale;
        s.x = (faceRight ? 1f : -1f) * baseAbsScaleX;
        s.y = Mathf.Abs(s.y);
        transform.localScale = s;
    }

    void ExecuteNextAttack()
    {
        int clampedCycle = Mathf.Clamp(attacksPerCycle, 1, 4);

        if (sequentialCombo)
        {
            currentAttackIndex = (currentAttackIndex % 4) + 1;
        }
        else
        {
            int next = Random.Range(1, 5);
            currentAttackIndex = (next == currentAttackIndex) ? (next % 4) + 1 : next;
        }

        isAttacking = true;
        dealtDamageThisSwing = false;
        attackTimer = Mathf.Max(0.1f, attackDuration);

        anim.SetInteger("AttackIndex", currentAttackIndex);

        bool playedDirectState = false;
        if (forcePlayAttackState)
        {
            string stateName = "Attack" + currentAttackIndex;
            if (anim.HasState(0, Animator.StringToHash(stateName)))
            {
                anim.Play(stateName, 0, 0f);
                playedDirectState = true;
            }
        }

        if (!playedDirectState && useAnimatorTrigger)
        {
            anim.ResetTrigger("Attack");
            anim.SetTrigger("Attack");
        }

        if (logCombatEvents)
            Debug.Log($"[Guardian] Attack{currentAttackIndex} (step {comboStepInCycle + 1}/{clampedCycle}) -> Kaeleen");
    }

    bool IsPlayerInAttackRange()
    {
        if (player == null) return false;
        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        return dx <= attackRange && dy <= verticalAttackTolerance;
    }

    void DoPatrol()
    {
        if (!enablePatrol)
        {
            SetHorizontalVelocity(0f);
            anim.SetFloat("Speed", 0f);
            return;
        }

        float offset = transform.position.x - startPos.x;
        if (offset >= patrolDistance) patrolDir = -1;
        else if (offset <= -patrolDistance) patrolDir = 1;

        SetHorizontalVelocity(patrolDir * patrolSpeed);
        anim.SetFloat("Speed", patrolSpeed);
    }

    void SetHorizontalVelocity(float vx)
    {
        rb.velocity = new Vector2(vx, rb.velocity.y);
    }

    void UpdateFlash()
    {
        if (flashTimer <= 0f) return;
        flashTimer -= Time.deltaTime;
        if (flashTimer <= 0f && spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    public void TakeDamage(float baseDamage, string weaponMode)
    {
        if (isDead) return;

        isChasing = true;
        if (!isAttacking)
            nextAttackTime = Mathf.Min(nextAttackTime, Time.time + 0.1f);

        bool isPierce = !string.IsNullOrEmpty(weaponMode) &&
                        weaponMode.Equals("Pierce", System.StringComparison.OrdinalIgnoreCase);

        float finalDamage = baseDamage;
        if (isPierce)
        {
            finalDamage *= weaknessMultiplier;
            anim.ResetTrigger("Hurt");
            anim.SetTrigger("Hurt");
            TriggerFlash(pierceFlashColor, guardFlashDuration);
        }
        else
        {
            finalDamage *= armorMultiplier;
            TriggerFlash(guardFlashColor, guardFlashDuration);
            if (triggerSpecialOnArmorHit && Time.time >= nextSpecialTime)
                TriggerDefenseSpecial(forceArmorBoost: false);
        }

        float predictedHP = Mathf.Max(0f, currentHP - finalDamage);
        if (logCombatEvents)
            Debug.Log($"[Guardian] Hit mode={(isPierce ? "Pierce" : "Armor")} dmg={finalDamage:F1} HP={predictedHP:F1}/{maxHP}");

        ApplyFinalDamage(finalDamage);
    }

    public void TakeDamage(float amount) => TakeDamage(amount, "Armor");
    public void TakeDamage(int amount) => TakeDamage(amount, "Armor");

    void TriggerDefenseSpecial(bool forceArmorBoost)
    {
        nextSpecialTime = Time.time + specialCooldown;
        if (forceArmorBoost && specialBoostsArmor) armorMultiplier *= 0.65f;
        anim.ResetTrigger("Special");
        anim.SetTrigger("Special");
    }

    void ApplyFinalDamage(float finalDamage)
    {
        if (isDead) return;
        currentHP = Mathf.Max(0f, currentHP - Mathf.Max(0f, finalDamage));

        if (!isSpecialTriggered && currentHP > 0f && currentHP <= maxHP * 0.5f)
        {
            isSpecialTriggered = true;
            TriggerDefenseSpecial(forceArmorBoost: true);
        }

        if (currentHP <= 0f) Die();
    }

    void TriggerFlash(Color color, float duration)
    {
        if (spriteRenderer == null) return;
        spriteRenderer.color = color;
        flashTimer = duration;
    }

    public void DealMeleeDamageToPlayer()
    {
        if (isDead || player == null || !IsPlayerInAttackRange()) return;

        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
        if (playerHealth == null) playerHealth = player.GetComponentInParent<PlayerHealth>();
        if (playerHealth == null) playerHealth = player.GetComponentInChildren<PlayerHealth>();

        float dmgToApply = attackDamage;
        if (usePercentMaxHP && playerHealth != null)
        {
            var maxHpField = playerHealth.GetType().GetField(
                "maxHealth",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic
            );

            if (maxHpField != null && maxHpField.FieldType == typeof(int))
            {
                int maxHpInt = (int)maxHpField.GetValue(playerHealth);
                dmgToApply = Mathf.Max(1f, maxHpInt * damagePercentOfPlayerHP);
            }
            else if (maxHpField != null && maxHpField.FieldType == typeof(float))
            {
                float maxHpFloat = (float)maxHpField.GetValue(playerHealth);
                dmgToApply = Mathf.Max(1f, maxHpFloat * damagePercentOfPlayerHP);
            }
        }

        int finalIntDamage = Mathf.Max(1, Mathf.RoundToInt(dmgToApply));

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(finalIntDamage);
            if (logCombatEvents)
                Debug.Log($"[Guardian] Dealt {finalIntDamage} damage to {playerHealth.gameObject.name}");
        }
        else
        {
            player.SendMessage("TakeDamage", finalIntDamage, SendMessageOptions.DontRequireReceiver);
            if (logCombatEvents)
                Debug.LogWarning($"[Guardian] PlayerHealth not found on {player.name}; sent TakeDamage({finalIntDamage})");
        }
    }

    void OnTriggerEnter2D(Collider2D other) => HandleBulletHit(other.gameObject);
    void OnCollisionEnter2D(Collision2D collision) => HandleBulletHit(collision.gameObject);

    void HandleBulletHit(GameObject other)
    {
        if (isDead || !acceptGenericBulletTag || other == null) return;
        if (player != null && (other.transform == player || other.transform.IsChildOf(player)))
            return;

        Bullet bullet = other.GetComponentInParent<Bullet>();
        if (bullet != null) return;

        if (!string.IsNullOrEmpty(pierceTag) && SafeCompareTag(other, pierceTag))
        {
            TakeDamage(fallbackBulletDamage, "Pierce");
            Destroy(other);
        }
        else if (!string.IsNullOrEmpty(bulletTag) && SafeCompareTag(other, bulletTag))
        {
            TakeDamage(fallbackBulletDamage, "Armor");
            Destroy(other);
        }
    }

    bool SafeCompareTag(GameObject obj, string tagName)
    {
        try
        {
            return obj.CompareTag(tagName);
        }
        catch (UnityException)
        {
            return false;
        }
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        isAttacking = false;
        attackTimer = 0f;
        comboStepInCycle = 0;

        anim.ResetTrigger("Attack");
        anim.ResetTrigger("Hurt");
        anim.ResetTrigger("Special");
        anim.SetFloat("Speed", 0f);
        anim.SetTrigger("Death");

        if (col != null) col.enabled = false;
        rb.velocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        if (echoFragmentPrefab != null)
        {
            for (int i = 0; i < echoFragmentCount; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.2f, 1.0f), 0f);
                Instantiate(echoFragmentPrefab, transform.position + offset, Quaternion.identity);
            }
        }

        Destroy(gameObject, destroyAfterDeathDelay);
    }
}