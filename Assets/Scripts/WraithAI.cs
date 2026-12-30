using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Rigidbody2D))]
public class WraithAI : MonoBehaviour
{
    [Header("Stats (Sesuai GDD Zona 3)")]
    public float maxHP = 5f;
    public float currentHP;
    public float weaknessMultiplier = 1.5f; // Arc
    [Range(0.05f, 1f)] public float resistMultiplier = 0.4f;
    public bool specialBoostsResist = true;

    [Header("Facing (Paksa di LateUpdate)")]
    public bool invertFacing = true;
    public bool lockFacingDuringAttack = false;
    public bool mirrorFirePointX = true;

    [Header("Detection & Chase / Perch")]
    public Transform player;
    public float detectRange = 30f;
    public float loseRange = 36f;
    public float attackRange = 22f;
    public float verticalAttackTolerance = 14f;
    public bool chasePlayer = true;
    public float chaseSpeed = 4.2f;
    public float followStopDistance = 4.5f;
    public float repositionSpeed = 3f;
    public float repositionOffsetX = 3.5f;
    public float repositionInterval = 3.2f;
    public float hoverAmplitude = 0.25f;
    public float hoverFrequency = 2.2f;

    [Header("Ranged Attack (Attack1-4)")]
    public bool sequentialCombo = true;
    public float attackDuration = 0.7f;
    public float comboGap = 0.25f;
    public float cycleCooldown = 1.4f;
    [Range(1, 4)] public int attacksPerCycle = 4;
    public float shotNormalizedPoint = 0.45f;
    public WraithProjectile projectilePrefab;
    public Transform firePoint;
    public float aimHeightOffset = 0.6f;
    public float projectileSpeed = 12f;
    public int projectileDamage = 1;
    public bool useAnimatorTrigger = true;
    public bool forcePlayAttackState = false;

    [Header("Defense / Hurt / Death Reaction")]
    public float flashDuration = 0.2f;
    public Color arcWeaknessFlashColor = new Color(0.17f, 0.85f, 0.77f, 1f);
    public Color resistFlashColor = new Color(0.45f, 0.55f, 0.65f, 1f);
    public SpriteRenderer spriteRenderer;
    public GameObject echoFragmentPrefab;
    public int echoFragmentCount = 6;
    public float destroyAfterDeathDelay = 1.4f;

    [Header("Fallback Bullet Detection")]
    public bool acceptGenericBulletTag = true;
    public string arcBulletTag = "ArcBullet";
    public string bulletTag = "Bullet";
    public string pierceBulletTag = "PierceBullet";
    public float fallbackBulletDamage = 1f;

    [Header("Debug")]
    public bool logCombatEvents = true;

    private Animator anim;
    private Rigidbody2D rb;
    private Collider2D col;
    private Color originalColor;
    private float flashTimer = 0f;

    private Vector3 anchorPos;
    private float targetX;
    private float nextRepositionTime = 0f;
    private float baseAbsScaleX = 1f;
    private float baseFirePointAbsX = 0f;

    private bool isActivated = false;
    private bool isAttacking = false;
    private bool firedThisSwing = false;
    private float attackTimer = 0f;
    private float nextAttackTime = 0f;
    private int comboStepInCycle = 0;
    private int currentAttackIndex = 0;

    private bool isSpecialTriggered = false;
    private bool isDead = false;

    void Awake()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        rb.gravityScale = 0f;
        rb.constraints |= RigidbodyConstraints2D.FreezeRotation;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;

        baseAbsScaleX = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.x));
        if (firePoint != null) baseFirePointAbsX = Mathf.Abs(firePoint.localPosition.x);
    }

    void Start()
    {
        anchorPos = transform.position;
        targetX = anchorPos.x;
        currentHP = Mathf.Max(1f, maxHP);

        if (player == null)
        {
            GameObject p = GameObject.Find("Kaeleen");
            if (p != null) player = p.transform;
        }
    }

    void Update()
    {
        if (isDead) return;

        UpdateFlash();

        if (player == null)
        {
            SetVelocity(Vector2.zero);
            anim.SetFloat("Speed", 0f);
            return;
        }

        float dist = Vector2.Distance(transform.position, player.position);
        if (!isActivated && dist <= detectRange)
        {
            isActivated = true;
            nextRepositionTime = Time.time + 1.2f;
            if (logCombatEvents)
                Debug.Log($"[Wraith] Activated near Kaeleen at {name}");
        }
        else if (isActivated && dist > loseRange)
        {
            isActivated = false;
            isAttacking = false;
            SetVelocity(Vector2.zero);
            anim.SetFloat("Speed", 0f);
            return;
        }

        if (!isActivated)
        {
            SetVelocity(Vector2.zero);
            anim.SetFloat("Speed", 0f);
            return;
        }

        if (isAttacking)
        {
            SetVelocity(Vector2.zero);
            anim.SetFloat("Speed", 0f);

            attackTimer -= Time.deltaTime;
            float elapsed = 1f - Mathf.Clamp01(attackTimer / Mathf.Max(0.01f, attackDuration));

            if (!firedThisSwing && elapsed >= shotNormalizedPoint)
            {
                firedThisSwing = true;
                FireProjectile();
            }

            if (attackTimer <= 0f)
            {
                isAttacking = false;
                comboStepInCycle++;

                int clamped = Mathf.Clamp(attacksPerCycle, 1, 4);
                if (comboStepInCycle < clamped)
                    nextAttackTime = Time.time + comboGap;
                else
                {
                    comboStepInCycle = 0;
                    nextAttackTime = Time.time + cycleCooldown;
                }
            }
            return;
        }

        HandleMovement();

        if (IsPlayerInAttackRange() && Time.time >= nextAttackTime)
        {
            ExecuteNextAttack();
        }
    }

    void LateUpdate()
    {
        if (isDead || player == null) return;
        if (!isActivated && !isAttacking) return;
        if (isAttacking && lockFacingDuringAttack) return;

        ApplyFacing(player.position.x - transform.position.x);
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

        if (firePoint != null && mirrorFirePointX)
        {
            float signToPlayer = deltaX >= 0f ? 1f : -1f;
            float parentSign = Mathf.Sign(transform.localScale.x);
            Vector3 fp = firePoint.localPosition;
            fp.x = baseFirePointAbsX * signToPlayer * parentSign;
            firePoint.localPosition = fp;
        }
    }

    void HandleMovement()
    {
        float hoverVy = Mathf.Cos(Time.time * hoverFrequency) * hoverAmplitude;
        float dxToPlayer = player.position.x - transform.position.x;
        float absDx = Mathf.Abs(dxToPlayer);

        if (chasePlayer)
        {
            if (absDx > followStopDistance)
            {
                float vx = Mathf.Sign(dxToPlayer) * chaseSpeed;
                SetVelocity(new Vector2(vx, hoverVy));
                anim.SetFloat("Speed", chaseSpeed);
            }
            else
            {
                SetVelocity(new Vector2(0f, hoverVy));
                anim.SetFloat("Speed", 0f);
            }
            return;
        }

        if (Time.time >= nextRepositionTime)
        {
            nextRepositionTime = Time.time + repositionInterval;
            float dir = (targetX >= anchorPos.x) ? -1f : 1f;
            if (Random.value < 0.35f) dir *= -1f;
            targetX = anchorPos.x + dir * repositionOffsetX;
        }

        float dx = targetX - transform.position.x;
        if (Mathf.Abs(dx) > 0.15f)
        {
            float vx = Mathf.Sign(dx) * repositionSpeed;
            SetVelocity(new Vector2(vx, hoverVy));
            anim.SetFloat("Speed", repositionSpeed);
        }
        else
        {
            SetVelocity(new Vector2(0f, hoverVy));
            anim.SetFloat("Speed", 0f);
        }
    }

    void ExecuteNextAttack()
    {
        int clamped = Mathf.Clamp(attacksPerCycle, 1, 4);

        if (sequentialCombo)
            currentAttackIndex = (currentAttackIndex % 4) + 1;
        else
            currentAttackIndex = Random.Range(1, 5);

        isAttacking = true;
        firedThisSwing = false;
        attackTimer = Mathf.Max(0.15f, attackDuration);

        anim.SetInteger("AttackIndex", currentAttackIndex);

        if (forcePlayAttackState)
        {
            string stateName = "Attack" + currentAttackIndex;
            if (anim.HasState(0, Animator.StringToHash(stateName)))
                anim.Play(stateName, 0, 0f);
        }
        else if (useAnimatorTrigger)
        {
            anim.ResetTrigger("Attack");
            anim.SetTrigger("Attack");
        }

        if (logCombatEvents)
            Debug.Log($"[Wraith] {name} Attack{currentAttackIndex} (step {comboStepInCycle + 1}/{clamped})");
    }

    void FireProjectile()
    {
        if (projectilePrefab == null || player == null) return;

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        Vector2 targetCenter = player.position + Vector3.up * aimHeightOffset;
        Vector2 dir = (targetCenter - (Vector2)spawnPos).normalized;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        WraithProjectile proj = Instantiate(projectilePrefab, spawnPos, Quaternion.Euler(0f, 0f, angle));
        proj.speed = projectileSpeed;
        proj.SetDamage(projectileDamage);
        proj.SetDirection(dir);
    }

    bool IsPlayerInAttackRange()
    {
        if (player == null) return false;
        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        return dx <= attackRange && dy <= verticalAttackTolerance;
    }

    void SetVelocity(Vector2 v)
    {
        if (rb != null) rb.velocity = v;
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

        isActivated = true;
        bool isArc = !string.IsNullOrEmpty(weaponMode) &&
                     weaponMode.Equals("Arc", System.StringComparison.OrdinalIgnoreCase);

        float finalDamage = isArc
            ? baseDamage * weaknessMultiplier
            : baseDamage * resistMultiplier;

        if (isArc)
        {
            anim.ResetTrigger("Hurt");
            anim.SetTrigger("Hurt");
            TriggerFlash(arcWeaknessFlashColor, flashDuration);
        }
        else
        {
            TriggerFlash(resistFlashColor, flashDuration);
        }

        currentHP = Mathf.Max(0f, currentHP - finalDamage);

        if (logCombatEvents)
            Debug.Log($"[Wraith] {name} hit mode={(isArc ? "Arc WEAK" : "Resist")} dmg={finalDamage:F2} HP={currentHP:F2}/{maxHP}");

        if (!isSpecialTriggered && currentHP > 0f && currentHP <= maxHP * 0.5f)
        {
            isSpecialTriggered = true;
            if (specialBoostsResist) resistMultiplier *= 0.65f;
            anim.ResetTrigger("Special");
            anim.SetTrigger("Special");
        }

        if (currentHP <= 0f) Die();
    }

    public void TakeDamage(float amount) => TakeDamage(amount, "Pulse");
    public void TakeDamage(int amount) => TakeDamage(amount, "Pulse");

    void TriggerFlash(Color color, float duration)
    {
        if (spriteRenderer == null) return;
        spriteRenderer.color = color;
        flashTimer = duration;
    }

    void OnTriggerEnter2D(Collider2D other) => HandleBulletHit(other.gameObject);
    void OnCollisionEnter2D(Collision2D collision) => HandleBulletHit(collision.gameObject);

    void HandleBulletHit(GameObject other)
    {
        if (isDead || !acceptGenericBulletTag || other == null) return;
        if (player != null && (other.transform == player || other.transform.IsChildOf(player)))
            return;

        if (!string.IsNullOrEmpty(arcBulletTag) && SafeCompareTag(other, arcBulletTag))
        {
            TakeDamage(fallbackBulletDamage, "Arc");
            Destroy(other);
        }
        else if (!string.IsNullOrEmpty(pierceBulletTag) && SafeCompareTag(other, pierceBulletTag))
        {
            TakeDamage(fallbackBulletDamage, "Arc");
        }
        else if (!string.IsNullOrEmpty(bulletTag) && SafeCompareTag(other, bulletTag))
        {
            TakeDamage(fallbackBulletDamage, "Pulse");
            Destroy(other);
        }
    }

    bool SafeCompareTag(GameObject obj, string tagName)
    {
        try { return obj.CompareTag(tagName); }
        catch (UnityException) { return false; }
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
        SetVelocity(Vector2.zero);
        rb.bodyType = RigidbodyType2D.Kinematic;

        if (echoFragmentPrefab != null)
        {
            for (int i = 0; i < echoFragmentCount; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.1f, 0.8f), 0f);
                Instantiate(echoFragmentPrefab, transform.position + offset, Quaternion.identity);
            }
        }

        gameObject.SendMessage("OnEnemyDied", this, SendMessageOptions.DontRequireReceiver);
        Destroy(gameObject, destroyAfterDeathDelay);
    }
}