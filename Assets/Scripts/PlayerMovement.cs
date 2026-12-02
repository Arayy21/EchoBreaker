using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Gerak")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float jumpForce = 12f;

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
    private float playerHalfWidth;
    private bool hasIsRunning;
    private bool hasIsGrounded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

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
        input = Input.GetAxis("Horizontal");

        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position, groundRadius, groundLayer);

        if (Input.GetButtonDown("Jump") && isGrounded)
            rb.velocity = new Vector2(rb.velocity.x, jumpForce);

        FlipCharacter();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        rb.velocity = new Vector2(input * speed, rb.velocity.y);
    }

    private void LateUpdate()
    {
        // Berjalan setelah Animator, jadi Flip X tidak bisa menimpa Scale
        if (spriteRenderer != null) spriteRenderer.flipX = false;

        ClampMovement();
    }

    // Membalik karakter lewat Scale X (ikut membalik semua anak objek)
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
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundRadius);
    }
}