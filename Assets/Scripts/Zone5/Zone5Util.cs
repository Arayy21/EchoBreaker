using UnityEngine;

// Fungsi bantu kecil yang dipakai banyak skrip Zona 5.
public static class Zone5Util
{
    private static Sprite squareSprite;

    // Sprite kotak putih 1x1 unit (dibuat lewat kode) untuk telegraph, laser, dsb.
    public static Sprite Square
    {
        get
        {
            if (squareSprite == null)
            {
                Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                tex.filterMode = FilterMode.Point;
                tex.hideFlags = HideFlags.HideAndDontSave;

                squareSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
                squareSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            return squareSprite;
        }
    }

    // Membuat kotak berwarna di dunia (dipakai untuk garis peringatan serangan bos, dll.)
    public static SpriteRenderer MakeBox(string name, Vector2 center, Vector2 size, Color color, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Square;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    public static Collider2D FindPlayerCollider()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.GetComponent<Collider2D>() : null;
    }

    public static void DamagePlayer(Collider2D playerCollider, int damage)
    {
        if (playerCollider == null) return;

        PlayerHealth health = playerCollider.GetComponentInParent<PlayerHealth>();
        if (health != null)
        {
            health.TakeDamage(damage);
        }
    }
}
