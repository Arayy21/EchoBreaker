using UnityEngine;

public class AutoDestroy : MonoBehaviour
{
    [SerializeField] private float delay = 0.1f;

    private void Start()
    {
        Destroy(gameObject, delay);
    }
}