using UnityEngine;

public class ParallaxFollow : MonoBehaviour
{
    [SerializeField] private Transform target; 
    [SerializeField] [Range(0f, 1f)] private float parallaxX = 0.3f;
    [SerializeField] [Range(0f, 1f)] private float parallaxY = 0.1f;

    private Vector3 lastTargetPos;

    private void Start()
    {
        if (target == null && Camera.main != null)
            target = Camera.main.transform;

        if (target != null)
            lastTargetPos = target.position;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 delta = target.position - lastTargetPos;
        transform.position += new Vector3(delta.x * parallaxX, delta.y * parallaxY, 0f);
        lastTargetPos = target.position;
    }
}