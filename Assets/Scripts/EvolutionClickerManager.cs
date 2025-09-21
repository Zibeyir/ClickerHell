using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvolutionClickerManager : MonoBehaviour
{
    [Header("Config & Prefabs")]
    public GameConfig config;

    [Tooltip("Parent under Center for the big click button sprite swap.")]
    public Button bigClickButton;
    public Image bigClickImage;           // assign evolving art if desired

    [Header("Prefabs + Parents")]
    public SoldierRowUI soldierRowPrefab;
    public Transform soldierListParent;   // Right panel content
    public UpgradeRowUI upgradeRowPrefab;
    public Transform upgradeListParent;   // Left panel content
    public TerritoryRowUI territoryRowPrefab;
    public TerritoryRowUI territoryareas;
    public Transform territoryListParent; // Bottom content

    [Header("Top/Bottom UI")]
    public Button clickPowerButton;       // Top-left button (also represented in upgrades list if you want)
    public TextMeshProUGUI goldTxt;
    public TextMeshProUGUI energyTxt;
    public TextMeshProUGUI totalPowerTxt;

    [Header("Stages (optional visuals)")]
    public Sprite[] clickStageSprites;    // stone → sword → gun → laser → energy blade

    // ===== Runtime State =====
    float gold;
    float energy;
    int clickMultiplier = 1; // x1 by default, buffs can change this via public API if you add boosts

    // Upgrades
    public int goldUpgradeLevel;    // affects Gold += 1 * (1.15^level) * ClickMultiplier
    public int energyUpgradeLevel;  // affects Energy += 1 * (1.10^level) * ClickMultiplier
    public int clickPowerLevel;     // ClickValue = 1 + level

    // Soldiers
    class SoldierRuntime
    {
        public int count;
        public int upgradeLevel;  // reduces RequiredClicks by 5% per level
        public float progress;
        public bool unlocked;
        public SoldierRowUI ui;
    }
    List<SoldierRuntime> soldiers = new();

    // Territories
    class TerritoryRuntime
    {
        public string name;
        public int index;
        public int requiredPower; // 100 × (1.25^i)
        public bool claimed;
        public TerritoryRowUI ui;
    }
    List<TerritoryRuntime> territories = new();

    // =========================

    void Awake()
    {
        InitState();
        BuildUI();
        RefreshAllUI();
        bigClickButton.onClick.AddListener(HandleClick);
        clickPowerButton.onClick.AddListener(BuyClickPower);
    }

    void InitState()
    {
        // Load (simple PlayerPrefs save system – expand as needed)
        gold = PlayerPrefs.GetInt("gold", 0);
        energy = PlayerPrefs.GetInt("energy", 0);
        goldUpgradeLevel = PlayerPrefs.GetInt("goldUp", 0);
        energyUpgradeLevel = PlayerPrefs.GetInt("energyUp", 0);
        clickPowerLevel = PlayerPrefs.GetInt("clickPow", 0);

        soldiers.Clear();
        for (int i = 0; i < config.soldiers.Count; i++)
        {
            var def = config.soldiers[i];
            var rt = new SoldierRuntime
            {
                count = PlayerPrefs.GetInt($"s_count_{i}", 0),
                upgradeLevel = PlayerPrefs.GetInt($"s_up_{i}", 0),
                progress = PlayerPrefs.GetFloat($"s_prog_{i}", 0),
                unlocked = def.startsUnlocked || PlayerPrefs.GetInt($"s_unlocked_{i}", def.startsUnlocked ? 1 : 0) == 1
            };
            soldiers.Add(rt);
        }

        territories.Clear();
        for (int i = 0; i < config.territoryNames.Count; i++)
        {
            int req = Mathf.RoundToInt(config.territoryBasePower*Mathf.Pow(config.territoryGrowth,i));
            territories.Add(new TerritoryRuntime
            {
                name = config.territoryNames[i],
                index = i,
                requiredPower = req,
                claimed = PlayerPrefs.GetInt($"t_claim_{i}", 0) == 1
            });
        }
    }

    void BuildUI()
    {
        // Upgrades list (Left). We'll include Gold + Energy here. Click Power is the top-left button.
        foreach (Transform c in upgradeListParent) Destroy(c.gameObject);
        foreach (var up in config.upgrades)
        {
            if (up.type == UpgradeType.ClickPower) continue; // handled by separate button
            var ui = Instantiate(upgradeRowPrefab, upgradeListParent);
            ui.type = up.type;
            ui.buyBtn.onClick.AddListener(() => BuyUpgrade(ui.type));
            // We'll bind values in RefreshAllUI
        }

        // Soldiers list (Right)
        foreach (Transform c in soldierListParent) Destroy(c.gameObject);
        for (int i = 0; i < config.soldiers.Count; i++)
        {
            var def = config.soldiers[i];
            var ui = Instantiate(soldierRowPrefab, soldierListParent);
            ui.soldierIndex = i;

            int idx = i; // capture
            ui.upgradeBtn.onClick.AddListener(() => BuySoldierUpgrade(idx));
            ui.unlockBtn.onClick.AddListener(() => UnlockSoldier(idx));

            soldiers[i].ui = ui;
        }

        // Territories list (Bottom)
        foreach (Transform c in territoryListParent) Destroy(c.gameObject);
        for (int i = 0; i < territories.Count; i++)
        {
            var t = territories[i];
            var ui = Instantiate(territoryRowPrefab, territoryListParent);
            int idx = i;
            ui.claimBtn.onClick.AddListener(() => TryClaimTerritory(idx));
            t.ui = ui;
        }
    }

    // ========================= CLICK / GAIN LOGIC =========================

    int ClickValue => 1 + clickPowerLevel;

    float GoldGainPerClick()
    {
        double mult = Math.Pow(1.15, goldUpgradeLevel);
        Debug.Log($"GoldGainPerClick: base {(float)(config.baseGold * mult * clickMultiplier)} * mult {mult} * clickMult {clickMultiplier}");
        return (float)(config.baseGold * mult * clickMultiplier);
    }

    float EnergyGainPerClick()
    {
        double mult = Math.Pow(1.10, energyUpgradeLevel);
        return (float)(config.baseEnergy * mult * clickMultiplier);
    }



    public void HandleClick()
    {
        int virtualClicks = 1 + clickPowerLevel;
        // 1) Resources
        gold += Mathf.RoundToInt(GoldGainPerClick()* virtualClicks);
        energy += Mathf.RoundToInt(EnergyGainPerClick()* virtualClicks);

        // 2) Soldier progresses
        for (int i = 0; i < soldiers.Count; i++)
        {
            var rt = soldiers[i];
            if (!rt.unlocked) continue;

            int req = RequiredClicksFor(i);
            rt.progress += ClickValue;
            if (rt.progress >= req)
            {
                rt.progress -= req;
                rt.count += 1;
            }
        }

        // 3) Update visuals / stage sprite (optional)
        UpdateStageSprite();

        RefreshAllUI();
        Save();
    }
    //int RequiredClicksFor(int soldierIndex)
    //{
    //    var def = config.soldiers[soldierIndex];
    //    double mult = Math.Pow(0.95, soldiers[soldierIndex].upgradeLevel);
    //    double req = def.baseClicks * mult;
    //    return Mathf.Max(1, Mathf.RoundToInt((float)req));
    //}
    int RequiredClicksFor(int soldierIndex)
    {
        var def = config.soldiers[soldierIndex];
        double mult = Math.Pow(0.95, soldiers[soldierIndex].upgradeLevel);
        double req = def.baseClicks * mult;
        return Mathf.Max(1, Mathf.RoundToInt((float)req));
    }
    void UpdateStageSprite()
    {
        if (clickStageSprites == null || clickStageSprites.Length == 0 || bigClickImage == null) return;

        // Use highest unlocked soldier to choose stage
        int highest = 0;
        for (int i = 0; i < soldiers.Count; i++)
            if (soldiers[i].unlocked) highest = i;

        bigClickImage.sprite = clickStageSprites[Mathf.Clamp(highest, 0, clickStageSprites.Length - 1)];
    }

    // ========================= UPGRADES =========================

    // Costs per your formulas:
    // GoldUpgradeCost   = 10 × (1.7^Level)
    // EnergyUpgradeCost = 25 × (1.6^Level)
    // ClickUpgradeCost  = 100 × (2^Level)

    int GetGoldUpgradeCost() => Mathf.RoundToInt(10f * Mathf.Pow(1.7f, goldUpgradeLevel));
    int GetEnergyUpgradeCost() => Mathf.RoundToInt(25f * Mathf.Pow(1.6f, energyUpgradeLevel));
    int GetClickUpgradeCost() => Mathf.RoundToInt(100f * Mathf.Pow(2f, clickPowerLevel));

    public void BuyUpgrade(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.Gold:
                {
                    int cost = GetGoldUpgradeCost();
                    if (gold >= cost)
                    {
                        gold -= cost;
                        goldUpgradeLevel++;
                    }
                    break;
                }
            case UpgradeType.Energy:
                {
                    int cost = GetEnergyUpgradeCost();
                    if (gold >= cost) // Design says Energy upgrades are purchased with energy or gold?
                    {
                        // Your brief says “upgrades purchased with energy” only for Soldier unlocks; 
                        // Energy Upgrade costs usually paid with GOLD in idle/clickers.
                        // If you want to pay with ENERGY instead, swap 'gold' with 'energy' here.
                        gold -= cost;
                        energyUpgradeLevel++;
                    }
                    break;
                }
        }
        RefreshAllUI();
        Save();
    }

    public void BuyClickPower()
    {
        int cost = GetClickUpgradeCost();
        if (gold >= cost)
        {
            gold -= cost;
            clickPowerLevel++;
            RefreshAllUI();
            Save();
        }
    }

    // ========================= SOLDIERS =========================

    void UnlockSoldier(int i)
    {
        var def = config.soldiers[i];
        int cost = GetSoldierUnlockCost(i);
        if (soldiers[i].unlocked) return;
        if (energy >= cost)
        {
            energy -= cost;
            soldiers[i].unlocked = true;
            RefreshAllUI();
            Save();
        }
    }

    /// Tries to remove soldiers whose total power equals `targetPower`.
    /// Returns the exact power consumed (== targetPower if possible; otherwise the
    /// smallest possible >= targetPower), and mutates soldier counts accordingly.
    int ConsumeSoldiersForPower(int targetPower)
    {
        // Make a local snapshot we can modify while searching
        var counts = new int[soldiers.Count];
        var powers = new int[soldiers.Count];
        for (int i = 0; i < soldiers.Count; i++)
        {
            counts[i] = soldiers[i].count;
            powers[i] = config.soldiers[i].power;
        }

        // First pass: greedy from highest power to reduce the bulk quickly
        int remaining = targetPower;
        var take = new int[soldiers.Count];

        // indices sorted by power desc
        List<int> order = new List<int>();
        for (int i = 0; i < powers.Length; i++) order.Add(i);
        order.Sort((a, b) => powers[b].CompareTo(powers[a]));

        foreach (int idx in order)
        {
            if (remaining <= 0) break;
            if (counts[idx] <= 0) continue;

            int canTake = Mathf.Min(counts[idx], remaining / powers[idx]);
            if (canTake > 0)
            {
                take[idx] += canTake;
                remaining -= canTake * powers[idx];
            }
        }

        // If we hit exact, commit
        if (remaining == 0)
        {
            int consumed = 0;
            for (int i = 0; i < soldiers.Count; i++)
            {
                soldiers[i].count -= take[i];
                consumed += take[i] * powers[i];
            }
            return consumed; // == targetPower
        }

        // Not exact yet. We need to cover the leftover.
        // Strategy: try to add the minimal extra by taking additional units,
        // starting from the smallest power upwards to minimize overshoot.
        // This is fast and near-optimal for small type counts (we have ~7).
        order.Sort((a, b) => powers[a].CompareTo(powers[b])); // power asc

        int bestOvershoot = int.MaxValue;
        int[] bestTake = null;

        // Bounded search: try adding up to a few of the smallest units
        // We’ll iteratively add one unit at a time until we cover the remaining.
        // (This behaves like coin-change with limited coins.)
        void TryCommitIfBetter()
        {
            int overshoot = -remaining; // remaining <= 0 => overshoot >= 0
            if (overshoot >= 0 && overshoot < bestOvershoot)
            {
                bestOvershoot = overshoot;
                bestTake = (int[])take.Clone();
            }
        }

        // We already did a greedy bulk. Now top-up.
        // Simple loop: while remaining > 0, try to take the cheapest available unit that exists.
        // If no unit exists to cover remaining directly, we still pick the smallest available to push remaining below 0.
        int safeGuard = 10000; // prevent infinite loops in pathological cases
        while (remaining > 0 && safeGuard-- > 0)
        {
            bool tookOne = false;
            foreach (int idx in order) // ascending powers
            {
                if (counts[idx] - take[idx] > 0)
                {
                    take[idx] += 1;
                    remaining -= powers[idx];
                    tookOne = true;
                    if (remaining <= 0) TryCommitIfBetter();
                    break;
                }
            }
            if (!tookOne) break; // no more soldiers to take
        }

        if (bestTake == null)
        {
            // Could not cover (not enough soldiers). Consume everything we can.
            int consumed = 0;
            for (int i = 0; i < soldiers.Count; i++)
            {
                int t = Mathf.Min(counts[i], take[i]);
                soldiers[i].count -= t;
                consumed += t * powers[i];
            }
            return consumed; // < targetPower
        }
        else
        {
            // Commit best solution (exact or minimal overshoot)
            int consumed = 0;
            for (int i = 0; i < soldiers.Count; i++)
            {
                soldiers[i].count -= bestTake[i];
                consumed += bestTake[i] * powers[i];
            }
            return consumed; // >= targetPower, minimal overshoot found
        }
    }

    int GetSoldierUnlockCost(int i)
    {
        if(i<=0) return 0;
        return Mathf.RoundToInt(50f * Mathf.Pow(i, 2.2f));
    }
    void BuySoldierUpgrade(int i)
    {
        int cost = Mathf.RoundToInt(50f * Mathf.Pow(1.8f, soldiers[i].upgradeLevel)); // SoldierUpgradeCost[i]
        if (gold >= cost)
        {
            gold -= cost;
            soldiers[i].upgradeLevel++;
            RefreshAllUI();
            Save();
        }
    }

    int ComputeTotalPower()
    {
        int total = 0;
        for (int i = 0; i < soldiers.Count; i++)
        {
            total += soldiers[i].count * config.soldiers[i].power;
        }
        return total;
    }

    // ========================= TERRITORIES =========================

    void TryClaimTerritory(int i)
    {
        var t = territories[i];
        if (t.claimed) return;

        int totalPower = ComputeTotalPower();
        if (totalPower < t.requiredPower) return;
       int consumed = ConsumeSoldiersForPower(t.requiredPower);
        if (consumed >= t.requiredPower)
        {
            t.claimed = true;
            RefreshAllUI();
            Save();
        }
    }

    // ========================= UI =========================

    void RefreshAllUI()
    {
        // Top bars
        goldTxt.text = "Gold "+gold.ToString();
        energyTxt.text = "Energy "+energy.ToString();
        totalPowerTxt.text = "Total power "+ComputeTotalPower().ToString();

        // Upgrades (left)
        foreach (Transform c in upgradeListParent)
        {
            var row = c.GetComponent<UpgradeRowUI>();
            if (!row) continue;
            if (row.type == UpgradeType.Gold)
            {
                row.Bind("Gold Multiplier", FindIcon(UpgradeType.Gold), goldUpgradeLevel, GetGoldUpgradeCost());
                row.buyBtn.interactable = gold >= GetGoldUpgradeCost();
            }
            else if (row.type == UpgradeType.Energy)
            {
                row.Bind("Energy Multiplier", FindIcon(UpgradeType.Energy), energyUpgradeLevel, GetEnergyUpgradeCost());
                row.buyBtn.interactable = gold >= GetEnergyUpgradeCost(); // swap to energy>= if you want
            }
        }

        // Click Power button (top-left)
        if (clickPowerButton != null)
        {
            var txt = clickPowerButton.GetComponentInChildren<TextMeshProUGUI>();
            if (txt) txt.text = $"Click Power (Lv {1+clickPowerLevel})\nCost {GetClickUpgradeCost()}";
            clickPowerButton.interactable = gold >= GetClickUpgradeCost();
        }

        // Soldiers (right)
        for (int i = 0; i < soldiers.Count; i++)
        {
            var def = config.soldiers[i];
            var rt = soldiers[i];
            var ui = rt.ui;
            if (!ui) continue;

            int req = RequiredClicksFor(i);
            float p01 = req > 0 ? (rt.progress / req) : 1f;
            int upCost = Mathf.RoundToInt(50f * Mathf.Pow(1.8f, rt.upgradeLevel));

            ui.Bind(def.soldierName, def.icon, rt.count, p01, upCost);
            int unlockCost = GetSoldierUnlockCost(i);
            if (!rt.unlocked)
            {
                ui.SetLocked(unlockCost);
                ui.unlockBtn.interactable = energy >= unlockCost;
            }
            else
            {
                ui.SetUnlocked();
                ui.upgradeBtn.interactable = gold >= upCost;
            }
        }

        // Territories (bottom)
        for (int i = 0; i < territories.Count; i++)
        {
            var t = territories[i];
            t.ui.Bind(t.name, t.requiredPower, t.claimed);
            t.ui.claimBtn.interactable = !t.claimed && ComputeTotalPower() >= t.requiredPower;
        }
    }

    Sprite FindIcon(UpgradeType type)
    {
        foreach (var u in config.upgrades)
            if (u.type == type) return u.icon;
        return null;
    }

    void Save()
    {
        PlayerPrefs.SetFloat("gold", gold);
        PlayerPrefs.SetFloat("energy", energy);
        PlayerPrefs.SetInt("goldUp", goldUpgradeLevel);
        PlayerPrefs.SetInt("energyUp", energyUpgradeLevel);
        PlayerPrefs.SetInt("clickPow", clickPowerLevel);

        for (int i = 0; i < soldiers.Count; i++)
        {
            PlayerPrefs.SetInt($"s_count_{i}", soldiers[i].count);
            PlayerPrefs.SetInt($"s_up_{i}", soldiers[i].upgradeLevel);
            PlayerPrefs.SetFloat($"s_prog_{i}", soldiers[i].progress);
            PlayerPrefs.SetInt($"s_unlocked_{i}", soldiers[i].unlocked ? 1 : 0);
        }
        for (int i = 0; i < territories.Count; i++)
        {
            PlayerPrefs.SetInt($"t_claim_{i}", territories[i].claimed ? 1 : 0);
        }
        PlayerPrefs.Save();
    }
}
