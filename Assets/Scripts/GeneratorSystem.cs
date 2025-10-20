using System;
using System.Collections.Generic;
using UnityEngine;
using static EvolutionClickerManager;

[Serializable]
public class GeneratorSystem
{
    [Serializable]
    public class TierRuntime
    {
        public int count;               // how many owned
        public UpgradeRowUI ui; // optional UI hook (set by manager)
    }

    public List<TierRuntime> tiers = new();
    double gpsAccum;                    // fractional gold buffer

    // Cached pointers
    GameConfig cfg;

    // ---------- Lifecycle ----------
    public void Init(GameConfig config, List<TerritoryRuntime> territoryRuntimes)
    {
        cfg = config;
        tiers.Clear();
        int n = Mathf.Max(0, cfg.generatorTiers);
        for (int i = 0; i < n; i++)
            tiers.Add(new TierRuntime { count = 0, ui = territoryRuntimes[i].ui.upgradeRowUI });
        gpsAccum = 0;
    }

    public void LoadFromPrefs(string keyPrefix = "gen_")
    {
        for (int i = 0; i < tiers.Count; i++)
            tiers[i].count = PlayerPrefs.GetInt($"{keyPrefix}cnt_{i}", 0);
    }

    public void SaveToPrefs(string keyPrefix = "gen_")
    {
        for (int i = 0; i < tiers.Count; i++)
            PlayerPrefs.SetInt($"{keyPrefix}cnt_{i}", tiers[i].count);
    }

    // ---------- Naming ----------
    public string GetTierName(int i)
    {
        if (cfg.generatorNames != null && i < cfg.generatorNames.Length &&
            !string.IsNullOrEmpty(cfg.generatorNames[i]))
            return cfg.generatorNames[i];
        return $"Camp {i + 1}";
    }

    // ---------- Formulas ----------
    public double BaseCost(int i)
    {
        return cfg.genTierBaseCost * Math.Pow(cfg.genTierCostGrowth, i);
    }

    public double NextCost(int i)
    {
        int owned = tiers[i].count;
        return BaseCost(i) * Math.Pow(cfg.genBuyGrowth, owned);
    }

    public double BaseRate(int i)
    {
        return cfg.genTierBaseRate * Math.Pow(cfg.genTierRateGrowth, i);
    }

    public double TierRate(int i)
    {
        int n = tiers[i].count;
        if (n <= 0) return 0.0;

        double u0 = BaseRate(i);
        double r = cfg.genPerUnitRateGrowth;

        if (Math.Abs(r - 1.0) < 1e-9)  // linear sum
            return u0 * n;

        // geometric sum u0 * (1 + r + ... + r^(n-1))
        return u0 * (Math.Pow(r, n) - 1.0) / (r - 1.0);
    }

    public double TotalGPS()
    {
        double gps = 0.0;
        for (int i = 0; i < tiers.Count; i++)
            gps += TierRate(i);
        return gps;
    }

    // ---------- Economy ops ----------
    public bool CanBuy(int i, double gold) => gold >= NextCost(i);

    public bool TryBuy(int i, ref double gold)
    {
        double cost = NextCost(i);
        if (gold < cost) return false;
        gold -= cost;
        tiers[i].count++;
        return true;
    }
    public bool First(int i, ref double gold)
    {
        double cost = NextCost(i);
        
        tiers[i].count++;
        return true;
    }
    // ---------- Ticking (auto income) ----------
    // Adds GPS * deltaTime into gold using an integer deposit buffer.
    public void Tick(double deltaTime, ref double gold)
    {
        double gps = TotalGPS();
        if (gps <= 0) return;

        gpsAccum += gps * deltaTime;
        if (gpsAccum >= 1.0)
        {
            double whole = Math.Floor(gpsAccum);
            gold += whole;
            gpsAccum -= whole;
        }
    }
}