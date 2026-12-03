using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Pengaturan Gerak Kamera")]
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private Vector3 offset = new Vector3(2f, 1.5f, -10f);

    [Header("Batas Kamera (Opsional)")]
    [SerializeField] private bool useBounds = false;
    [SerializeField] private float minX = -15f;
    [SerializeField] private float maxX = 50f;
    [SerializeField] private float minY = -2f;
    [SerializeField] private float maxY = 10f;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;

        if (useBounds)
        {
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, minX, maxX);
            desiredPosition.y = Mathf.Clamp(desiredPosition.y, minY, maxY);
        }

        // Pastikan Z kamera tetap -10 agar sprite 2D tidak hilang
        desiredPosition.z = offset.z;

        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}