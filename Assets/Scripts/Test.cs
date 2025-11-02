//using System;
//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.UI;
//using TMPro;

//[DisallowMultipleComponent]
//public class EvolutionClickerManager2 : MonoBehaviour
//{
//    [Header("Config")]
//    public GameConfig config;

//    [Header("Center (Big Click)")]
//    public Button bigClickButton;
//    public Image bigClickImage;

//    [Header("Left Panel (Multipliers)")]
//    public UpgradeRowUI upgradeRowGoldPrefab;
//    public UpgradeRowUI upgradeRowEnergyPrefab;

//    [Header("Left Panel (Generators)")]
//    public UpgradeRowUI generatorRowPrefab;
//    public Transform generatorListParent;

//    [Header("Right Panel (Soldiers)")]
//    public SoldierRowUI soldierRowPrefab;
//    public Transform soldierListParent;

//    [Header("Bottom (Territories)")]
//    public TerritoryRowUI territoryRowPrefab;
//    public Transform territoryListParent;

//    [Header("Top/Bottom Text")]
//    public Button clickPowerButton;
//    public TextMeshProUGUI ClickxTxt;
//    public TextMeshProUGUI ClickCoinTxt;
//    public TextMeshProUGUI goldTxt;
//    public TextMeshProUGUI energyTxt;
//    public TextMeshProUGUI totalPowerTxt;

//    [Header("Territory Rewards")]
//    public double rewardBaseGold = 50;
//    public float rewardGoldGrowth = 1.9f;
//    public float rewardGpsSeconds = 120f;
//    [Range(0f, 1f)] public float soldierRefundFactor = 0.3f;
//    [Range(0f, 0.5f)] public float lowerTierSprinkle = 0.1f;
//    public double rewardEnergyBase = 0;
//    public float rewardEnergyGrowth = 1.5f;

//    public double gold;
//    public static double energy;
//    int goldUpgradeLevel;
//    int energyUpgradeLevel;
//    public static int clickPowerLevel;
//    int clickMultiplier = 1;

//    public GeneratorSystem gens = new GeneratorSystem();

//    [Serializable]
//    public class SoldierRuntime
//    {
//        public int count;
//        public int upgradeLevel;
//        public float progress;
//        public bool unlocked;
//        public SoldierRowUI ui;
//    }
//    public List<SoldierRuntime> soldiers = new();

//    [Serializable]
//    public class TerritoryRuntime
//    {
//        public int index;
//        public int requiredPower;
//        public bool claimed;
//        public TerritoryRowUI ui;
//    }
//    public List<TerritoryRuntime> territories = new();

//    float uiRefreshTimer;
//    const float uiRefreshInterval = 0.15f;

//    void Awake()
//    {
//        if (!config) { Debug.LogError("GameConfig is not assigned."); enabled = false; return; }

//        InitState();
//        BuildUI();

//        bigClickButton?.onClick.AddListener(HandleClick);
//        clickPowerButton?.onClick.AddListener(BuyClickPower);

//        RefreshAllUI(true);
//        UpdateStageSprite();
//    }

//    void Update()
//    {
//        gens.Tick(Time.deltaTime, ref gold);
//        uiRefreshTimer += Time.deltaTime;
//        if (uiRefreshTimer >= uiRefreshInterval)
//        {
//            uiRefreshTimer = 0f;
//            RefreshTopBars();
//            RefreshGeneratorsUI();
//        }
//    }

//    // ================== Init ==================
//    void InitState()
//    {
//        gold = Math.Abs(PlayerPrefs.GetInt("gold", 0));
//        energy = Math.Abs(PlayerPrefs.GetInt("energy", 0));
//        goldUpgradeLevel = Mathf.Abs(PlayerPrefs.GetInt("goldUp", 0));
//        energyUpgradeLevel = Mathf.Abs(PlayerPrefs.GetInt("energyUp", 0));
//        clickPowerLevel = Mathf.Abs(PlayerPrefs.GetInt("clickPow", 0));

//        soldiers.Clear();
//        for (int i = 0; i < config.soldierIcons.Count; i++)
//        {
//            var s = new SoldierRuntime
//            {
//                count = Mathf.Abs(PlayerPrefs.GetInt($"s_count_{i}", 0)),
//                upgradeLevel = Mathf.Abs(PlayerPrefs.GetInt($"s_up_{i}", 0)),
//                progress = Mathf.Abs(PlayerPrefs.GetFloat($"s_prog_{i}", 0)),
//                unlocked = PlayerPrefs.GetInt($"s_unlocked_{i}", i == 0 ? 1 : 0) == 1
//            };
//            soldiers.Add(s);
//        }

//        territories.Clear();
//        for (int i = 0; i < config.territoryIcons.Count; i++)
//        {
//            int req = Mathf.Max(1, TerritoryRequiredPower(i));
//            territories.Add(new TerritoryRuntime
//            {
//                index = i,
//                requiredPower = req,
//                claimed = PlayerPrefs.GetInt($"t_claim_{i}", 0) == 1
//            });
//        }

//        //gens.Init(config, territories);
//        //gens.LoadFromPrefs();
//    }

//    // ================== Core Logic ==================
//    int SoldierPower(int tierIndex)
//    {
//        double p = Math.Abs(config.soldierBasePower * Math.Pow(config.soldierPowerGrowth, tierIndex));
//        return Mathf.Max(1, (int)Math.Round(p));
//    }

//    int TerritoryRequiredPower(int i)
//    {
//        int soldierIndex = Mathf.Min(i, soldiers.Count - 1);
//        return Mathf.Abs(SoldierPower(soldierIndex) * Mathf.RoundToInt(30f * Mathf.Pow(1.1f, i)));
//    }

//    void HandleClick()
//    {
//        int g = Mathf.Abs(GoldGainPerTapInt());
//        int e = Mathf.Abs(EnergyGainPerTapInt());
//        gold += g;
//        energy += e;

//        int virtualClicks = 1 + clickPowerLevel;
//        foreach (var s in soldiers)
//        {
//            if (!s.unlocked) continue;
//            int req = RequiredClicksFor(s);
//            s.progress += virtualClicks;
//            while (s.progress >= req)
//            {
//                s.progress -= req;
//                s.count++;
//            }
//        }

//        UpdateStageSprite();
//        RefreshAllUI(false);
//        Save();
//        SoundSwitcher.Instance.PlayIfIdle(SoundType.MainSound);
//    }

//    int RequiredClicksFor(SoldierRuntime s)
//    {
//        double mult = Math.Pow(0.95, s.upgradeLevel);
//        double req = Math.Abs(soldierRowPrefab.baseClicks * mult);
//        return Mathf.Max(1, Mathf.RoundToInt((float)req));
//    }

//    double GoldGainPerClick() => Math.Abs(config.baseGold * Math.Pow(1.25, goldUpgradeLevel));
//    double EnergyGainPerClick() => Math.Abs(config.baseEnergy * Math.Pow(1.10, energyUpgradeLevel));
//    int GoldGainPerTapInt() => Mathf.Max(1, (int)Math.Ceiling(GoldGainPerClick() * (1 + clickPowerLevel)));
//    int EnergyGainPerTapInt() => Mathf.Max(1, (int)Math.Ceiling(EnergyGainPerClick() * (1 + clickPowerLevel)));

//    // ================== UI Build ==================
//    void BuildUI()
//    {
//        BuildUpgradesUI();
//        BuildSoldiersUI();
//        BuildTerritoriesUI();
//        gens.Init(config, territories);
//        gens.LoadFromPrefs();
//        BuildGeneratorsUI();
//    }

//    void BuildUpgradesUI()
//    {
//        upgradeRowGoldPrefab.type = UpgradeType.Gold;
//        upgradeRowGoldPrefab.buyBtn.onClick.AddListener(() => BuyUpgrade(UpgradeType.Gold));
//        upgradeRowEnergyPrefab.type = UpgradeType.Energy;
//        upgradeRowEnergyPrefab.buyBtn.onClick.AddListener(() => BuyUpgrade(UpgradeType.Energy));
//    }

//    void BuildSoldiersUI()
//    {
//        foreach (Transform c in soldierListParent) Destroy(c.gameObject);
//        for (int i = 0; i < soldiers.Count; i++)
//        {
//            var ui = Instantiate(soldierRowPrefab, soldierListParent);
//            int idx = i;
//            ui.SetButtonListener(() =>
//            {
//                if (!soldiers[idx].unlocked) UnlockSoldier(idx);
//                else BuySoldierUpgrade(idx);
//            });
//            soldiers[i].ui = ui;
//        }
//    }

//    void BuildTerritoriesUI()
//    {
//        foreach (Transform c in territoryListParent) Destroy(c.gameObject);
//        for (int i = 0; i < territories.Count; i++)
//        {
//            var ui = Instantiate(territoryRowPrefab, territoryListParent);
//            int idx = i;
//            ui.iconImg.sprite = config.territoryIcons[i];
//            ui.claimBtn.onClick.AddListener(() => TryClaimTerritory(idx));
//            territories[i].ui = ui;
//        }
//    }

//    void BuildGeneratorsUI()
//    {
//        if (!generatorListParent || !generatorRowPrefab) return;
//    }

//    // ================== Gameplay Methods ==================
//    void UnlockSoldier(int i)
//    {
//        if (soldiers[i].unlocked) return;
//        int cost = Mathf.Abs(Mathf.RoundToInt(100f * Mathf.Pow(2.2f, i - 1)));
//        if (energy >= cost)
//        {

//            energy -= cost;
//            soldiers[i].unlocked = true;
//            UpdateStageSprite();
//            RefreshAllUI(false);
//            Save();
//            SoundSwitcher.Instance.PlayIfIdle(SoundType.CaptureSound);

//        }
//    }

//    void BuySoldierUpgrade(int i)
//    {
//        int cost = Mathf.Abs(Mathf.RoundToInt(50f * Mathf.Pow(1.8f, soldiers[i].upgradeLevel)));
//        if (gold >= cost)
//        {
//            gold -= cost;
//            soldiers[i].upgradeLevel++;
//            RefreshAllUI(false);
//            Save();
//        }
//    }

//    void TryClaimTerritory(int i)
//    {
//        var t = territories[i];
//        if (!t.claimed)
//        {
//            int totalPower = ComputeTotalPower();
//            if (totalPower < t.requiredPower) return;

//            int consumed = ConsumeSoldiersForPower(t.requiredPower);
//            t.claimed = true;
//            GrantTerritoryRewards(i, t.requiredPower);
//            SoundSwitcher.Instance.PlayIfIdle(SoundType.CaptureSound);

//        }
//        RefreshAllUI(false);
//        Save();
//    }

//    void GrantTerritoryRewards(int index, int requiredPower)
//    {
//        double gps = gens.TotalGPS();
//        double rewardGold = Math.Abs(rewardBaseGold * Math.Pow(rewardGoldGrowth, index) + gps * rewardGpsSeconds);
//        gold += Math.Floor(rewardGold);

//        if (rewardEnergyBase > 0)
//        {
//            double e = Math.Abs(rewardEnergyBase * Math.Pow(rewardEnergyGrowth, index));
//            energy += Math.Floor(e);
//        }
//    }

//    int ComputeTotalPower()
//    {
//        int total = 0;
//        foreach (var s in soldiers)
//            total += Mathf.Abs(s.count * SoldierPower(soldiers.IndexOf(s)));
//        return Mathf.Abs(total);
//    }

//    int ConsumeSoldiersForPower(int targetPower)
//    {
//        int remaining = Mathf.Abs(targetPower);
//        for (int i = soldiers.Count - 1; i >= 0; i--)
//        {
//            int power = Mathf.Abs(SoldierPower(i));
//            int canUse = Mathf.Min(soldiers[i].count, remaining / power);
//            soldiers[i].count -= canUse;
//            remaining -= canUse * power;
//            if (remaining <= 0) break;
//        }
//        return Mathf.Abs(targetPower - remaining);
//    }

//    // ================== Upgrades ==================
//    void BuyUpgrade(UpgradeType type)
//    {
//        switch (type)
//        {
//            case UpgradeType.Gold:
//                int goldCost = Mathf.Abs(Mathf.RoundToInt(10f * Mathf.Pow(1.7f, goldUpgradeLevel)));
//                if (gold >= goldCost)
//                {
//                    gold -= goldCost; goldUpgradeLevel++; SoundSwitcher.Instance.PlayIfIdle(SoundType.CaptureSound);
//                }
//                break;
//            case UpgradeType.Energy:
//                int energyCost = Mathf.Abs(Mathf.RoundToInt(25f * Mathf.Pow(1.6f, energyUpgradeLevel)));
//                if (gold >= energyCost)
//                {
//                    gold -= energyCost; energyUpgradeLevel++; SoundSwitcher.Instance.PlayIfIdle(SoundType.CaptureSound);
//                }
//                break;
//        }
//        RefreshAllUI(false);
//        Save();
//    }

//    void BuyClickPower()
//    {
//        int cost = Mathf.Abs(Mathf.RoundToInt(60f * Mathf.Pow(1.8f, clickPowerLevel)));
//        if (gold >= cost)
//        {
//            gold -= cost;
//            clickPowerLevel++;
//            RefreshAllUI(false);
//            Save();
//            SoundSwitcher.Instance.PlayIfIdle(SoundType.MainSound);

//        }
//    }

//    // ================== UI ==================
//    void RefreshAllUI(bool rebuildLists)
//    {
//        RefreshTopBars();

//        if (upgradeRowGoldPrefab)
//            upgradeRowGoldPrefab.Bind("Gold Multiplier", goldUpgradeLevel, FormatNumber(GetGoldUpgradeCost()));
//        if (upgradeRowEnergyPrefab)
//            upgradeRowEnergyPrefab.Bind("Energy Multiplier", energyUpgradeLevel, FormatNumber(GetEnergyUpgradeCost()));

//        ClickxTxt.text = $"Click Power (x{1 + clickPowerLevel})";
//        ClickCoinTxt.text = FormatNumber(GetClickUpgradeCost());

//        for (int i = 0; i < soldiers.Count; i++)
//        {
//            var s = soldiers[i];
//            if (!s.ui) continue;
//            double upCost = Mathf.Abs(Mathf.RoundToInt(50f * Mathf.Pow(1.8f, s.upgradeLevel)));
//            int unlockCost = (int)Math.Min(int.MaxValue,
//                Math.Max(0, Math.Round(100.0 * Math.Pow(2.2, i - 1))));
//            float p01 = RequiredClicksFor(s) > 0 ? s.progress / RequiredClicksFor(s) : 1f;
//            s.ui.Bind(config.soldierIcons[i], s.count, p01, FormatNumber(s.unlocked ? upCost : unlockCost), s.unlocked, (s.unlocked ? upCost : unlockCost) > energy);
//            s.ui.UpgradeCase(s.unlocked ? gold >= upCost : energy >= unlockCost);
//        }

//        foreach (var t in territories)
//            t.ui.Bind("", FormatNumber(t.requiredPower), t.claimed, !t.claimed && ComputeTotalPower() >= t.requiredPower);

//        RefreshGeneratorsUI();
//    }

//    void RefreshTopBars()
//    {
//        goldTxt.text = FormatNumber(gold);
//        energyTxt.text = FormatNumber(energy);
//        totalPowerTxt.text = "Army: " + FormatNumber(ComputeTotalPower());
//    }

//    void RefreshGeneratorsUI()
//    {
//        for (int i = 0; i < gens.tiers.Count; i++)
//        {
//            var row = gens.tiers[i].ui;
//            if (!row || !row.Claimed) continue;
//            double rate = Math.Abs(gens.TierRate(i));
//            double next = Math.Abs(gens.NextCost(i));
//            string name = $"(+" + FormatNumber(rate) + "/s)";
//            row.Bind(name, gens.tiers[i].count, FormatNumber(next));
//        }
//    }

//    void UpdateStageSprite()
//    {
//        if (!bigClickImage || config.soldierIcons.Count == 0) return;
//        int highest = 0;
//        for (int i = 0; i < soldiers.Count; i++)
//            if (soldiers[i].unlocked) highest = i;
//        bigClickImage.sprite = config.soldierIcons[Mathf.Clamp(highest, 0, config.soldierIcons.Count - 1)];
//    }

//    // ================== Helpers ==================
//    int GetGoldUpgradeCost() => Mathf.Abs(Mathf.RoundToInt(10f * Mathf.Pow(1.7f, goldUpgradeLevel)));
//    int GetEnergyUpgradeCost() => Mathf.Abs(Mathf.RoundToInt(25f * Mathf.Pow(1.6f, energyUpgradeLevel)));
//    int GetClickUpgradeCost() => Mathf.Abs(Mathf.RoundToInt(60f * Mathf.Pow(1.8f, clickPowerLevel)));

//    string FormatNumber(double value)
//    {
//        value = Math.Abs(Math.Floor(value));
//        if (value >= 1_000_000_000_000) return (value / 1_000_000_000_000d).ToString("0.##") + "T";
//        if (value >= 1_000_000_000) return (value / 1_000_000_000d).ToString("0.##") + "B";
//        if (value >= 1_000_000) return (value / 1_000_000d).ToString("0.##") + "M";
//        if (value >= 1_000) return (value / 1_000d).ToString("0.##") + "K";
//        return value.ToString("0");
//    }

//    void Save()
//    {
//        PlayerPrefs.SetInt("gold", (int)Math.Floor(Math.Abs(gold)));
//        PlayerPrefs.SetInt("energy", (int)Math.Floor(Math.Abs(energy)));
//        PlayerPrefs.Save();
//    }
//}
