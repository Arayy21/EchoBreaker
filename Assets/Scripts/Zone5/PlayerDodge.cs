using UnityEngine;

// Dodge: dash singkat ke arah hadap/gerak dengan i-frame (kebal sesaat) dan bayangan (afterimage).
// Kontrol: Left Shift / L / klik kanan (K tidak dipakai: GuardianAI punya tombol debug K = mati). Memakai PlayerMovement.MovementLocked agar gerak biasa berhenti sementara.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerDodge : MonoBehaviour
{
    [Header("Dodge")]
    public float dashSpeed = 28f;
    public float duration = 0.25f;
    public float cooldown = 0.9f;
    [Tooltip("Lama kebal (detik) sejak dodge dimulai")]
    public float invulnerableTime = 0.32f;

    [Header("Efek")]
    public Color ghostColor = new Color(0.17f, 0.85f, 0.76f, 0.55f);
    public float ghostInterval = 0.04f;
    [Range(0f, 1f)] public float dodgeAlpha = 0.45f;

    public bool IsDodging { get; private set; }

    // 0 = baru dipakai, 1 = siap dipakai (untuk HUD)
    public float ReadyRatio
    {
        get
        {
            if (IsDodging) return 0f;
            return Mathf.Clamp01(1f - (nextAllowedTime - Time.time) / Mathf.Max(0.01f, cooldown));
        }
    }

    private PlayerMovement movement;
    private PlayerHealth health;
    private Rigidbody2D rb;
    private SpriteRenderer[] renderers;
    private float direction = 1f;
    private float endTime;
    private float nextAllowedTime;
    private float nextGhostTime;
    private float savedGravity;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        rb = GetComponent<Rigidbody2D>();
        renderers = GetComponentsInChildren<SpriteRenderer>();
    }

    private void Update()
    {
        if (health != null && health.IsDead) return;

        if (!IsDodging && Time.time >= nextAllowedTime && DodgePressed())
        {
            Begin();
        }

        if (IsDodging)
        {
            if (Time.time >= nextGhostTime)
            {
                SpawnGhosts();
                nextGhostTime = Time.time + ghostInterval;
            }

            if (Time.time >= endTime) End();
        }
    }

    private void FixedUpdate()
    {
        if (IsDodging)
        {
            rb.velocity = new Vector2(direction * dashSpeed, 0f);
        }
    }

    private void OnDisable()
    {
        if (IsDodging) End();
    }

    private bool DodgePressed()
    {
        return Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.L) || Input.GetMouseButtonDown(1);
    }

    private void Begin()
    {
        float input = Input.GetAxisRaw("Horizontal");
        float facing = transform.localScale.x >= 0f ? 1f : -1f;
        direction = Mathf.Abs(input) > 0.1f ? Mathf.Sign(input) : facing;

        IsDodging = true;
        endTime = Time.time + duration;
        nextAllowedTime = Time.time + cooldown;
        nextGhostTime = Time.time;

        savedGravity = rb.gravityScale;
        rb.gravityScale = 0f;
        rb.velocity = new Vector2(direction * dashSpeed, 0f);

        if (movement != null) movement.MovementLocked = true;
        if (health != null) health.GrantInvulnerability(invulnerableTime);

        SetAlpha(dodgeAlpha);
        Zone5Audio.Play(Sfx.Dodge);
        FxBurst.Spawn(transform.position, ghostColor, 8, 10f, 0.4f, 0.35f);
    }

    private void End()
    {
        IsDodging = false;
        rb.gravityScale = savedGravity;
        rb.velocity = new Vector2(0f, rb.velocity.y);

        // Jika pemain sudah kalah, kontrol tetap terkunci oleh Manager
        bool dead = health != null && health.IsDead;
        if (movement != null && !dead) movement.MovementLocked = false;

        SetAlpha(1f);
    }

    private void SpawnGhosts()
    {
        float facing = transform.localScale.x >= 0f ? 1f : -1f;
        for (int i = 0; i < renderers.Length; i++)
        {
            AfterImage.Spawn(renderers[i], ghostColor, 0.22f, facing);
        }
    }

    private void SetAlpha(float alpha)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Color c = renderers[i].color;
            c.a = alpha;
            renderers[i].color = c;
        }
    }
}
