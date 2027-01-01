using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("Movement & Lifetime")]
    [SerializeField] private float speed = 15f;
    [SerializeField] private float lifeTime = 2f;

    [Header("Damage & Mode")]
    [SerializeField] private int damage = 1;
    [SerializeField] private string weaponMode = "Armor";
    [Tooltip("Pengali damage khusus saat mengenai GuardianAI (misal 15 jika maxHP Guardian 150).")]
    [SerializeField] private float guardianDamageScale = 15f;
    [Tooltip("Pengali damage khusus saat mengenai WraithAI.")]
    [SerializeField] private float wraithDamageScale = 1f;

    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        if (rb != null)
            rb.velocity = transform.right * speed;

        Destroy(gameObject, lifeTime);
    }

    public void SetWeaponMode(string mode)
    {
        if (!string.IsNullOrEmpty(mode))
            weaponMode = mode;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") || collision.GetComponentInParent<PlayerHealth>() != null)
            return;

        GuardianAI guardian = collision.GetComponentInParent<GuardianAI>();
        if (guardian != null)
        {
            float finalDamage = damage * guardianDamageScale;
            guardian.TakeDamage(finalDamage, weaponMode);
            Destroy(gameObject);
            return;
        }

        WraithAI wraith = collision.GetComponentInParent<WraithAI>();
        if (wraith != null)
        {
            float finalDamage = damage * wraithDamageScale;
            string mode = weaponMode.Equals("Armor", System.StringComparison.OrdinalIgnoreCase)
                ? "Pulse"
                : weaponMode;
            wraith.TakeDamage(finalDamage, mode);
            Destroy(gameObject);
            return;
        }

        // [Zona 5] Bagian bos Zona 5 (dan objek lain) yang memakai IDamageable
        IDamageable damageable = collision.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        EnemyHealth enemy = collision.GetComponentInParent<EnemyHealth>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
        }

        Destroy(gameObject);
    }
}