using UnityEngine;

public class ParallaxBackground : MonoBehaviour
{
    [Header("Pengaturan Kamera")]
    private Transform cam;
    private Vector3 lastCamPos;

    [Header("Faktor Kecepatan (0 = diam ikuti cam, 1 = tidak bergerak)")]
    [SerializeField] private float parallaxEffectX = 0.5f;
    [SerializeField] private float parallaxEffectY = 0.2f;

    [Header("Ulangi Background (Opsional jika pendek)")]
    [SerializeField] private bool infiniteHorizontal = true;
    private float textureSizeX;

    private void Start()
    {
        cam = Camera.main.transform;
        lastCamPos = cam.position;

        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            textureSizeX = spriteRenderer.bounds.size.x;
        }
    }

    private void LateUpdate()
    {
        Vector3 deltaMovement = cam.position - lastCamPos;

        // Gerakkan background berdasarkan pergerakan kamera * efek parallax
        transform.position += new Vector3(deltaMovement.x * (1f - parallaxEffectX), deltaMovement.y * (1f - parallaxEffectY), 0);

        lastCamPos = cam.position;

        // Jika kamera hampir melewati ujung background, geser posisinya agar infinite/berulang
        if (infiniteHorizontal && textureSizeX > 0)
        {
            if (Mathf.Abs(cam.position.x - transform.position.x) >= textureSizeX)
            {
                float offsetPositionX = (cam.position.x - transform.position.x) % textureSizeX;
                transform.position = new Vector3(cam.position.x + offsetPositionX, transform.position.y, transform.position.z);
            }
        }
    }
}