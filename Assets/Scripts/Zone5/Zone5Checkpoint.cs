using UnityEngine;

// Titik checkpoint: pemain menyentuhnya -> progres tersimpan dan HP pulih penuh.
public class Zone5Checkpoint : MonoBehaviour
{
    public int index;
    public SpriteRenderer lamp;
    public Color inactiveColor = new Color(0.07f, 0.24f, 0.27f, 1f);
    public Color activeColor = new Color(0.17f, 0.85f, 0.76f, 1f);

    private bool reached;

    private void Start()
    {
        if (lamp != null) lamp.color = reached ? activeColor : inactiveColor;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (reached || !other.CompareTag("Player")) return;

        MarkReached();
        if (Zone5Manager.Instance != null) Zone5Manager.Instance.ReachCheckpoint(this);
    }

    public void MarkReached()
    {
        reached = true;
        if (lamp != null) lamp.color = activeColor;
    }
}
