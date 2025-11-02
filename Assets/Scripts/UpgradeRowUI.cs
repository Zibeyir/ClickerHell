using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeRowUI : MonoBehaviour
{
    public TextMeshProUGUI nameTxt;
    public TextMeshProUGUI levelTxt;
    public TextMeshProUGUI priceTxt;
    public Button buyBtn;

    public UpgradeType type;

    public bool Claimed = false;
    public void Bind(string name, int level, string price)
    {
        nameTxt.text = name;
        //Debug.Log($"Binding UpgradeRowUI: {name}, Level: {level}, Price: {price}");
        if (levelTxt) levelTxt.text = $"Lv {level}";
        priceTxt.text = price.ToString();
    }
}
