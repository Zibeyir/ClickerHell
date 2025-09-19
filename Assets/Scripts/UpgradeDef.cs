using UnityEngine;

public enum UpgradeType { Gold, Energy, ClickPower }

[CreateAssetMenu(menuName = "Evolution Army Clicker/Upgrade")]
public class UpgradeDef : ScriptableObject
{
    public string upgradeName;      // e.g., "Gold Multiplier", "Energy Multiplier", "Click Power"
    public UpgradeType type;
    public Sprite icon;

    // Costs per type follow your formulas; we compute dynamically in manager using Level
}
