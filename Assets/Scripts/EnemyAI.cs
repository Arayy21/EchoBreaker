using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("Kecepatan & Jarak")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 4f;
    [SerializeField] private float patrolDistance = 5f;
    [SerializeField] private float detectRange = 8f;

    [Header("Pengaturan Tembak")]
    [SerializeField] private GameObject enemyBulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float shootRange = 7f;
    [SerializeField] private float fireCooldown = 1.5f;
    private float nextFireTime = 0f;

    private Vector2 startPos;
    private bool movingRight = false;
    private Transform player;
    private Rigidbody2D rb;
    private Animator anim;
    private float initialScaleX;

    private void Start()
    {
        startPos = transform.position;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        initialScaleX = Mathf.Abs(transform.localScale.x);

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }

    private void FixedUpdate()
    {
        float distanceToPlayer = player != null ? Vector2.Distance(transform.position, player.position) : Mathf.Infinity;

        if (distanceToPlayer <= shootRange && player != null)
        {
            // Berhenti untuk membidik dan menembak
            rb.velocity = new Vector2(0, rb.velocity.y);
            float dir = player.position.x > transform.position.x ? 1f : -1f;
            Flip(dir);

            if (Time.time >= nextFireTime)
            {
                Shoot(dir);
                nextFireTime = Time.time + fireCooldown;
            }
        }
        else if (distanceToPlayer <= detectRange)
        {
            ChasePlayer();
        }
        else
        {
            Patrol();
        }

        if (anim != null)
        {
            anim.SetBool("isWalking", Mathf.Abs(rb.velocity.x) > 0.1f);
        }
    }

    private void Patrol()
    {
        float targetX = movingRight ? startPos.x + patrolDistance : startPos.x - patrolDistance;
        float dir = movingRight ? 1f : -1f;

        rb.velocity = new Vector2(dir * patrolSpeed, rb.velocity.y);
        Flip(dir);

        if (movingRight && transform.position.x >= targetX) movingRight = false;
        else if (!movingRight && transform.position.x <= targetX) movingRight = true;
    }

    private void ChasePlayer()
    {
        float dir = player.position.x > transform.position.x ? 1f : -1f;
        rb.velocity = new Vector2(dir * chaseSpeed, rb.velocity.y);
        Flip(dir);
    }

    private void Shoot(float dir)
    {
        if (enemyBulletPrefab == null || firePoint == null) return;

        // Jika menghadap kiri, putar peluru 180 derajat agar meluncur ke kiri
        Quaternion bulletRot = dir > 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
        Instantiate(enemyBulletPrefab, firePoint.position, bulletRot);
    }

    private void Flip(float dir)
    {
        float scaleX = dir > 0 ? initialScaleX : -initialScaleX;
        transform.localScale = new Vector3(scaleX, transform.localScale.y, transform.localScale.z);
    }
}