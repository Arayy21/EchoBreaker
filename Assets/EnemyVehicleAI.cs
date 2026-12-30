using UnityEngine;

public class EnemyVehicleAI : MonoBehaviour
{
    [Header("Gerak Ke Arah Player")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float stoppingDistance = 4f; 
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Nembak Ke Arah Player")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fireInterval = 1.8f;
    [SerializeField] private float projectileSpeed = 10f;
    [SerializeField] private float detectionRange = 25f;

    private Transform player;
    private float fireTimer;
    private int facingDir = -1; 
    private void Awake()
    {
        FindPlayer();
    }

    private void Update()
    {
        if (player == null)
            FindPlayer();

        FaceAndMoveTowardPlayer();
        HandleShooting();
    }

    private void FindPlayer()
    {
        GameObject p = GameObject.Find("Kaeleen");
        if (p == null)
            p = GameObject.FindGameObjectWithTag("Player");

        if (p != null)
            player = p.transform;
    }

    private void FaceAndMoveTowardPlayer()
    {
        if (player == null) return;

        float dx = player.position.x - transform.position.x;
        float absDx = Mathf.Abs(dx);

        if (absDx > 0.05f)
            facingDir = dx > 0f ? 1 : -1;

        ApplyFacingScale(facingDir);

        if (absDx > stoppingDistance && absDx <= detectionRange)
        {
            transform.position += Vector3.right * (facingDir * moveSpeed * Time.deltaTime);
        }
    }

    private void ApplyFacingScale(int dir)
    {
        float sign = dir > 0f ? 1f : -1f;
        if (!spriteFacesRight)
            sign *= -1f;

        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * sign;
        transform.localScale = s;
    }

    private void HandleShooting()
    {
        if (projectilePrefab == null || firePoint == null) return;

        fireTimer += Time.deltaTime;
        if (fireTimer < fireInterval) return;

        Vector2 targetPos = player != null
            ? (Vector2)player.position
            : (Vector2)firePoint.position + Vector2.right * facingDir;

        float dist = Vector2.Distance(firePoint.position, targetPos);
        if (player != null && dist > detectionRange) return;

        fireTimer = 0f;

        Vector2 shootDir = (targetPos - (Vector2)firePoint.position).normalized;
        float angle = Mathf.Atan2(shootDir.y, shootDir.x) * Mathf.Rad2Deg;

        GameObject bullet = Instantiate(
            projectilePrefab,
            firePoint.position,
            Quaternion.Euler(0f, 0f, angle)
        );

        Rigidbody2D brb = bullet.GetComponent<Rigidbody2D>();
        if (brb != null)
        {
            brb.velocity = shootDir * projectileSpeed;
        }
    }
}