using TMPro;
using UnityEngine;

// Angka damage / teks melayang ("WEAK!", "+15 EF") di dunia game.
public class DamagePopup : MonoBehaviour
{
    private TextMeshPro tmp;
    private Color startColor;
    private Vector3 velocity = new Vector3(0f, 7f, 0f);
    private float age;
    private const float Life = 0.9f;

    public static void Spawn(Vector3 position, string text, Color color, float fontSize = 22f)
    {
        GameObject go = new GameObject("DamagePopup");
        go.transform.position = position + new Vector3(Random.Range(-0.8f, 0.8f), 0f, 0f);

        TextMeshPro t = go.AddComponent<TextMeshPro>();
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.sortingOrder = 60;

        DamagePopup popup = go.AddComponent<DamagePopup>();
        popup.tmp = t;
        popup.startColor = color;
    }

    private void Update()
    {
        age += Time.deltaTime;

        transform.position += velocity * Time.deltaTime;
        velocity.y = Mathf.Max(1f, velocity.y - 12f * Time.deltaTime);

        float alpha = 1f - Mathf.Clamp01((age - Life * 0.4f) / (Life * 0.6f));
        tmp.color = new Color(startColor.r, startColor.g, startColor.b, alpha);

        if (age >= Life) Destroy(gameObject);
    }
}
