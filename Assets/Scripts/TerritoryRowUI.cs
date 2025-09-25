using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TerritoryRowUI : MonoBehaviour
{
    public TextMeshProUGUI nameTxt;
    public TextMeshProUGUI reqPowerTxt;
    public Button claimBtn;
    public Image iconImg;
    public void Bind(string name, int requiredPower, bool unlocked)
    {
        nameTxt.text = name;
        reqPowerTxt.text = unlocked ? "Claimed" : $"Req: {requiredPower}";
        claimBtn.interactable = !unlocked;
    }
}
