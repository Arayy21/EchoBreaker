using UnityEngine;

// Bayangan sprite yang memudar (efek jejak Dodge).
public class AfterImage : MonoBehaviour
{
    private SpriteRenderer sr;
    private Color startColor;
    private float life;
    private float age;

    public static void Spawn(SpriteRenderer source, Color tint, float life, float facing)
    {
        if (source == null || source.sprite == null || !source.enabled) return;

        GameObject go = new GameObject("AfterImage");
        go.transform.position = source.transform.position;
        go.transform.rotation = source.transform.rotation;

        // lossyScale bisa bertanda negatif; arah hadap dipakai sebagai gantinya
        Vector3 s = source.transform.lossyScale;
        go.transform.localScale = new Vector3(Mathf.Abs(s.x) * facing, Mathf.Abs(s.y), 1f);

        SpriteRenderer copy = go.AddComponent<SpriteRenderer>();
        copy.sprite = source.sprite;
        copy.sharedMaterial = source.sharedMaterial;
        copy.sortingLayerID = source.sortingLayerID;
        copy.sortingOrder = source.sortingOrder - 1;
        copy.color = tint;

        AfterImage ghost = go.AddComponent<AfterImage>();
        ghost.sr = copy;
        ghost.startColor = tint;
        ghost.life = Mathf.Max(0.05f, life);
    }

    private void Update()
    {
        age += Time.deltaTime;

        Color c = startColor;
        c.a = startColor.a * (1f - Mathf.Clamp01(age / life));
        sr.color = c;

        if (age >= life) Destroy(gameObject);
    }
}
