using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace DesiDrift.Economy
{
    /// <summary>
    /// Module 10 - single source of truth for every balance number.
    /// All other Economy classes read from here. No number is hard-coded
    /// elsewhere. ExportToCsv() reproduces balance_tables.csv exactly.
    /// Fair-economy rule enforced by FairEconomyGuard, not by hiding numbers:
    /// premium currency speeds up blueprint earning, it never buys stars 4-5
    /// or an S-class unlock outright.
    /// </summary>
    public static class BalanceTables
    {
        // ---------- Player level / XP ----------
        public const int MaxPlayerLevel = 50;
        public const int BaseXpPerLevel = 100;
        public const int LevelUpCoinBonus = 500;

        public static int XpForLevel(int level)
        {
            if (level < 1) return BaseXpPerLevel;
            if (level > MaxPlayerLevel) level = MaxPlayerLevel;
            return BaseXpPerLevel * level;
        }

        public static int CumulativeXpForLevel(int level)
        {
            int total = 0;
            for (int i = 1; i < level && i <= MaxPlayerLevel; i++) total += XpForLevel(i);
            return total;
        }

        // ---------- Race rewards: position 1..8 ----------
        public struct RaceReward { public int Position; public int Coins; public int Xp; public RaceReward(int p, int c, int x) { Position = p; Coins = c; Xp = x; } }

        public static readonly RaceReward[] RaceRewardsByPosition = new RaceReward[]
        {
            new RaceReward(1, 1200, 150),
            new RaceReward(2, 900, 120),
            new RaceReward(3, 700, 100),
            new RaceReward(4, 550, 85),
            new RaceReward(5, 450, 75),
            new RaceReward(6, 350, 65),
            new RaceReward(7, 250, 55),
            new RaceReward(8, 150, 40),
        };

        public static RaceReward GetRaceReward(int position)
        {
            if (position < 1) position = 1;
            if (position > 8) position = 8;
            return RaceRewardsByPosition[position - 1];
        }

        public const int StarBonusCoins = 200;
        public const int StarBonusXp = 25;
        public const int WinStreakBonusCoins = 100;
        public const int TakedownBonusCoins = 50;
        public const int TakedownBonusXp = 10;

        // ---------- Car upgrade stars 1..5, per class ----------
        public struct UpgradeCost { public string CarClass; public int Star; public int Coins; public int Blueprints; public UpgradeCost(string c, int s, int coins, int bp) { CarClass = c; Star = s; Coins = coins; Blueprints = bp; } }

        public static readonly UpgradeCost[] UpgradeCosts = new UpgradeCost[]
        {
            new UpgradeCost("D", 1, 1000, 5), new UpgradeCost("D", 2, 2000, 10), new UpgradeCost("D", 3, 4000, 15), new UpgradeCost("D", 4, 8000, 25), new UpgradeCost("D", 5, 15000, 40),
            new UpgradeCost("C", 1, 1500, 8), new UpgradeCost("C", 2, 3000, 12), new UpgradeCost("C", 3, 6000, 20), new UpgradeCost("C", 4, 12000, 30), new UpgradeCost("C", 5, 22000, 50),
            new UpgradeCost("B", 1, 2500, 10), new UpgradeCost("B", 2, 5000, 15), new UpgradeCost("B", 3, 10000, 25), new UpgradeCost("B", 4, 20000, 40), new UpgradeCost("B", 5, 35000, 60),
            new UpgradeCost("A", 1, 4000, 15), new UpgradeCost("A", 2, 8000, 20), new UpgradeCost("A", 3, 16000, 30), new UpgradeCost("A", 4, 32000, 50), new UpgradeCost("A", 5, 55000, 75),
            new UpgradeCost("S", 1, 6000, 20), new UpgradeCost("S", 2, 12000, 30), new UpgradeCost("S", 3, 25000, 40), new UpgradeCost("S", 4, 50000, 60), new UpgradeCost("S", 5, 90000, 100),
        };

        public static UpgradeCost GetUpgradeCost(string carClass, int star)
        {
            foreach (var u in UpgradeCosts)
                if (u.CarClass == carClass && u.Star == star) return u;
            return new UpgradeCost(carClass, star, 1000, 5);
        }

        public static float StarStatBoostPercent(int star) => 5f * star;

        // ---------- Blueprint unlock ----------
        public struct BlueprintUnlock { public string CarClass; public int BlueprintsToUnlock; public BlueprintUnlock(string c, int bp) { CarClass = c; BlueprintsToUnlock = bp; } }

        public static readonly BlueprintUnlock[] BlueprintUnlocks = new BlueprintUnlock[]
        {
            new BlueprintUnlock("D", 10),
            new BlueprintUnlock("C", 15),
            new BlueprintUnlock("B", 20),
            new BlueprintUnlock("A", 30),
            new BlueprintUnlock("S", 40),
        };

        public static int BlueprintsToUnlock(string carClass)
        {
            foreach (var b in BlueprintUnlocks)
                if (b.CarClass == carClass) return b.BlueprintsToUnlock;
            return 10;
        }

        // Blueprint drop rates per race (expected, not guaranteed)
        public const int BlueprintDropFirstPlace = 3;
        public const int BlueprintDropTop3 = 2;
        public const int BlueprintDropOther = 1;

        // ---------- Daily login: 7-day cycle ----------
        public struct DailyLoginReward { public int Day; public int Coins; public int Tokens; public int Blueprints; public string BlueprintCarId; public DailyLoginReward(int d, int c, int t, int bp, string car) { Day = d; Coins = c; Tokens = t; Blueprints = bp; BlueprintCarId = car; } }

        public static readonly DailyLoginReward[] DailyLoginRewards = new DailyLoginReward[]
        {
            new DailyLoginReward(1, 500, 0, 0, ""),
            new DailyLoginReward(2, 750, 1, 0, ""),
            new DailyLoginReward(3, 1000, 0, 5, "hatch_desi_01"),
            new DailyLoginReward(4, 1500, 3, 0, ""),
            new DailyLoginReward(5, 2000, 0, 10, "hatch_desi_01"),
            new DailyLoginReward(6, 2500, 5, 0, ""),
            new DailyLoginReward(7, 5000, 10, 15, "hatch_desi_01"),
        };

        public static DailyLoginReward GetDailyLoginReward(int day)
        {
            int index = ((day - 1) % 7 + 7) % 7;
            return DailyLoginRewards[index];
        }

        // ---------- Season pass: 30 tiers ----------
        public const int SeasonPassTierCount = 30;
        public const int SeasonPassXpPerTier = 100;
        public const string SeasonPassId = "season_01_blossom";
        public const int SeasonPassPremiumTokenPrice = 499;
        public const string SeasonPassPremiumProductId = "season_pass_premium";

        public struct SeasonPassTier { public int Tier; public string FreeType; public int FreeAmount; public string FreeCarId; public string PremiumType; public int PremiumAmount; public string PremiumCarId; public SeasonPassTier(int t, string ft, int fa, string fc, string pt, int pa, string pc) { Tier = t; FreeType = ft; FreeAmount = fa; FreeCarId = fc; PremiumType = pt; PremiumAmount = pa; PremiumCarId = pc; } }

        public static readonly SeasonPassTier[] SeasonPassTiers = new SeasonPassTier[]
        {
            new SeasonPassTier(1, "coins", 1000, "", "tokens", 20, ""),
            new SeasonPassTier(2, "blueprints", 5, "hatch_desi_01", "coins", 2000, ""),
            new SeasonPassTier(3, "coins", 1500, "", "tokens", 20, ""),
            new SeasonPassTier(4, "tokens", 5, "", "blueprints", 10, "rickshaw_racer_01"),
            new SeasonPassTier(5, "coins", 2000, "", "tokens", 30, ""),
            new SeasonPassTier(6, "blueprints", 5, "rickshaw_racer_01", "coins", 3000, ""),
            new SeasonPassTier(7, "coins", 2000, "", "tokens", 30, ""),
            new SeasonPassTier(8, "tokens", 10, "", "blueprints", 10, "rickshaw_racer_01"),
            new SeasonPassTier(9, "coins", 2500, "", "tokens", 40, ""),
            new SeasonPassTier(10, "blueprints", 10, "hatch_desi_01", "car", 1, "rickshaw_racer_01"),
            new SeasonPassTier(11, "coins", 2500, "", "tokens", 40, ""),
            new SeasonPassTier(12, "tokens", 10, "", "blueprints", 15, "thar_trail_01"),
            new SeasonPassTier(13, "coins", 3000, "", "tokens", 50, ""),
            new SeasonPassTier(14, "blueprints", 10, "thar_trail_01", "coins", 5000, ""),
            new SeasonPassTier(15, "coins", 3000, "", "tokens", 50, ""),
            new SeasonPassTier(16, "tokens", 15, "", "blueprints", 15, "thar_trail_01"),
            new SeasonPassTier(17, "coins", 3500, "", "tokens", 60, ""),
            new SeasonPassTier(18, "blueprints", 15, "thar_trail_01", "coins", 6000, ""),
            new SeasonPassTier(19, "coins", 3500, "", "tokens", 60, ""),
            new SeasonPassTier(20, "tokens", 20, "", "car", 1, "thar_trail_01"),
            new SeasonPassTier(21, "coins", 4000, "", "tokens", 70, ""),
            new SeasonPassTier(22, "blueprints", 15, "muscle_desi_01", "coins", 7000, ""),
            new SeasonPassTier(23, "coins", 4000, "", "tokens", 70, ""),
            new SeasonPassTier(24, "tokens", 20, "", "blueprints", 20, "muscle_desi_01"),
            new SeasonPassTier(25, "coins", 5000, "", "tokens", 80, ""),
            new SeasonPassTier(26, "blueprints", 20, "muscle_desi_01", "coins", 8000, ""),
            new SeasonPassTier(27, "coins", 5000, "", "tokens", 80, ""),
            new SeasonPassTier(28, "tokens", 25, "", "blueprints", 20, "muscle_desi_01"),
            new SeasonPassTier(29, "coins", 6000, "", "tokens", 100, ""),
            new SeasonPassTier(30, "tokens", 50, "", "car", 1, "hyper_blossom_01"),
        };

        // ---------- Shop ----------
        public struct ShopPrice { public string ItemId; public string Name; public int CoinPrice; public int TokenPrice; public float RealMoneyUsd; public ShopPrice(string id, string n, int c, int t, float usd) { ItemId = id; Name = n; CoinPrice = c; TokenPrice = t; RealMoneyUsd = usd; } }

        public static readonly ShopPrice[] ShopPrices = new ShopPrice[]
        {
            new ShopPrice("tokens_100", "100 Chai Tokens", 0, 0, 0.99f),
            new ShopPrice("tokens_550", "550 Chai Tokens", 0, 0, 4.99f),
            new ShopPrice("tokens_1200", "1200 Chai Tokens", 0, 0, 9.99f),
            new ShopPrice("tokens_3000", "3000 Chai Tokens", 0, 0, 19.99f),
            new ShopPrice("bp_pack_small", "Blueprint Pack - 5", 5000, 0, 0f),
            new ShopPrice("bp_pack_large", "Blueprint Pack - 10", 0, 50, 0f),
            new ShopPrice("bundle_starter", "Starter Bundle", 0, 0, 4.99f),
            new ShopPrice("bundle_blossom", "Blossom Bundle", 0, 0, 9.99f),
            new ShopPrice("season_pass_premium", "Season Pass Premium", 0, 499, 0f),
        };

        public static readonly string[] TokenProductIds = new string[] { "chai_tokens_100", "chai_tokens_500", "chai_tokens_1200", "chai_tokens_3000" };

        // ---------- Daily caps (fair economy) ----------
        public const int MaxAdCoinRewardPerDay = 2000;
        public const int MaxAdTokenRewardPerDay = 10;
        public const int MaxRewardedAdsPerDay = 10;
        public const int MaxBlueprintsBoughtPerDay = 10;
        public const int MaxRewardedRacesPerDay = 20;
        public const int MaxStarsBuyableWithTokens = 3;
        public const int AdRewardCoins = 200;
        public const int AdRewardTokens = 1;
        public const int ClubCreateCostCoins = 1000;
        public const int MaxClubMembers = 30;
        public const int MaxFriends = 100;

        // ---------- Ranked leagues (Module 11, thresholds live here so economy and online agree) ----------
        public struct LeagueThreshold { public string League; public int MinPoints; public LeagueThreshold(string l, int p) { League = l; MinPoints = p; } }
        public static readonly LeagueThreshold[] LeagueThresholds = new LeagueThreshold[]
        {
            new LeagueThreshold("Bronze", 0),
            new LeagueThreshold("Silver", 400),
            new LeagueThreshold("Gold", 900),
            new LeagueThreshold("Platinum", 1500),
            new LeagueThreshold("Diamond", 2200),
        };

        // ---------- CSV export ----------
        public static string GenerateCsvText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("section,field_1,field_2,field_3,field_4,field_5,field_6");
            sb.AppendLine("xp_curve,level,xp_for_level,cumulative_xp,,,");
            for (int level = 1; level <= MaxPlayerLevel; level++)
                sb.AppendLine($"xp_curve,{level},{XpForLevel(level)},{CumulativeXpForLevel(level)},,,");
            sb.AppendLine("race_rewards,position,coins,xp,star_bonus_coins,star_bonus_xp,");
            foreach (var r in RaceRewardsByPosition)
                sb.AppendLine($"race_rewards,{r.Position},{r.Coins},{r.Xp},{StarBonusCoins},{StarBonusXp},");
            sb.AppendLine("upgrade_costs,car_class,star,coins,blueprints,stat_boost_percent,");
            foreach (var u in UpgradeCosts)
                sb.AppendLine($"upgrade_costs,{u.CarClass},{u.Star},{u.Coins},{u.Blueprints},{StarStatBoostPercent(u.Star)},");
            sb.AppendLine("blueprint_unlock,car_class,blueprints_to_unlock,,,,");
            foreach (var b in BlueprintUnlocks)
                sb.AppendLine($"blueprint_unlock,{b.CarClass},{b.BlueprintsToUnlock},,,,");
            sb.AppendLine("daily_login,day,coins,tokens,blueprints,blueprint_car_id,");
            foreach (var d in DailyLoginRewards)
                sb.AppendLine($"daily_login,{d.Day},{d.Coins},{d.Tokens},{d.Blueprints},{d.BlueprintCarId},");
            sb.AppendLine("season_pass,tier,free_type,free_amount,free_car_id,premium_type,premium_amount,premium_car_id");
            foreach (var t in SeasonPassTiers)
                sb.AppendLine($"season_pass,{t.Tier},{t.FreeType},{t.FreeAmount},{t.FreeCarId},{t.PremiumType},{t.PremiumAmount},{t.PremiumCarId}");
            sb.AppendLine("shop_prices,item_id,name,coin_price,token_price,real_money_usd,");
            foreach (var s in ShopPrices)
                sb.AppendLine($"shop_prices,{s.ItemId},{s.Name},{s.CoinPrice},{s.TokenPrice},{s.RealMoneyUsd},");
            sb.AppendLine("daily_caps,cap_name,limit,period,,,");
            sb.AppendLine($"daily_caps,max_ad_coin_reward_per_day,{MaxAdCoinRewardPerDay},day,,,");
            sb.AppendLine($"daily_caps,max_ad_token_reward_per_day,{MaxAdTokenRewardPerDay},day,,,");
            sb.AppendLine($"daily_caps,max_rewarded_ads_per_day,{MaxRewardedAdsPerDay},day,,,");
            sb.AppendLine($"daily_caps,max_blueprints_bought_per_day,{MaxBlueprintsBoughtPerDay},day,,,");
            sb.AppendLine($"daily_caps,max_rewarded_races_per_day,{MaxRewardedRacesPerDay},day,,,");
            sb.AppendLine($"daily_caps,max_stars_buyable_with_tokens,{MaxStarsBuyableWithTokens},lifetime,,,");
            sb.AppendLine("ranked_leagues,league,min_points,,,,");
            foreach (var l in LeagueThresholds)
                sb.AppendLine($"ranked_leagues,{l.League},{l.MinPoints},,,,");
            return sb.ToString();
        }

        public static string ExportToCsv(string fileName = "balance_tables.csv")
        {
            string text = GenerateCsvText();
            string path = Path.Combine(Application.persistentDataPath, fileName);
            File.WriteAllText(path, text);
            Debug.Log($"[BalanceTables] Exported CSV to {path}");
            return path;
        }
    }
}
