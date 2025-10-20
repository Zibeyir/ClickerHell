using UnityEngine;

[CreateAssetMenu(menuName = "Evolution Army Clicker/Soldier")]
public class SoldierDef : ScriptableObject
{
    [Header("Identity")]
    public string soldierName;                 // e.g., "Caveman"
    public Sprite icon;

    //[Header("Progress / Power")]
    //public int baseClicks = 10;               // BaseClicks[i]
    //public int power = 1;                     // SoldierPower[i]

    //[Header("Unlock")]
    //public bool startsUnlocked;               // true for Caveman
    //public int index;                         // 0..N-1 – used in UnlockCost formula

}
