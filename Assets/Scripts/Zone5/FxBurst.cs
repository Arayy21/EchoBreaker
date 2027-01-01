using UnityEngine;

// Ledakan partikel kotak kecil (percikan peluru, hit spark, efek Phase Shift / Dodge).
public class FxBurst : MonoBehaviour
{
    private SpriteRenderer[] parts;
    private Vector2[] velocities;
    private Color color;
    private float size;
    private float life;
    private float gravity;
    private float age;

    public static void Spawn(Vector3 position, Color color, int count, float speed, float size, float life, float gravity = -14f)
    {
        GameObject go = new GameObject("FxBurst");
        go.transform.position = position;

        FxBurst burst = go.AddComponent<FxBurst>();
        burst.Init(color, count, speed, size, life, gravity);
    }

    private void Init(Color c, int count, float speed, float s, float lifeTime, float g)
    {
        color = c;
        size = s;
        life = Mathf.Max(0.05f, lifeTime);
        gravity = g;

        parts = new SpriteRenderer[count];
        velocities = new Vector2[count];

        for (int i = 0; i < count; i++)
        {
            GameObject p = new GameObject("p");
            p.transform.SetParent(transform, false);
            p.transform.localScale = new Vector3(size, size, 1f);

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = Zone5Util.Square;
            sr.color = color;
            sr.sortingOrder = 55;
            parts[i] = sr;

            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float spd = speed * Random.Range(0.4f, 1f);
            velocities[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd;
        }
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / life);

        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null) continue;

            Transform tr = parts[i].transform;
            tr.localPosition += (Vector3)(velocities[i] * Time.deltaTime);
            velocities[i].y += gravity * Time.deltaTime;
            tr.localScale = new Vector3(size * (1f - 0.7f * t), size * (1f - 0.7f * t), 1f);

            Color c = color;
            c.a = 1f - t;
            parts[i].color = c;
        }

        if (age >= life) Destroy(gameObject);
    }
}
