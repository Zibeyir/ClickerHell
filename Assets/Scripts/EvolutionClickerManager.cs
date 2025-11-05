using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static UnityEngine.Rendering.DebugUI.Table;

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
    public UpgradeRowUI upgradeRowGoldPrefab;      // reused for Gold/Energy multipliers
    //public Transform upgradeListGoldParent;      // parent container for multipliers (and/or header)
    public UpgradeRowUI upgradeRowEnergyPrefab;      // reused for Gold/Energy multipliers
    //public Transform upgradeListEnergyParent;

    [Header("Left Panel (Generators)")]
    public UpgradeRowUI generatorRowPrefab;    // reuse UpgradeRowUI for generators too
    public Transform generatorListParent;    // separate container under left panel for Auto Income

    [Header("Right Panel (Soldiers)")]
    public List<Sprite> soldierSpirites;
    public SoldierRowUI soldierRowPrefab;
    public Transform soldierListParent;

    [Header("Bottom (Territories)")]
    public TerritoryRowUI territoryRowPrefab;
    public Transform territoryListParent;

    [Header("Top/Bottom Text")]
    public Button clickPowerButton;
    public TextMeshProUGUI ClickxTxt;
    public TextMeshProUGUI ClickCoinTxt;
    // top-left button for Click Power
    public TextMeshProUGUI goldTxt;
    public TextMeshProUGUI energyTxt;
    public TextMeshProUGUI totalPowerTxt;

    public static int AddText;
    #region Territory Rewards Tuning
    [Header("Territory Rewards (tuning)")]
    [Tooltip("Base gold chunk per territory, exponential by index.")]
    public double rewardBaseGold = 50;

    [Tooltip("Gold growth factor per territory index (1.8–2.1 typical).")]
    public float rewardGoldGrowth = 1.9f;

    [Tooltip("Also grant this many seconds worth of current GPS (keeps rewards relevant).")]
    public float rewardGpsSeconds = 120f; // ~2 minutes of current GPS

    [Tooltip("Refund ~30% of the territory requirement as soldiers of the highest unlocked tier.")]
    [Range(0f, 1f)] public float soldierRefundFactor = 0.30f;

    [Tooltip("Optional sprinkle from the refunded bundle into lower tiers (fraction of bundle).")]
    [Range(0f, 0.5f)] public float lowerTierSprinkle = 0.10f;

    [Tooltip("Optional small Energy bonus per territory (set to 0 to disable).")]
    public double rewardEnergyBase = 0; // e.g., 10
    public float rewardEnergyGrowth = 1.5f;

    #endregion
    // ======= Runtime State =======
    public double gold;
    public static double energy;
    int clickMultiplier = 1; // reserved for future timed boosts (x2/x3/x5)

    int goldUpgradeLevel;    // Gold += 1 * (1.15^L) * Mult
    int energyUpgradeLevel;  // Energy += 1 * (1.10^L) * Mult
    public static int clickPowerLevel;     // ClickValue = 1 + L (virtual clicks)
    int VirtualClicks => 1 + clickPowerLevel;
    [Serializable]
    public class SoldierRuntime
    {
        public int count;
        public int upgradeLevel;  // reduces required clicks by 5% each level
        public float progress;
        public bool unlocked;
        public float baseClicks;
        public SoldierRowUI ui;
    }
    public List<SoldierRuntime> soldiers = new();

    [Serializable]
    public class TerritoryRuntime
    {
        public string name;
        public int index;
        public int requiredPower; // config.territoryBasePower * (territoryGrowth^i)
        public bool claimed;
        public TerritoryRowUI ui;
    }
    public List<TerritoryRuntime> territories = new();

    // Generators are fully encapsulated in this system
    public GeneratorSystem gens = new GeneratorSystem();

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
        UpdateStageSprite();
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
        if (Input.GetKeyDown(KeyCode.Z))
        {
            UnlockNextSoldier();
        }

        if (Input.GetKeyDown(KeyCode.X))
        {
            UnlockNextTerritory();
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
        int soldierIndex = Mathf.Min(i, soldiers.Count - 1);
        return SoldierPower(soldierIndex) * TargetStack(i);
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
        for (int i = 0; i < config.soldierIcons.Count; i++)
        {
            //var def = config.soldiers[i];
            var rt = new SoldierRuntime
            {
                count = PlayerPrefs.GetInt($"s_count_{i}", 0),
                upgradeLevel = PlayerPrefs.GetInt($"s_up_{i}", 0),
                progress = PlayerPrefs.GetFloat($"s_prog_{i}", 0),
                unlocked = PlayerPrefs.GetInt($"s_unlocked_{i}", i == 0 ? 1 : 0) == 1

                //unlocked = def.startsUnlocked || PlayerPrefs.GetInt($"s_unlocked_{i}", def.startsUnlocked ? 1 : 0) == 1
            };
            soldiers.Add(rt);
        }

        // Territories runtime build (formula-driven)
        territories.Clear();
        for (int i = 0; i < config.territoryIcons.Count; i++)
        {
            int req = TerritoryRequiredPower(i);
            territories.Add(new TerritoryRuntime
            {
                name = " ",
                index = i,
                requiredPower = Math.Abs(req),
                claimed = PlayerPrefs.GetInt($"t_claim_{i}", 0) == 1
            });
        }

        // Generators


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
        gens.Init(config, territories);
        gens.LoadFromPrefs();
        BuildGeneratorsUI();
    }

    void BuildUpgradesUI()
    {
        // (!upgradeListParent || !upgradeRowPrefab) return;
        //foreach (Transform c in upgradeListParent) Destroy(c.gameObject);

        // Gold Multiplier row
        //var goldRow = Instantiate(upgradeRowPrefab, upgradeListParent);
        upgradeRowGoldPrefab.type = UpgradeType.Gold;
        upgradeRowGoldPrefab.buyBtn.onClick.AddListener(() =>
        {
            BuyUpgrade(UpgradeType.Gold);
            SoundSwitcher.Instance.PlayIfIdle(SoundType.CaptureSound);

        });

        // Energy Multiplier row
        //var energyRow = Instantiate(upgradeRowPrefab, upgradeListParent);
        upgradeRowEnergyPrefab.type = UpgradeType.Energy;
        upgradeRowEnergyPrefab.buyBtn.onClick.AddListener(() =>
        {
            BuyUpgrade(UpgradeType.Energy);
            SoundSwitcher.Instance.PlayIfIdle(SoundType.CaptureSound);

        });
    }

    void BuildSoldiersUI()
    {
        if (!soldierListParent || !soldierRowPrefab) return;
        foreach (Transform c in soldierListParent) Destroy(c.gameObject);

        for (int i = 0; i < soldiers.Count; i++)
        {
            //var def = config.soldiers[i];
            var ui = Instantiate(soldierRowPrefab, soldierListParent);
            ui.soldierIndex = i;

            int idx = i;
            ui.SetButtonListener(() =>
            {
                if (!soldiers[idx].unlocked)
                    UnlockSoldier(idx);
                else
                {
                    BuySoldierUpgrade(idx);
                    SoundSwitcher.Instance.PlayIfIdle(SoundType.MainSound);
                }
                    

            });

            soldiers[i].ui = ui;
        }
    }


    void BuildTerritoriesUI()
    {
        if (!territoryListParent || !territoryRowPrefab) return;
        foreach (Transform c in territoryListParent) Destroy(c.gameObject);

        for (int i = 0; i < territories.Count; i++)
        {
            var ui = Instantiate(territoryRowPrefab, territoryListParent);
            int idx = i;
            ui.iconImg.sprite = config.territoryIcons[i];
            ui.claimBtn.onClick.AddListener(() => TryClaimTerritory(idx));
            territories[i].ui = ui;
        }
    }

    void BuildGeneratorsUI()
    {
        if (!generatorListParent || !generatorRowPrefab) return;
        // (Transform c in generatorListParent) Destroy(c.gameObject);

        for (int i = 0; i < gens.tiers.Count; i++)
        {
            //var row = Instantiate(generatorRowPrefab, generatorListParent);
            //gens.tiers[i].ui = row;

            //int idx = i;
            //row.buyBtn.onClick.AddListener(() =>
            //{
            //    if (gens.TryBuy(idx, ref gold))
            //    {
            //        RefreshGeneratorsUI();
            //        RefreshTopBars();
            //        Save();
            //    }
            //});
        }
    }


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

    int RequiredClicksFor(SoldierRuntime s)
    {
        double mult = Math.Pow(0.95, s.upgradeLevel);
        double req = Math.Abs(soldierRowPrefab.baseClicks * mult);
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
            var s = soldiers[i];

            int req = RequiredClicksFor(s);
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
        SoundSwitcher.Instance.PlayIfIdle(SoundType.MainSound);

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
        if (bigClickImage == null || config.soldierIcons == null || config.soldierIcons.Count == 0) return;

        int highest = 0;
        for (int i = 0; i < soldiers.Count; i++)
            if (soldiers[i].unlocked) highest = i;

        bigClickImage.sprite = config.soldierIcons[Mathf.Clamp(highest, 0, config.soldierIcons.Count - 1)];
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
            SoundSwitcher.Instance.PlayIfIdle(SoundType.CaptureSound);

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
        return Mathf.Abs(Mathf.RoundToInt(100f * Mathf.Pow(2.2f, i - 1)));
    }
    int GetSoldierUpgradeCost(int i)
    {
        int lvl = soldiers[i].upgradeLevel;
        return Mathf.Abs(Mathf.RoundToInt(50f * Mathf.Pow(1.55f, lvl)));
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
            SoundSwitcher.Instance.PlayIfIdle(SoundType.CaptureSound);

        }
    }
    void GrantTerritoryRewards(int territoryIndex, int requiredPowerJustClaimed)
    {
        // --- GOLD: base exponential + a chunk of your current GPS ---
        double gps = gens.TotalGPS(); // keeps reward relevant to your economy
        double baseGold = rewardBaseGold * Math.Pow(rewardGoldGrowth, territoryIndex);
        double timedGold = gps * rewardGpsSeconds;
        double rewardGold = Math.Floor(baseGold + timedGold);

        gold += rewardGold;

        // --- ENERGY (optional) ---
        if (rewardEnergyBase > 0)
        {
            double e = rewardEnergyBase * Math.Pow(rewardEnergyGrowth, territoryIndex);
            energy += Math.Floor(e);
        }
        SoundSwitcher.Instance.PlayIfIdle(SoundType.CaptureSound);

        // --- SOLDIER REFUND: give back ~30% of the requirement as units ---
        // Convert requiredPower to an approximate unit count at your strongest unlocked tier
        int highest = HighestUnlockedTier();
        int strongestPower = Mathf.Max(1, SoldierPower(highest));

        int bundleUnits = Mathf.Max(0,
            Mathf.RoundToInt(requiredPowerJustClaimed * soldierRefundFactor / strongestPower));

        if (bundleUnits > 0)
        {
            // Main refund goes to the strongest tier
            soldiers[highest].count += bundleUnits;

            // Optional sprinkle into earlier tiers (helps mixed armies)
            if (lowerTierSprinkle > 0f && highest > 0)
            {
                float each = (bundleUnits * lowerTierSprinkle) / highest;
                for (int t = 0; t < highest; t++)
                    soldiers[t].count += Mathf.RoundToInt(each);
            }
        }

        // Optionally: you could show a popup with rewardGold/bundleUnits here

        // Update UI after rewards
        RefreshTopBars();
        // Soldiers UI shows new counts
        for (int i = 0; i < soldiers.Count; i++)
        {
            var s = soldiers[i];
            if (!s.ui) continue;
            double upCost = Mathf.Abs(Mathf.RoundToInt(50f * Mathf.Pow(1.8f, s.upgradeLevel)));
            int unlockCost = (int)Math.Min(int.MaxValue,
                Math.Max(0, Math.Round(100.0 * Math.Pow(2.2, i - 1))));
            float p01 = RequiredClicksFor(s) > 0 ? s.progress / RequiredClicksFor(s) : 1f;
            s.ui.Bind(config.soldierIcons[i], s.count, p01, FormatNumber(s.unlocked ? upCost : unlockCost), s.unlocked, (s.unlocked ? upCost : unlockCost) > energy);
            s.ui.UpgradeCase(s.unlocked ? gold >= upCost : energy >= unlockCost);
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
        return Mathf.Abs(total);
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
        if (!t.claimed)
        {
            Debug.Log("TryClaimTerritory " + i);

            int totalPower = ComputeTotalPower();
            if (totalPower < t.requiredPower) return;

            int required = t.requiredPower;

            // Spend soldiers to meet the requirement
            int consumed = ConsumeSoldiersForPower(required);
            // consumed should be >= required (minimal overshoot), but we reward based on 'required'

            t.claimed = true;
            t.ui.upgradeRowUI.Claimed = true;
            // >>> NEW: grant rewards now
            GrantTerritoryRewards(i, required);
            gens.tiers[i].ui = t.ui.upgradeRowUI;

            int idx = i;
            //t.ui.claimBtn.onClick.RemoveAllListeners();
            if (gens.First(idx, ref gold))
            {
                //RefreshGeneratorsUI();
                //RefreshTopBars();
                //Save();
            }
            //t.ui.claimBtn.onClick.AddListener(() =>
            //{
            //    if (gens.TryBuy(idx, ref gold))
            //    {
            //        RefreshGeneratorsUI();
            //        RefreshTopBars();
            //        Save();
            //    }
            //});
        }
        else
        {
            Debug.Log(" _TryClaimTerritory " + i);

            t.ui.claimBtn.onClick.RemoveAllListeners();
            t.ui.claimBtn.onClick.AddListener(() =>
            {
                if (gens.TryBuy(i, ref gold))
                {
                    RefreshGeneratorsUI();
                    RefreshTopBars();
                    Save();
                }
            });
        }



        RefreshAllUI(false);
        Save();
    }


    // ================== UI Refresh ==================

    void RefreshAllUI(bool rebuildLists)
    {
        RefreshTopBars();

        if (upgradeRowGoldPrefab)
        {
            upgradeRowGoldPrefab.Bind("Gold Multiplier", goldUpgradeLevel, FormatNumber(GetGoldUpgradeCost()));
            upgradeRowGoldPrefab.buyBtn.interactable = gold >= GetGoldUpgradeCost();
        }
        if (upgradeRowEnergyPrefab)
        {
            upgradeRowEnergyPrefab.Bind("Energy Multiplier", energyUpgradeLevel, FormatNumber(GetEnergyUpgradeCost()));
            upgradeRowEnergyPrefab.buyBtn.interactable = gold >= GetEnergyUpgradeCost(); // switch to energy if desired
        }

        // Click Power button
        if (clickPowerButton)
        {
            // var txt = clickPowerButton.GetComponentInChildren<TextMeshProUGUI>();
            ClickxTxt.text = $"Click Power (x{1 + clickPowerLevel})";
            ClickCoinTxt.text = $"{GetClickUpgradeCost()}";
            //if (txt) txt.text = $"Click Power (x{1 + clickPowerLevel})\nCost {GetClickUpgradeCost()}";
            clickPowerButton.interactable = gold >= GetClickUpgradeCost();
        }

        // Soldiers
        for (int i = 0; i < soldiers.Count; i++)
        {
            var s = soldiers[i];
            if (!s.ui) continue;
            double upCost = Mathf.Abs(Mathf.RoundToInt(50f * Mathf.Pow(1.8f, s.upgradeLevel)));
            int unlockCost = (int)Math.Min(int.MaxValue,
                Math.Max(0, Math.Round(100.0 * Math.Pow(2.2, i - 1))));
            float p01 = RequiredClicksFor(s) > 0 ? s.progress / RequiredClicksFor(s) : 1f;
            s.ui.Bind(config.soldierIcons[i], s.count, p01, FormatNumber(s.unlocked ? upCost : unlockCost), s.unlocked, (s.unlocked ? upCost : unlockCost) > energy);
            s.ui.UpgradeCase(s.unlocked ? gold >= upCost : energy >= unlockCost);
        }

        // Territories
        for (int i = 0; i < territories.Count; i++)
        {
            var t = territories[i];
            t.ui.Bind(t.name, FormatNumber(t.requiredPower), t.claimed, !t.claimed && ComputeTotalPower() >= t.requiredPower);
            t.ui.claimBtn.interactable = !t.claimed && ComputeTotalPower() >= t.requiredPower;
            t.ui.upgradeRowUI.Claimed = t.claimed;
            //t.ui.claimBtn.interactable = true;

        }

        // Generators
        RefreshGeneratorsUI();
    }

    void RefreshTopBars()
    {
        if (goldTxt) goldTxt.text = ((long)Math.Floor(gold)).ToString();
        if (energyTxt) energyTxt.text = ((long)Math.Floor(energy)).ToString();
        if (totalPowerTxt) totalPowerTxt.text = "Army: " + ComputeTotalPower().ToString();
    }

    void RefreshGeneratorsUI()
    {
        for (int i = 0; i < gens.tiers.Count; i++)
        {
            var row = gens.tiers[i].ui;
            if (!row || !row.Claimed) continue;

            double rate = gens.TierRate(i);     // gps for this tier
            double next = gens.NextCost(i);     // price for next unit

            string name = $"(+" + rate.ToString("0.##") + "/s)";
            //Debug.Log("Upgrade Coin " + name);
            row.Bind(name, gens.tiers[i].count, FormatNumber(next));
            row.buyBtn.interactable = gens.CanBuy(i, gold);
        }
    }
    void UnlockNextSoldier()
    {
        for (int i = 0; i < soldiers.Count; i++)
        {
            if (!soldiers[i].unlocked)
            {
                soldiers[i].unlocked = true;
                energy += 100; // kiçik bonus
                UpdateStageSprite();
                RefreshAllUI(false);
                Save();
                Debug.Log($"Unlocked Soldier {i}");
                break;
            }
        }
    }

    void UnlockNextTerritory()
    {
        for (int i = 0; i < territories.Count; i++)
        {
            if (!territories[i].claimed)
            {
                territories[i].claimed = true;
                GrantTerritoryRewards(i, territories[i].requiredPower);
                RefreshAllUI(false);
                Save();
                Debug.Log($"Claimed Territory {i}");
                break;
            }
        }
    }

    string FormatNumber(double value)
    {
        value = Math.Floor(value);

        if (value >= 1_000_000_000_000)
            return (value / 1_000_000_000_000d).ToString("0.##") + "T";
        if (value >= 1_000_000_000)
            return (value / 1_000_000_000d).ToString("0.##") + "B";
        if (value >= 1_000_000)
            return (value / 1_000_000d).ToString("0.##") + "M";
        if (value >= 1_000)
            return (value / 1_000d).ToString("0.##") + "K";

        return value.ToString("0");
    }

    Sprite FindIcon(UpgradeType type)
    {
        foreach (var u in config.upgrades)
            if (u.type == type) return u.icon;
        return null;
    }
}
