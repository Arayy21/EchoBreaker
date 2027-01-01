
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewEnemyData",
    menuName = "Echo Breaker/Enemy Data"
)]
public class EnemyData : ScriptableObject
{
    [Header("Identitas Musuh")]
    public string enemyName;

    [Header("Statistik Musuh")]
    public int hp;
    public int damage;
    public float cooldown;

    [Range(0f, 1f)]
    public float armor;

    [Header("Kelemahan Senjata (GDD: Enemy Counter)")]
    [Tooltip("Mode senjata yang memberi damage x1.5. Scout = Pulse, Guardian = Pierce, Wraith = Arc")]
    public WeaponMode weakness;

    [Header("Ekonomi")]
    public int cost;
    public int reward;
}
