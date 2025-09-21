using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public class EvolutionClickerManager : MonoBehaviour
{
    [Header("Config")]
    public GameConfig config;

    [Header("Center (Big Click)")]
    public Button bigClickButton;
    public Image bigClickImage;
    public Sprite[] clickStageSprites; // optional: stone → sword → gun → laser → energy blade

    [Header("Left Panel (Multipliers)")]
    public UpgradeRowUI upgradeRowPrefab;      // reused for Gold/Energy multipliers
    public Transform upgradeListParent;      // parent container for multipliers (and/or header)

    [Header("Left Panel (Generators)")]
    public UpgradeRowUI generatorRowPrefab;    // reuse UpgradeRowUI for generators too
    public Transform generatorListParent;    // separate container under left panel for Auto Income

    [Header("Right Panel (Soldiers)")]
    public SoldierRowUI soldierRowPrefab;
    public Transform soldierListParent;

    [Header("Bottom (Territories)")]
    public TerritoryRowUI territoryRowPrefab;
    public Transform territoryListParent;

    [Header("Top/Bottom Text")]
    public Button clickPowerButton;            // top-left button for Click Power
    public TextMeshProUGUI goldTxt;
    public TextMeshProUGUI energyTxt;
    public TextMeshProUGUI totalPowerTxt;

    // ======= Runtime State =======
    double gold;
    double energy;
    int clickMultiplier = 1; // reserved for future timed boosts (x2/x3/x5)

    int goldUpgradeLevel;    // Gold += 1 * (1.15^L) * Mult
    int energyUpgradeLevel;  // Energy += 1 * (1.10^L) * Mult
    int clickPowerLevel;     // ClickValue = 1 + L (virtual clicks)
    int VirtualClicks => 1 + clickPowerLevel;
    class SoldierRuntime
    {
        public int count;
        public int upgradeLevel;  // reduces required clicks by 5% each level
        public float progress;
        public bool unlocked;
        public SoldierRowUI ui;
    }
    List<SoldierRuntime> soldiers = new();

    class TerritoryRuntime
    {
        public string name;
        public int index;
        public int requiredPower; // config.territoryBasePower * (territoryGrowth^i)
        public bool claimed;
        public TerritoryRowUI ui;
    }
    List<TerritoryRuntime> territories = new();

    // Generators are fully encapsulated in this system
    GeneratorSystem gens = new GeneratorSystem();

    // (Optional) small throttler for UI refreshes during GPS tick
    float uiRefreshTimer;
    const float uiRefreshInterval = 0.15f;

    // =============================

    void Awake()
    {
        if (!config) { Debug.LogError("GameConfig is not assigned."); enabled = false; return; }

        InitState();
        BuildUI();

        bigClickButton?.onClick.AddListener(HandleClick);
        clickPowerButton?.onClick.AddListener(BuyClickPower);

        RefreshAllUI(true);
    }

    void Update()
    {
        // Continuous GPS deposit (formula-driven inside GeneratorSystem)
        gens.Tick(Time.deltaTime, ref gold);

        // Throttle UI updates slightly for performance
        uiRefreshTimer += Time.deltaTime;
        if (uiRefreshTimer >= uiRefreshInterval)
        {
            uiRefreshTimer = 0f;
            RefreshTopBars();
            RefreshGeneratorsUI(); // prices / interactable
        }
    }

    // ================== Init / Save ==================
    // How many current-tier soldiers are needed for territory i
    int TargetStack(int i)
    {
        return Mathf.RoundToInt(30f * Mathf.Pow(1.10f, i)); // base=30, growth=1.10
    }

    // Required power for territory i
    int TerritoryRequiredPower(int i)
    {
        return SoldierPower(i) * TargetStack(i);
    }
    void InitState()
    {
        // Load basic currencies/upgrades
        gold = PlayerPrefs.GetInt("gold", 0);
        energy = PlayerPrefs.GetInt("energy", 0);
        goldUpgradeLevel = PlayerPrefs.GetInt("goldUp", 0);
        energyUpgradeLevel = PlayerPrefs.GetInt("energyUp", 0);
        clickPowerLevel = PlayerPrefs.GetInt("clickPow", 0);

        // Soldiers runtime build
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

        // Territories runtime build (formula-driven)
        territories.Clear();
        for (int i = 0; i < config.territoryNames.Count; i++)
        {
            int req = TerritoryRequiredPower(i);
            territories.Add(new TerritoryRuntime
            {
                name = config.territoryNames[i],
                index = i,
                requiredPower = req,
                claimed = PlayerPrefs.GetInt($"t_claim_{i}", 0) == 1
            });
        }

        // Generators
        gens.Init(config);
        gens.LoadFromPrefs();
    }

    void Save()
    {
        PlayerPrefs.SetInt("gold", (int)Math.Floor(gold));
        PlayerPrefs.SetInt("energy", (int)Math.Floor(energy));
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
            PlayerPrefs.SetInt($"t_claim_{i}", territories[i].claimed ? 1 : 0);

        gens.SaveToPrefs();

        PlayerPrefs.Save();
    }

    // ================== UI Build ==================

    void BuildUI()
    {
        BuildUpgradesUI();
        BuildSoldiersUI();
        BuildTerritoriesUI();
        BuildGeneratorsUI();
    }

    void BuildUpgradesUI()
    {
        if (!upgradeListParent || !upgradeRowPrefab) return;
        foreach (Transform c in upgradeListParent) Destroy(c.gameObject);

        // Gold Multiplier row
        var goldRow = Instantiate(upgradeRowPrefab, upgradeListParent);
        goldRow.type = UpgradeType.Gold;
        goldRow.buyBtn.onClick.AddListener(() =>
        {
            BuyUpgrade(UpgradeType.Gold);
        });

        // Energy Multiplier row
        var energyRow = Instantiate(upgradeRowPrefab, upgradeListParent);
        energyRow.type = UpgradeType.Energy;
        energyRow.buyBtn.onClick.AddListener(() =>
        {
            BuyUpgrade(UpgradeType.Energy);
        });
    }

    void BuildSoldiersUI()
    {
        if (!soldierListParent || !soldierRowPrefab) return;
        foreach (Transform c in soldierListParent) Destroy(c.gameObject);

        for (int i = 0; i < soldiers.Count; i++)
        {
            var def = config.soldiers[i];
            var ui = Instantiate(soldierRowPrefab, soldierListParent);
            ui.soldierIndex = i;

            int idx = i;
            ui.upgradeBtn.onClick.AddListener(() => BuySoldierUpgrade(idx));
            ui.unlockBtn.onClick.AddListener(() => UnlockSoldier(idx));

            soldiers[i].ui = ui;
        }
    }

    void BuildTerritoriesUI()
    {
        if (!territoryListParent || !territoryRowPrefab) return;
        foreach (Transform c in territoryListParent) Destroy(c.gameObject);

        for (int i = 0; i < territories.Count; i++)
        {
            var ui = Instantiate(territoryRowPrefab,territoryListParent);
            int idx = i;
            ui.claimBtn.onClick.AddListener(() => TryClaimTerritory(idx));
            territories[i].ui = ui;
        }
    }

    void BuildGeneratorsUI()
    {
        if (!generatorListParent || !generatorRowPrefab) return;
        foreach (Transform c in generatorListParent) Destroy(c.gameObject);

        for (int i = 0; i < gens.tiers.Count; i++)
        {
            var row = Instantiate(generatorRowPrefab, generatorListParent);
            gens.tiers[i].ui = row;

            int idx = i;
            row.buyBtn.onClick.AddListener(() =>
            {
                if (gens.TryBuy(idx, ref gold))
                {
                    RefreshGeneratorsUI();
                    RefreshTopBars();
                    Save();
                }
            });
        }
    }

    // ================== Click / Gains ==================

    int ClickValue => 1 + clickPowerLevel; // virtual clicks

    double GoldGainPerClick()
    {
        double mult = Math.Pow(1.25, goldUpgradeLevel);
        return config.baseGold * mult * clickMultiplier;
    }

    double EnergyGainPerClick()
    {
        double mult = Math.Pow(1.10, energyUpgradeLevel);
        return config.baseEnergy * mult * clickMultiplier;
    }

    int RequiredClicksFor(int soldierIndex)
    {
        var def = config.soldiers[soldierIndex];
        double mult = Math.Pow(0.95, soldiers[soldierIndex].upgradeLevel);
        double req = def.baseClicks * mult;
        return Mathf.Max(1, Mathf.RoundToInt((float)req));
    }

    public void HandleClick()
    {
        int g = GoldGainPerTapInt();
        int e = EnergyGainPerTapInt();
        

        gold += g;
        energy += e;
        int virtualClicks = VirtualClicks;
        for (int i = 0; i < soldiers.Count; i++)
        {
            var rt = soldiers[i];
            if (!rt.unlocked) continue;

            int req = RequiredClicksFor(i);
            rt.progress += virtualClicks;

            while (rt.progress >= req)
            {
                rt.progress -= req;
                rt.count += 1;
            }
        }

        UpdateStageSprite();
        RefreshAllUI(false);
        Save();
    }

    int GoldGainPerTapInt()
    {
        // Your multiplier formula × virtual clicks, then round UP so it feels immediate.
        double v = GoldGainPerClick() * VirtualClicks;
        return Math.Max(1, (int)Math.Ceiling(v));
    }

    int EnergyGainPerTapInt()
    {
        double v = EnergyGainPerClick() * VirtualClicks;
        return Math.Max(1, (int)Math.Ceiling(v));
    }
    void UpdateStageSprite()
    {
        if (bigClickImage == null || clickStageSprites == null || clickStageSprites.Length == 0) return;

        int highest = 0;
        for (int i = 0; i < soldiers.Count; i++)
            if (soldiers[i].unlocked) highest = i;

        bigClickImage.sprite = clickStageSprites[Mathf.Clamp(highest, 0, clickStageSprites.Length - 1)];
    }

    // ================== Upgrades ==================

    int GetGoldUpgradeCost() => Mathf.RoundToInt(10f * Mathf.Pow(1.7f, goldUpgradeLevel));
    int GetEnergyUpgradeCost() => Mathf.RoundToInt(25f * Mathf.Pow(1.6f, energyUpgradeLevel));
    int GetClickUpgradeCost() => Mathf.RoundToInt(60f * Mathf.Pow(1.8f, clickPowerLevel));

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
                    // Design choice: pay with GOLD. If you prefer ENERGY, change "gold"→"energy".
                    if (gold >= cost)
                    {
                        gold -= cost;
                        energyUpgradeLevel++;
                    }
                    break;
                }
        }
        RefreshAllUI(false);
        Save();
    }
    // Highest unlocked soldier tier (for era boost)
    int HighestUnlockedTier()
    {
        int highest = 0;
        for (int i = 0; i < soldiers.Count; i++)
            if (soldiers[i].unlocked) highest = i;
        return highest;
    }

    // Formula power for a given soldier tier
    int SoldierPower(int tierIndex)
    {
        // Base exponential growth per tier
        double p = config.soldierBasePower * Math.Pow(config.soldierPowerGrowth, tierIndex);

        // Optional era-wide buff: earlier tiers scale a bit as you progress
        if (config.applyEraBoost)
        {
            int era = HighestUnlockedTier();
            p *= Math.Pow(1.0 + config.eraBoostPerTier, era);
        }
        // Always at least 1
        return Math.Max(1, (int)Math.Round(p));
    }
    public void BuyClickPower()
    {
        int cost = GetClickUpgradeCost();
        if (gold >= cost)
        {
            gold -= cost;
            clickPowerLevel++;
            RefreshAllUI(false);
            Save();
        }
    }

    // ================== Soldiers ==================

    int GetSoldierUnlockCost(int i)
    {
        // i = evolution order in config.soldiers
        if (i <= 0) return 0;
        return Mathf.RoundToInt(100f * Mathf.Pow(2.2f,i-1));
    }
    int GetSoldierUpgradeCost(int i)
    {
        int lvl = soldiers[i].upgradeLevel;
        return Mathf.RoundToInt(50f * Mathf.Pow(1.55f, lvl));
    }
    void UnlockSoldier(int i)
    {
        if (soldiers[i].unlocked) return;
        int cost = GetSoldierUnlockCost(i);
        if (energy >= cost)
        {
            energy -= cost;
            soldiers[i].unlocked = true;
            UpdateStageSprite();
            RefreshAllUI(false);
            Save();
        }
    }

    void BuySoldierUpgrade(int i)
    {
        int cost = Mathf.RoundToInt(50f * Mathf.Pow(1.8f, soldiers[i].upgradeLevel));
        if (gold >= cost)
        {
            gold -= cost;
            soldiers[i].upgradeLevel++;
            RefreshAllUI(false);
            Save();
        }
    }

    int ComputeTotalPower()
    {
        int total = 0;
        for (int i = 0; i < soldiers.Count; i++)
            total += soldiers[i].count * SoldierPower(i);
        return total;
    }

    // Consume soldiers totaling targetPower (exact if possible; else minimal overshoot)
    int ConsumeSoldiersForPower(int targetPower)
    {
        var counts = new int[soldiers.Count];
        var powers = new int[soldiers.Count];
        for (int i = 0; i < soldiers.Count; i++)
        {
            counts[i] = soldiers[i].count;
            powers[i] = SoldierPower(i);
        }

        int remaining = targetPower;
        var take = new int[soldiers.Count];

        // sort indices by power desc for greedy bulk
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

        if (remaining == 0)
        {
            int consumed = 0;
            for (int i = 0; i < soldiers.Count; i++)
            {
                soldiers[i].count -= take[i];
                consumed += take[i] * powers[i];
            }
            return consumed; // exact
        }

        // minimal overshoot top-up: ascend by power and add one at a time
        order.Sort((a, b) => powers[a].CompareTo(powers[b])); // power asc
        int bestOvershoot = int.MaxValue;
        int[] bestTake = null;

        void TryCommitIfBetter()
        {
            int overshoot = -remaining; // remaining <= 0
            if (overshoot >= 0 && overshoot < bestOvershoot)
            {
                bestOvershoot = overshoot;
                bestTake = (int[])take.Clone();
            }
        }

        int safety = 10000;
        while (remaining > 0 && safety-- > 0)
        {
            bool tookOne = false;
            foreach (int idx in order)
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
            if (!tookOne) break; // no more soldiers available
        }

        if (bestTake == null)
        {
            // Could not cover — consume what we chose so far (less than target)
            int consumed = 0;
            for (int i = 0; i < soldiers.Count; i++)
            {
                int t = Mathf.Min(counts[i], take[i]);
                soldiers[i].count -= t;
                consumed += t * powers[i];
            }
            return consumed;
        }
        else
        {
            // Commit minimal overshoot solution
            int consumed = 0;
            for (int i = 0; i < soldiers.Count; i++)
            {
                soldiers[i].count -= bestTake[i];
                consumed += bestTake[i] * powers[i];
            }
            return consumed; // >= targetPower
        }
    }

    // ================== Territories ==================

    void TryClaimTerritory(int i)
    {
        var t = territories[i];
        if (t.claimed) return;

        int totalPower = ComputeTotalPower();
        if (totalPower < t.requiredPower) return;

        // Spend soldiers to meet the requirement
        int consumed = ConsumeSoldiersForPower(t.requiredPower);
        // (Optional) You can log overshoot if consumed > requiredPower

        t.claimed = true;

        RefreshAllUI(false);
        Save();
    }

    // ================== UI Refresh ==================

    void RefreshAllUI(bool rebuildLists)
    {
        RefreshTopBars();

        // Multipliers
        if (upgradeListParent)
        {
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
                    row.buyBtn.interactable = gold >= GetEnergyUpgradeCost(); // switch to energy if desired
                }
            }
        }

        // Click Power button
        if (clickPowerButton)
        {
            var txt = clickPowerButton.GetComponentInChildren<TextMeshProUGUI>();
            if (txt) txt.text = $"Click Power (x{1 + clickPowerLevel})\nCost {GetClickUpgradeCost()}";
            clickPowerButton.interactable = gold >= GetClickUpgradeCost();
        }

        // Soldiers
        for (int i = 0; i < soldiers.Count; i++)
        {
            var def = config.soldiers[i];
            var rt = soldiers[i];
            var ui = rt.ui;
            if (!ui) continue;

            int req = RequiredClicksFor(i);
            float p01 = req > 0 ? (rt.progress / req) : 1f;
            int upCost = Mathf.RoundToInt(50f * Mathf.Pow(1.8f, rt.upgradeLevel));
            int unlockCost = GetSoldierUnlockCost(i);

            ui.Bind(def.soldierName, def.icon, rt.count, p01, upCost);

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

        // Territories
        for (int i = 0; i < territories.Count; i++)
        {
            var t = territories[i];
            t.ui.Bind(t.name, t.requiredPower, t.claimed);
            t.ui.claimBtn.interactable = !t.claimed && ComputeTotalPower() >= t.requiredPower;
        }

        // Generators
        RefreshGeneratorsUI();
    }

    void RefreshTopBars()
    {
        if (goldTxt) goldTxt.text = ((long)Math.Floor(gold)).ToString();
        if (energyTxt) energyTxt.text = ((long)Math.Floor(energy)).ToString();
        if (totalPowerTxt) totalPowerTxt.text = ComputeTotalPower().ToString();
    }

    void RefreshGeneratorsUI()
    {
        for (int i = 0; i < gens.tiers.Count; i++)
        {
            var row = gens.tiers[i].ui;
            if (!row) continue;

            double rate = gens.TierRate(i);     // gps for this tier
            double next = gens.NextCost(i);     // price for next unit

            string name = $"{gens.GetTierName(i)} (+" + rate.ToString("0.##") + "/s)";
            row.Bind(name, null, gens.tiers[i].count, (int)Math.Ceiling(next));
            row.buyBtn.interactable = gens.CanBuy(i, gold);
        }
    }

    Sprite FindIcon(UpgradeType type)
    {
        foreach (var u in config.upgrades)
            if (u.type == type) return u.icon;
        return null;
    }
}