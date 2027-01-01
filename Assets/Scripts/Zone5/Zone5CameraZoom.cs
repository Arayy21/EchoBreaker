using System.Collections;
using UnityEngine;

// Mengubah ukuran kamera ortografis secara halus (dipakai arena bos: kamera menjauh agar truk bos terlihat utuh).
public class Zone5CameraZoom : MonoBehaviour
{
    private Camera cam;
    private Coroutine routine;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    public void ZoomTo(float targetSize, float seconds)
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null || targetSize <= 0f) return;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ZoomRoutine(targetSize, Mathf.Max(0.05f, seconds)));
    }

    private IEnumerator ZoomRoutine(float targetSize, float seconds)
    {
        float start = cam.orthographicSize;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / seconds;
            float eased = Mathf.Clamp01(t);
            eased = eased * eased * (3f - 2f * eased);     // smoothstep
            cam.orthographicSize = Mathf.Lerp(start, targetSize, eased);
            yield return null;
        }

        cam.orthographicSize = targetSize;
    }
}
