using UnityEngine;

[CreateAssetMenu(menuName = "Evolution Army Clicker/Soldier")]
public class SoldierDef : ScriptableObject
{
    [Header("Identity")]
    public string soldierName;                 // e.g., "Caveman"
    public Sprite icon;

    [Header("Progress / Power")]
    public int baseClicks = 10;               // BaseClicks[i]
    public int power = 1;                     // SoldierPower[i]

    [Header("Unlock")]
    public bool startsUnlocked;               // true for Caveman
    public int index;                         // 0..N-1 – used in UnlockCost formula

    /// UnlockCost[i] = 50 × (i ^ 2.2)
    public int GetUnlockCost()
    {
        if (startsUnlocked || index <= 0) return 0;
        double cost = 50.0 * Mathf.Pow(index, 2.2f);
        return Mathf.RoundToInt((float)cost);
    }
}
