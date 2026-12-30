using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class WraithProjectile : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 12f;
    public float lifeTime = 4f;

    [Header("Damage")]
    public int fallbackDamage = 2;
    public bool usePercentMaxHP = true;
    [Range(0.05f, 1f)] public float damagePercentOfPlayerHP = 0.35f;

    [Header("Visual (Opsional)")]
    public SpriteRenderer spriteRenderer;
    public Color projectileColor = new Color(1f, 0.57f, 0.30f, 1f); // #FF914D

    private Rigidbody2D rb;
    private Vector2 moveDir = Vector2.left;
    private bool initialized = false;
    private bool hasHit = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            spriteRenderer.color = projectileColor;
    }

    void Start()
    {
        if (!initialized)
            SetDirection(transform.right);

        Destroy(gameObject, lifeTime);
    }

    public void SetDirection(Vector2 dir)
    {
        moveDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.left;
        initialized = true;

        float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        if (rb != null)
            rb.velocity = moveDir * speed;
    }

    public void SetDamage(int amount)
    {
        fallbackDamage = Mathf.Max(1, amount);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit || other == null) return;
        if (other.GetComponentInParent<WraithAI>() != null) return;
        if (other.GetComponentInParent<WraithProjectile>() != null) return;

        PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
        if (playerHealth == null) playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth == null) playerHealth = other.GetComponentInChildren<PlayerHealth>();

        if (playerHealth != null)
        {
            hasHit = true;
            int dmg = ComputeDamage(playerHealth);
            playerHealth.TakeDamage(dmg);
            Debug.Log($"[WraithProjectile] Hit {playerHealth.gameObject.name} dmg={dmg}");
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger)
        {
            hasHit = true;
            Destroy(gameObject);
        }
    }

    int ComputeDamage(PlayerHealth playerHealth)
    {
        if (!usePercentMaxHP || playerHealth == null)
            return Mathf.Max(1, fallbackDamage);

        var field = playerHealth.GetType().GetField(
            "maxHealth",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic
        );

        if (field != null && field.FieldType == typeof(int))
        {
            int maxHp = (int)field.GetValue(playerHealth);
            return Mathf.Max(1, Mathf.CeilToInt(maxHp * damagePercentOfPlayerHP));
        }

        if (field != null && field.FieldType == typeof(float))
        {
            float maxHp = (float)field.GetValue(playerHealth);
            return Mathf.Max(1, Mathf.CeilToInt(maxHp * damagePercentOfPlayerHP));
        }

        return Mathf.Max(1, fallbackDamage);
    }
}