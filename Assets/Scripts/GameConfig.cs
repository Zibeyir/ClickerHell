using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(menuName = "Evolution Army Clicker/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Base Click Gains")]
    public int baseGold = 1;    // BaseGold
    public int baseEnergy = 1;  // BaseEnergy
    [Header("Soldier Power (Formula-Driven)")]
    [Tooltip("Power of tier 0 soldier (e.g., Caveman).")]
    public int soldierBasePower = 1;

    [Tooltip("How much soldier power grows per tier. 2.2–3.0 feels good.")]
    public float soldierPowerGrowth = 2.5f;

    [Tooltip("If true, all soldiers get a small buff per highest unlocked tier (progression feel).")]
    public bool applyEraBoost = true;

    [Tooltip("Global power boost applied to ALL soldiers per highest unlocked tier (e.g., 0.12 = +12% per era).")]
    public float eraBoostPerTier = 0.12f;
    [Header("Soldiers & Upgrades")]
    public List<Sprite> soldierIcons; // Icons for each territory
    public List<SoldierDef> soldiers;   // Ordered by evolution path index
    public List<UpgradeDef> upgrades;   // Left panel: Gold, Energy. Top-left: ClickPower

    [Header("Generators (Gold per second)")]
    public List<GeneratorDef> generators;

    [Header("Territory Scaling")]
    public int territoryBasePower = 100; // TerritoryBasePower
    public float territoryGrowth = 1.60f; // TerritoryPowerFactor
    public List<Sprite> territoryIcons; // Icons for each territory
    [Header("Territories (names only; power computed)")]
    public List<string> territoryNames; // Stone Age → ... → Galactic

    // GameConfig.cs
    [Header("Generators (Formula-Driven)")]
    public int generatorTiers = 6;
    public string[] generatorNames;

    [Header("Tier Formulas")]
    public double genTierBaseCost = 50;   // base cost for tier 0
    public double genTierCostGrowth = 6.0;  // cost scales by tier index

    public double genBuyGrowth = 1.15; // cost scales per owned

    [Header("Rate Formulas (Gold/sec)")]
    public double genTierBaseRate = 1;    // gps for tier 0
    public double genTierRateGrowth = 4.0;  // gps scales by tier index
    public double genPerUnitRateGrowth = 1.00; // gps scales per owned in same tier
}
