using UnityEngine;
using UnityEngine.UI;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance { get; private set; }

    public int startingCoins = 0;
    public Text coinText;

    private int totalCoins;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        totalCoins = startingCoins;
        UpdateCoinUI();
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;

        totalCoins += amount;
        UpdateCoinUI();
        Debug.Log("Koin terkumpul: " + totalCoins);
    }

    public bool SpendCoins(int amount)
    {
        if (amount <= 0 || totalCoins < amount)
            return false;

        totalCoins -= amount;
        UpdateCoinUI();
        return true;
    }

    private void UpdateCoinUI()
    {
        if (coinText != null)
        {
            coinText.text = "Coin: " + totalCoins;
        }
    }
}