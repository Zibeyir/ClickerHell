using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeRowUI : MonoBehaviour
{
    public Image icon;
    public TextMeshProUGUI nameTxt;
    public TextMeshProUGUI levelTxt;
    public TextMeshProUGUI priceTxt;
    public Button buyBtn;

    [HideInInspector] public UpgradeType type;

    public void Bind(string name, int level, int price)
    {
        nameTxt.text = name;
        
        levelTxt.text = $"Lv {level}";
        priceTxt.text = price.ToString();
    }
}
