using UnityEngine;

// Peluru / gelombang energi milik musuh dan bos. Bergerak lurus dan melukai pemain.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("Pengaturan")]
    public int damage = 1;
    public float speed = 11f;
    public float lifeTime = 5f;
    [Tooltip("Hancur saat menyentuh tanah (matikan untuk gelombang yang menyusuri tanah)")]
    public bool destroyOnGround = true;
    public bool rotateToDirection = true;
    [Tooltip("Pakai sprite kotak buatan kode (untuk gelombang energi)")]
    public bool useSquareSprite = false;

    private Rigidbody2D rb;
    private Vector2 direction = Vector2.left;
    private int groundLayer;

    public static EnemyProjectile Spawn(EnemyProjectile prefab, Vector3 position, Vector2 direction, int damage, float speed)
    {
        if (prefab == null) return null;

        EnemyProjectile p = Instantiate(prefab, position, Quaternion.identity);
        p.Launch(direction, damage, speed);
        return p;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        groundLayer = LayerMask.NameToLayer("Ground");

        if (useSquareSprite)
        {
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.sprite = Zone5Util.Square;
        }
    }

    public void Launch(Vector2 dir, int dmg, float spd)
    {
        direction = dir.normalized;
        damage = dmg;
        speed = spd;

        if (rotateToDirection)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        rb.velocity = direction * speed;
        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Zone5Util.DamagePlayer(other, damage);
            Destroy(gameObject);
            return;
        }

        if (destroyOnGround && !other.isTrigger && other.gameObject.layer == groundLayer)
        {
            Destroy(gameObject);
        }
    }
}
