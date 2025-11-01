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
    public Button mainBtn;
    public Animator buttonAnimator;
    public TextMeshProUGUI mainPriceTxt;

    [Header("Visuals")]
    public CanvasGroup lockedOverlay; // optional: for fade-in/out effect
    public CanvasGroup lockedOverlayUnlock; // optional: for fade-in/out effect

    public Image UnlockImage;
    public Sprite UnlockIcon;
    public Sprite CoinIconUpgrade;
    public int soldierIndex;
    public float Power01 => progressBar.value;

    public bool isUnlocked;

    //[Header("Progress / Power")]
    public int baseClicks = 10;               // BaseClicks[i]
    public int power = 1;                     // SoldierPower[i]
    public int count=0;
    //[Header("Unlock")]
    //public bool startsUnlocked;               // true for Caveman
    //public int index;      
    // Called by manager every refresh
    public void Bind( Sprite sprite, int _count, float progress01, int price, bool unlocked)
    {
        icon.sprite = sprite;
        countTxt.text = $"x{_count}";
        progressBar.value = Mathf.Clamp01(progress01);
        if(count != _count)
        {
            //Debug.Log($"SoldierRowUI: {displayName} count changed from {count} to {_count}");
            count = _count;
            buttonAnimator.SetTrigger("Up");
        }
        isUnlocked = unlocked;
        if (unlocked)
        {
            // Locked → button acts as Unlock
            mainPriceTxt.text = $"{price}";
            if (lockedOverlay) lockedOverlayUnlock.alpha = 1f;
            if (UnlockImage) UnlockImage.sprite = CoinIconUpgrade;
        }
        else
        {
            countTxt.text = $"Unlock";

            // Unlocked → button acts as Upgrade
            mainPriceTxt.text = $"{price}";
            if (lockedOverlay) lockedOverlayUnlock.alpha = EvolutionClickerManager.energy > price ? .7f : .4f;
            if (UnlockImage) UnlockImage.sprite = UnlockIcon;
        }
    }
    public void UpgradeCase(bool isUpgrade)
    {
        mainBtn.interactable = isUpgrade;
        if (isUpgrade)
        {
            Debug.Log("SoldierRowUI: Upgrade available");
            // Locked → button acts as Unlock
            if (lockedOverlay) lockedOverlay.alpha = 1f;
        }
        else
        {
            // Unlocked → button acts as Upgrade
            if (lockedOverlay) lockedOverlay.alpha = .3f;
        }
    }
    public void SetButtonListener(System.Action onClick)
    {
        mainBtn.onClick.RemoveAllListeners();
        if (onClick != null)
            mainBtn.onClick.AddListener(() => onClick.Invoke());
    }
}
