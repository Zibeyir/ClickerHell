using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SoldierRowUI : MonoBehaviour
{
    [Header("Wiring")]
    public Image icon;
    public TextMeshProUGUI nameTxt;
    public TextMeshProUGUI countTxt;
    public Slider progressBar;
    public Button upgradeBtn;
    public TextMeshProUGUI upgradePriceTxt;
    public Button unlockBtn;
    public TextMeshProUGUI unlockPriceTxt;

    public int soldierIndex;
    public float Power01 => progressBar.value;

    public void SetLocked(int cost)
    {
        unlockBtn.gameObject.SetActive(true);
        unlockPriceTxt.text = cost.ToString();
        upgradeBtn.interactable = false;
    }

    public void SetUnlocked()
    {
        unlockBtn.gameObject.SetActive(false);
        upgradeBtn.interactable = true;
    }

    public void Bind(string displayName, Sprite sprite, int count, float progress01, int upgradeCost)
    {
        nameTxt.text = displayName;
        icon.sprite = sprite;
        countTxt.text = $"x{count}";
        progressBar.value = Mathf.Clamp01(progress01);
        upgradePriceTxt.text = upgradeCost.ToString();
    }
}
