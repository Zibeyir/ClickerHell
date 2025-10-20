using UnityEngine;

[CreateAssetMenu(menuName = "Evolution Army Clicker/Generator")]
public class GeneratorDef : ScriptableObject
{
    public string generatorName;     // e.g., "Miner", "Camp", "Factory"
    public Sprite icon;

    [Header("Economy")]
    public double baseCost = 50;     // first buy
    public double costGrowth = 1.15; // each purchase costs more
    public double baseRate = 1;      // gold per second for first unit
    public double rateGrowth = 1.00; // 1.00 = linear per unit; >1 adds compounding per unit
}