using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StoreUpgrade : MonoBehaviour
{
    [Header("Components")]
    public TMP_Text priceText;
    public TMP_Text incomeInfoText;
    public Button button;
    public Image characterImage;
    public TMP_Text upgradeNameText;

    [Header("Generator values")]
    public string upgradeName;
    [HideInInspector] public int startPrice;
    [HideInInspector] public float upgradePriceMultiplier;
    [HideInInspector] public float cookiesPerUpgrade;

    [Header("Managers")]
    public GameManager gameManager;

    int level = 0;

    public void ClickAction()
    {
        int price = CalculatePrice();
        if (gameManager.PurchaseAction(price))
        {
            level++;
            UpdateUI();
        }
    }

    public void UpdateUI()
    {
        priceText.text = CalculatePrice().ToString();
        incomeInfoText.text = level + " x " + cookiesPerUpgrade.ToString("F1") + "/s";
        button.interactable = gameManager.count >= CalculatePrice();

        bool isPurchased = level > 0;
        characterImage.color = isPurchased ? Color.white : Color.black;
        upgradeNameText.text = isPurchased ? upgradeName : "???";
    }

    public int CalculatePrice()
    {
        return Mathf.RoundToInt(startPrice * Mathf.Pow(upgradePriceMultiplier, level));
    }

    public float CalculateIncomePerSecond()
    {
        return cookiesPerUpgrade * level;
    }
}
