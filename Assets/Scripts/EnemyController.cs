
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    public EnemyData enemyData;
    public int clickDamage = 50;

    private int currentHP;

    private void Start()
    {
        if (enemyData == null)
        {
            Debug.LogError(
                "EnemyData belum dipasang pada " + gameObject.name
            );
            return;
        }

        currentHP = enemyData.hp;

        Debug.Log(
            enemyData.enemyName +
            " | HP: " + currentHP +
            " | Damage: " + enemyData.damage +
            " | Cooldown: " + enemyData.cooldown +
            " | Armor: " + (enemyData.armor * 100) + "%"
        );
    }


        private void OnMouseDown()
    {
        TakeDamage(clickDamage);
    }

    public void TakeDamage(int damageAmount)
    {
        if (enemyData == null || damageAmount <= 0)
            return;

        float reducedDamage =
            damageAmount * (1f - enemyData.armor);

        currentHP -= Mathf.CeilToInt(reducedDamage);

        Debug.Log(
            enemyData.enemyName + " menerima damage. HP tersisa: "
            + Mathf.Max(currentHP, 0)
        );

        if (currentHP <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (CoinManager.Instance != null)
        {
            CoinManager.Instance.AddCoins(enemyData.reward);
        }

        Debug.Log(enemyData.enemyName + " dikalahkan.");
        Destroy(gameObject);
    }
}
