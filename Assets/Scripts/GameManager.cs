using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] TMP_Text countText;
    [SerializeField] TMP_Text incomeText;

    [Header("Upgrades")]
    [SerializeField] StoreUpgrade[] storeUpgrades;
    [SerializeField] int updatesPerSecond = 5;

    [Header("Upgrade Base Settings")]
    [SerializeField] int baseStartPrice = 15;
    [SerializeField] float basePriceMultiplier = 1.15f;
    [SerializeField] float baseIncome = 0.1f;

    [HideInInspector] public float count = 0;
    float nextTimeCheck = 1f;
    float lastIncomeValue = 0f;

    private void Start()
    {
        // Başlangıç değerleri
        float price = baseStartPrice;  // Örn: 14
        float income = baseIncome;     // Örn: 0.5f

        // Ortalama çarpanlar
        float priceMultiplierBase = 5f;   // Fiyat artışı çarpanı
        float incomeMultiplierBase = 5f;  // Gelir artışı çarpanı

        for (int i = 0; i < storeUpgrades.Length; i++)
        {
            StoreUpgrade upgrade = storeUpgrades[i];

            // Start Price ve Gelirleri ata
            upgrade.startPrice = Mathf.RoundToInt(price);
            upgrade.cookiesPerUpgrade = income;

            // Fiyat ve gelir çarpanlarını sıraya göre hafif değiştir (isteğe bağlı)
            float priceMultiplier = priceMultiplierBase + i * 0.1f;
            float incomeMultiplier = incomeMultiplierBase + i * 0.1f;

            // Sonraki upgrade için değerleri hesapla
            price *= priceMultiplier;
            income *= incomeMultiplier;

            // GameManager referansı
            upgrade.gameManager = this;

            // UI’ı başlat
            upgrade.UpdateUI();
        }

        UpdateUI();
    }


    void Update()
    {
        if (nextTimeCheck < Time.timeSinceLevelLoad)
        {
            IdleCalculate();
            nextTimeCheck = Time.timeSinceLevelLoad + (1f / updatesPerSecond);
        }
    }

    void IdleCalculate()
    {
        float sum = 0f;
        foreach (var upgrade in storeUpgrades)
        {
            sum += upgrade.CalculateIncomePerSecond();
            upgrade.UpdateUI();
        }
        lastIncomeValue = sum;
        count += sum / updatesPerSecond;
        UpdateUI();
    }

    public void ClickAction()
    {
        count++;
        count += lastIncomeValue * 0.02f; // küçük click bonusu
        UpdateUI();
    }

    public bool PurchaseAction(int cost)
    {
        if (count >= cost)
        {
            count -= cost;
            UpdateUI();
            return true;
        }
        return false;
    }

    void UpdateUI()
    {
        countText.text = Mathf.RoundToInt(count).ToString();
        incomeText.text = lastIncomeValue.ToString("F1") + "/s";
    }
}
