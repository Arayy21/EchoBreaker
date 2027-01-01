using System;
using UnityEngine;

[Serializable]
public class SpriteClip
{
    public string name;
    public Sprite[] frames;
    public float fps = 10f;
    public bool loop = true;

    public float Duration
    {
        get
        {
            return (frames != null && frames.Length > 0)
                ? frames.Length / Mathf.Max(0.01f, fps)
                : 0f;
        }
    }
}

// Pemutar animasi sprite-sheet sederhana (tanpa Animator Controller).
// Tiap frame otomatis disejajarkan: kaki di dasar & badan di tengah sel sprite,
// sehingga hasil slice "tight" dari sprite Craftpix tidak bergetar saat animasi.
public class SpriteFrameAnimator : MonoBehaviour
{
    [Header("Referensi")]
    public SpriteRenderer target;
    [Tooltip("Transform sprite (anak dari root). Posisinya diatur otomatis tiap frame.")]
    public Transform visual;

    [Header("Clip")]
    public SpriteClip[] clips;
    [Tooltip("Ukuran satu sel sprite-sheet dalam piksel. 0 = otomatis dari tinggi tekstur.")]
    public float cellSize = 0f;

    private SpriteClip current;
    private SpriteClip returnTo;
    private Action onComplete;
    private bool oneShot;
    private bool holdLast;
    private bool finished;
    private int frame;
    private float timer;
    private Sprite activeSprite;
    private Sprite flashSprite;
    private float flashUntil;

    private void Awake()
    {
        if (target == null) target = GetComponentInChildren<SpriteRenderer>();
        if (visual == null && target != null) visual = target.transform;
    }

    private void Start()
    {
        if (current == null && clips != null && clips.Length > 0)
        {
            Play(clips[0].name);
        }
    }

    public bool Has(string clipName)
    {
        return Find(clipName) != null;
    }

    public float GetDuration(string clipName)
    {
        SpriteClip c = Find(clipName);
        return c != null ? c.Duration : 0f;
    }

    public float GetFps(string clipName)
    {
        SpriteClip c = Find(clipName);
        return c != null ? c.fps : 10f;
    }

    // Putar clip secara loop (atau sekali jika clip non-loop). Tidak me-restart bila sudah diputar.
    public void Play(string clipName)
    {
        SpriteClip c = Find(clipName);
        if (c == null) return;
        if (current == c && !oneShot) return;

        oneShot = false;
        holdLast = false;
        onComplete = null;
        returnTo = null;
        SetClip(c);
    }

    // Putar clip satu kali, lalu kembali ke clip sebelumnya (atau tahan frame terakhir jika hold = true).
    public void PlayOnce(string clipName, Action done = null, bool hold = false)
    {
        SpriteClip c = Find(clipName);
        if (c == null)
        {
            if (done != null) done();
            return;
        }

        if (!oneShot) returnTo = current;

        oneShot = true;
        holdLast = hold;
        onComplete = done;
        SetClip(c);
    }

    // Tampilkan satu sprite sesaat (mis. siluet putih "Hurt" saat terkena tembakan).
    public void Flash(Sprite sprite, float duration)
    {
        if (sprite == null) return;
        flashSprite = sprite;
        flashUntil = Time.time + duration;
        Apply(sprite);
    }

    private void Update()
    {
        if (current == null || current.frames == null || current.frames.Length == 0 || finished) return;

        timer += Time.deltaTime;
        float secondsPerFrame = 1f / Mathf.Max(0.01f, current.fps);

        while (timer >= secondsPerFrame && !finished)
        {
            timer -= secondsPerFrame;
            if (!Advance()) break;
        }
    }

    private void LateUpdate()
    {
        if (flashSprite != null && Time.time >= flashUntil)
        {
            flashSprite = null;
            Apply(activeSprite);
        }
    }

    // Mengembalikan false jika clip berganti atau selesai
    private bool Advance()
    {
        int next = frame + 1;

        if (next >= current.frames.Length)
        {
            if (current.loop && !oneShot)
            {
                next = 0;
            }
            else
            {
                Action callback = onComplete;
                onComplete = null;

                if (oneShot && !holdLast && returnTo != null)
                {
                    SpriteClip back = returnTo;
                    returnTo = null;
                    oneShot = false;
                    SetClip(back);
                }
                else
                {
                    finished = true;
                    oneShot = false;
                }

                if (callback != null) callback();
                return false;
            }
        }

        frame = next;
        ShowFrame();
        return true;
    }

    private void SetClip(SpriteClip c)
    {
        current = c;
        frame = 0;
        timer = 0f;
        finished = false;
        ShowFrame();
    }

    private void ShowFrame()
    {
        if (current == null || current.frames == null || current.frames.Length == 0) return;

        activeSprite = current.frames[Mathf.Clamp(frame, 0, current.frames.Length - 1)];
        Apply(flashSprite != null ? flashSprite : activeSprite);
    }

    private void Apply(Sprite s)
    {
        if (target == null || s == null) return;

        target.sprite = s;
        Align(s);
    }

    // Menyejajarkan sprite: kaki di dasar, badan di tengah sel (dipanggil otomatis tiap frame)
    public void Align(Sprite s)
    {
        if (visual == null || s == null || s.texture == null) return;

        float cell = cellSize > 0f ? cellSize : s.texture.height;
        Rect r = s.rect;

        // Sel tempat frame ini berada
        float cellX = Mathf.Floor((r.x + r.width * 0.5f) / cell) * cell;
        float cellY = Mathf.Floor((r.y + r.height * 0.5f) / cell) * cell;

        // Posisi pivot sprite di dalam sel, dan titik jangkar (tengah-bawah sel)
        Vector2 pivotInCell = new Vector2(r.x + s.pivot.x, r.y + s.pivot.y);
        Vector2 anchor = new Vector2(cellX + cell * 0.5f, cellY);

        Vector2 offset = (pivotInCell - anchor) / s.pixelsPerUnit;
        visual.localPosition = new Vector3(offset.x, offset.y, visual.localPosition.z);
    }

    private SpriteClip Find(string clipName)
    {
        if (clips == null) return null;

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null && clips[i].name == clipName) return clips[i];
        }
        return null;
    }
}
