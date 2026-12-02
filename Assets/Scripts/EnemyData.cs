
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

    [Header("Ekonomi")]
    public int cost;
    public int reward;
}
