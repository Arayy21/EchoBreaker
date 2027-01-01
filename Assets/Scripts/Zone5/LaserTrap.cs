using System.Collections;
using UnityEngine;

// Jebakan laser lantai: peringatan berkedip -> menyala -> mati, berulang.
// Pasang pada objek balok (SpriteRenderer + BoxCollider2D trigger). Pemain bisa menunggu
// saat laser mati atau melompatinya.
public class LaserTrap : MonoBehaviour
{
    [Header("Waktu (detik)")]
    public float offTime = 2.0f;
    public float warnTime = 0.8f;
    public float onTime = 1.1f;
    public float startDelay = 0f;

    [Header("Damage")]
    public int damage = 1;

    [Header("Warna")]
    public Color warnColor = new Color(1f, 0.57f, 0.30f, 0.35f);
    public Color beamColor = new Color(1f, 0.57f, 0.30f, 0.95f);

    private SpriteRenderer sr;
    private BoxCollider2D box;
    private bool isOn;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        if (sr != null && sr.sprite == null) sr.sprite = Zone5Util.Square;
    }

    private void Start()
    {
        SetState(false, Color.clear);
        StartCoroutine(Cycle());
    }

    private IEnumerator Cycle()
    {
        yield return new WaitForSeconds(startDelay);

        while (true)
        {
            SetState(false, Color.clear);
            yield return new WaitForSeconds(offTime);

            // Peringatan: berkedip
            float t = 0f;
            while (t < warnTime)
            {
                t += Time.deltaTime;
                bool blinkOn = Mathf.FloorToInt(t * 10f) % 2 == 0;
                SetState(false, blinkOn ? warnColor : Color.clear);
                yield return null;
            }

            SetState(true, beamColor);
            Zone5Audio.Play(Sfx.LaserOn, transform.position);
            yield return new WaitForSeconds(onTime);
        }
    }

    private void SetState(bool on, Color color)
    {
        isOn = on;
        if (box != null) box.enabled = on;
        if (sr != null) sr.color = color;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!isOn || !other.CompareTag("Player")) return;
        Zone5Util.DamagePlayer(other, damage);
    }
}
