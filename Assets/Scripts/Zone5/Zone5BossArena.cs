using UnityEngine;

// Trigger di pintu arena bos: menutup pintu di belakang pemain dan memulai pertarungan.
public class Zone5BossArena : MonoBehaviour
{
    public Zone5Boss boss;
    [Tooltip("Dinding energi di belakang pemain (aktif setelah pertarungan dimulai)")]
    public GameObject entryBarrier;
    public float arenaMinX;
    public float arenaMaxX;

    [Header("Kamera arena")]
    [Tooltip("Kamera menjauh agar truk bos terlihat utuh (0 = tidak mengubah kamera)")]
    public Zone5CameraZoom cameraZoom;
    public float zoomSize = 10.5f;
    public float zoomSeconds = 1.4f;

    private bool started;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (started || !other.CompareTag("Player")) return;
        started = true;

        if (entryBarrier != null) entryBarrier.SetActive(true);
        if (cameraZoom != null && zoomSize > 0f) cameraZoom.ZoomTo(zoomSize, zoomSeconds);

        Zone5Manager manager = Zone5Manager.Instance;
        if (manager != null) manager.NotifyBossStart();

        if (boss != null)
        {
            boss.Activate(arenaMinX, arenaMaxX, manager != null ? manager.groundY : transform.position.y);
        }
    }
}
