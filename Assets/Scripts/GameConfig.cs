using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Evolution Army Clicker/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Base Click Gains")]
    public int baseGold = 1;    // BaseGold
    public int baseEnergy = 1;  // BaseEnergy

    [Header("Soldiers & Upgrades")]
    public List<SoldierDef> soldiers;   // Ordered by evolution path index
    public List<UpgradeDef> upgrades;   // Left panel: Gold, Energy. Top-left: ClickPower

    [Header("Territory Scaling")]
    public int territoryBasePower = 100; // TerritoryBasePower
    public float territoryGrowth = 1.60f; // TerritoryPowerFactor
    [Header("Territories (names only; power computed)")]
    public List<string> territoryNames; // Stone Age → ... → Galactic
}
