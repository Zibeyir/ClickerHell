using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TerritoryRowUI : MonoBehaviour
{
    public UpgradeRowUI upgradeRowUI;
    public TextMeshProUGUI nameTxt;
    public TextMeshProUGUI reqPowerTxt;
    public Button claimBtn;
    public Image iconImg;
    public CanvasGroup lockedOverlay; // optional: for fade-in/out effect
    public Image coinImage;
    public Sprite coinSprite;
    public Animator capturedSprite;

    public void Bind(string name, string requiredPower, bool unlocked, bool unlockedOverlay)
    {
        //Debug.Log($"Binding TerritoryRowUI: {name}, Required Power: {requiredPower}, Unlocked: {unlocked}");
        //if (upgradeRowUI.Claimed) coinImage.sprite = coinSprite;
        if (!unlocked) {
            nameTxt.text = name;
            reqPowerTxt.text = unlocked ? "captured" : requiredPower.ToString();
            claimBtn.interactable = unlockedOverlay;
            if (lockedOverlay) lockedOverlay.alpha = !unlocked ? (unlockedOverlay ? .8f : .5f) : 1f;
        }
        else
        {
            nameTxt.text = "Captured";
            capturedSprite.SetInteger("CaptureInt", 2);
            //Debug.Log("Territory captured animation played.");
            //capturedSprite.SetActive(false);
            coinImage.sprite = coinSprite;
        }
        //Debug.Log($"Binding TerritoryRowUI: {name}, Required Power: {requiredPower}, Unlocked: {unlocked}");
     
    }
}
