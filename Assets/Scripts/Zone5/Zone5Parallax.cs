using UnityEngine;

// Latar berlapis Zona 5: tiap layer berisi 3 salinan sprite berdampingan yang digeser mengikuti kamera
// dengan kecepatan berbeda (speed 0 = diam terhadap kamera, 1 = menempel ke dunia).
// (Nama diganti dari ParallaxBackground agar tidak bentrok dengan ParallaxBackground milik Zone 1.)
[DefaultExecutionOrder(100)]
public class Zone5Parallax : MonoBehaviour
{
    [Range(0f, 1f)] public float speed = 0.2f;
    [Tooltip("Lebar satu salinan sprite dalam satuan dunia")]
    public float tileWidth = 40f;

    private Transform cam;
    private float z;

    private void Start()
    {
        if (Camera.main != null) cam = Camera.main.transform;
        z = transform.position.z;
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        float x = cam.position.x - Mathf.Repeat(cam.position.x * speed, tileWidth);
        transform.position = new Vector3(x, cam.position.y, z);
    }
}
