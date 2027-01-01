using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Gerak & Lompat")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float jumpForce = 20f;
    [SerializeField] private int maxJumps = 4;
    [SerializeField] private float airJumpMultiplier = 1.15f;
    [SerializeField] private bool unlimitedAirJumps = false;
    [SerializeField] private float fallGravityMultiplier = 1.2f;
    [SerializeField] private float maxFallSpeed = -25f;

    [Header("Komponen (otomatis jika kosong)")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator _animator;

    [Header("Ground Check (otomatis jika kosong)")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Lainnya")]
    [SerializeField] private bool clampToScreen = true;
    [Tooltip("Centang jika gambar aslinya menghadap kanan")]
    [SerializeField] private bool spriteFacesRight = true;

    private Rigidbody2D rb;
    private Camera cam;
    private float input;
    private bool isGrounded;
    private int jumpsRemaining;
    private float baseGravity;
    private float playerHalfWidth;
    private bool hasIsRunning;
    private bool hasIsGrounded;

    // [Zona 5] Dipakai PlayerDodge: saat true, input gerak/lompat diabaikan dan kecepatan tidak ditimpa
    public bool MovementLocked { get; set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        baseGravity = rb.gravityScale;
        jumpsRemaining = Mathf.Max(1, maxJumps);

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (_animator == null)
            _animator = GetComponentInChildren<Animator>();

        if (groundCheck == null)
        {
            Transform found = transform.Find("GroundCheck");
            if (found != null)
            {
                groundCheck = found;
            }
            else
            {
                GameObject go = new GameObject("GroundCheck");
                go.transform.SetParent(transform);
                go.transform.localPosition = Vector3.zero;
                groundCheck = go.transform;
            }
        }

        if (groundLayer.value == 0)
            groundLayer = LayerMask.GetMask("Ground");

        if (_animator != null && _animator.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter p in _animator.parameters)
            {
                if (p.name == "IsRunning") hasIsRunning = true;
                if (p.name == "IsGrounded") hasIsGrounded = true;
            }
        }
    }

    private void Start()
    {
        cam = Camera.main;
        if (spriteRenderer != null)
            playerHalfWidth = spriteRenderer.bounds.extents.x;
    }

    private void Update()
    {
        if (MovementLocked) return;

        input = Input.GetAxis("Horizontal");

        bool groundedNow = groundCheck != null &&
                           Physics2D.OverlapCircle(groundCheck.position, groundRadius, groundLayer);

        if (groundedNow && !isGrounded && rb.velocity.y <= 0.1f)
        {
            jumpsRemaining = Mathf.Max(1, maxJumps);
        }
        else if (groundedNow && rb.velocity.y <= 0.01f && jumpsRemaining == 0)
        {
            jumpsRemaining = Mathf.Max(1, maxJumps);
        }

        isGrounded = groundedNow;

        if (Input.GetButtonDown("Jump"))
        {
            if (unlimitedAirJumps || jumpsRemaining > 0)
            {
                bool isAirJump = !isGrounded || jumpsRemaining < maxJumps;
                float force = isAirJump ? jumpForce * airJumpMultiplier : jumpForce;

                rb.velocity = new Vector2(rb.velocity.x, 0f);
                rb.AddForce(Vector2.up * force, ForceMode2D.Impulse);

                if (!unlimitedAirJumps)
                    jumpsRemaining--;

                Debug.Log($"Jump! sisa={jumpsRemaining} / max={maxJumps}");
            }
        }

        FlipCharacter();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        if (MovementLocked) return;

        float vy = rb.velocity.y;
        if (vy < 0f)
        {
            rb.gravityScale = baseGravity * fallGravityMultiplier;
            if (vy < maxFallSpeed) vy = maxFallSpeed;
        }
        else
        {
            rb.gravityScale = baseGravity;
        }

        rb.velocity = new Vector2(input * speed, vy);
    }

    private void LateUpdate()
    {
        if (spriteRenderer != null) spriteRenderer.flipX = false;
        ClampMovement();
    }

    private void FlipCharacter()
    {
        if (Mathf.Abs(input) < 0.01f) return;

        bool movingRight = input > 0f;
        float dir = (movingRight == spriteFacesRight) ? 1f : -1f;

        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * dir;
        transform.localScale = s;
    }

    private void ClampMovement()
    {
        if (!clampToScreen || cam == null) return;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        float camX = cam.transform.position.x;

        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(
            pos.x,
            camX - halfWidth + playerHalfWidth,
            camX + halfWidth - playerHalfWidth
        );
        transform.position = pos;
    }

    private void UpdateAnimator()
    {
        if (_animator == null) return;

        if (hasIsRunning)
            _animator.SetBool("IsRunning", Mathf.Abs(input) > 0.01f);
        if (hasIsGrounded)
            _animator.SetBool("IsGrounded", isGrounded);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(groundCheck.position, groundRadius);
    }
}