using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using DesiDrift.Core;
using DesiDrift.Services;

namespace DesiDrift.Economy
{
    public enum ShopItemType { Car, BlueprintPack, TokenPack, Bundle, SeasonPass, Cosmetic }

    [Serializable]
    public class ShopItem
    {
        public string itemId;
        public string displayName;
        public ShopItemType type;
        public int coinPrice;
        public int tokenPrice;
        public float realMoneyUsd;
        public string carId;
        public string carClass;
        public int blueprintCount;
        public int tokenAmount;
        public int coinAmount;
        public bool isDailyDeal;
        public float discountPercent;
    }

    [Serializable]
    public class DailyDealEntry { public string itemId; public float discountPercent; public string utcDate; }

    [Serializable]
    public class ShopSaveData
    {
        public int version = 1;
        public List<DailyDealEntry> dailyDeals = new List<DailyDealEntry>();
        public string dailyDealsDate = "";
    }

    public readonly struct ShopPurchaseEvent { public readonly string ItemId; public readonly bool Success; public ShopPurchaseEvent(string id, bool ok) { ItemId = id; Success = ok; } }

    /// <summary>
    /// Module 10 - shop: cars, blueprints, tokens, bundles and daily deals.
    /// Prices come from BalanceTables. Daily deals are deterministic for the
    /// UTC date, so every player sees the same 3 deals on the same day and
    /// deals cannot be re-rolled by reinstalling. All purchases go through
    /// FairEconomyGuard and EconomyService.
    /// </summary>
    public class ShopManager : MonoBehaviour
    {
        private static ShopManager _instance;
        public static ShopManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<ShopManager>();
                if (_instance == null)
                {
                    var go = new GameObject("ShopManager");
                    _instance = go.AddComponent<ShopManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public ShopSaveData Data { get; private set; } = new ShopSaveData();
        private string SavePath => Path.Combine(Application.persistentDataPath, "shop_v1.json");

        private IEconomyService Economy
        {
            get { ServiceLocator.TryGet<IEconomyService>(out var e); return e; }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
            RefreshDailyDeals();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var loaded = JsonUtility.FromJson<ShopSaveData>(File.ReadAllText(SavePath));
                    if (loaded != null) Data = loaded;
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Shop] Load failed: {e.Message}"); }
        }

        public void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning($"[Shop] Save failed: {e.Message}"); }
        }

        public List<ShopItem> GetCatalog()
        {
            return new List<ShopItem>
            {
                new ShopItem { itemId = "car_rickshaw_racer_01", displayName = "Rickshaw Racer", type = ShopItemType.Car, coinPrice = 8000, carId = "rickshaw_racer_01", carClass = "D" },
                new ShopItem { itemId = "car_thar_trail_01", displayName = "Thar Trail", type = ShopItemType.Car, coinPrice = 25000, carId = "thar_trail_01", carClass = "C" },
                new ShopItem { itemId = "car_muscle_desi_01", displayName = "Desi Muscle", type = ShopItemType.Car, coinPrice = 60000, carId = "muscle_desi_01", carClass = "B" },
                new ShopItem { itemId = "bp_pack_small", displayName = "Blueprint Pack - 5", type = ShopItemType.BlueprintPack, coinPrice = 5000, blueprintCount = 5, carId = "hatch_desi_01" },
                new ShopItem { itemId = "bp_pack_large", displayName = "Blueprint Pack - 10", type = ShopItemType.BlueprintPack, tokenPrice = 50, blueprintCount = 10, carId = "hatch_desi_01" },
                new ShopItem { itemId = "tokens_100", displayName = "100 Chai Tokens", type = ShopItemType.TokenPack, realMoneyUsd = 0.99f, tokenAmount = 100 },
                new ShopItem { itemId = "tokens_550", displayName = "550 Chai Tokens", type = ShopItemType.TokenPack, realMoneyUsd = 4.99f, tokenAmount = 550 },
                new ShopItem { itemId = "tokens_1200", displayName = "1200 Chai Tokens", type = ShopItemType.TokenPack, realMoneyUsd = 9.99f, tokenAmount = 1200 },
                new ShopItem { itemId = "tokens_3000", displayName = "3000 Chai Tokens", type = ShopItemType.TokenPack, realMoneyUsd = 19.99f, tokenAmount = 3000 },
                new ShopItem { itemId = "bundle_starter", displayName = "Starter Bundle", type = ShopItemType.Bundle, realMoneyUsd = 4.99f, coinAmount = 5000, tokenAmount = 100, blueprintCount = 10, carId = "hatch_desi_01" },
                new ShopItem { itemId = "bundle_blossom", displayName = "Blossom Bundle", type = ShopItemType.Bundle, realMoneyUsd = 9.99f, coinAmount = 15000, tokenAmount = 250, blueprintCount = 20, carId = "rickshaw_racer_01" },
                new ShopItem { itemId = "season_pass_premium", displayName = "Season Pass Premium", type = ShopItemType.SeasonPass, tokenPrice = 499 },
            };
        }

        public ShopItem FindItem(string itemId)
        {
            foreach (var item in GetCatalog())
                if (item.itemId == itemId) return item;
            foreach (var deal in GetDailyDeals())
                if (deal.itemId == itemId) return deal;
            return null;
        }

        public void RefreshDailyDeals()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (Data.dailyDealsDate == today && Data.dailyDeals.Count == 3) return;
            int seed = DateTime.UtcNow.Year * 10000 + DateTime.UtcNow.Month * 100 + DateTime.UtcNow.Day;
            var rng = new System.Random(seed);
            var pool = new List<ShopItem>
            {
                new ShopItem { itemId = "deal_bp_hatch", displayName = "Daily Deal: Hatch Blueprints x10", type = ShopItemType.BlueprintPack, coinPrice = 8000, blueprintCount = 10, carId = "hatch_desi_01" },
                new ShopItem { itemId = "deal_bp_rickshaw", displayName = "Daily Deal: Rickshaw Blueprints x10", type = ShopItemType.BlueprintPack, coinPrice = 12000, blueprintCount = 10, carId = "rickshaw_racer_01" },
                new ShopItem { itemId = "deal_tokens_50", displayName = "Daily Deal: 50 Chai Tokens", type = ShopItemType.TokenPack, coinPrice = 4000, tokenAmount = 50 },
                new ShopItem { itemId = "deal_coins_5000", displayName = "Daily Deal: 5000 Coins", type = ShopItemType.TokenPack, tokenPrice = 40, coinAmount = 5000 },
                new ShopItem { itemId = "deal_car_thar", displayName = "Daily Deal: Thar Trail", type = ShopItemType.Car, coinPrice = 20000, carId = "thar_trail_01", carClass = "C" },
            };
            Data.dailyDeals.Clear();
            var used = new HashSet<int>();
            while (Data.dailyDeals.Count < 3)
            {
                int index = rng.Next(pool.Count);
                if (!used.Add(index)) continue;
                float discount = 0.2f + (rng.Next(0, 4) * 0.1f);
                Data.dailyDeals.Add(new DailyDealEntry { itemId = pool[index].itemId, discountPercent = discount, utcDate = today });
            }
            Data.dailyDealsDate = today;
            Save();
        }

        public List<ShopItem> GetDailyDeals()
        {
            RefreshDailyDeals();
            var result = new List<ShopItem>();
            var catalog = new List<ShopItem>
            {
                new ShopItem { itemId = "deal_bp_hatch", displayName = "Daily Deal: Hatch Blueprints x10", type = ShopItemType.BlueprintPack, coinPrice = 8000, blueprintCount = 10, carId = "hatch_desi_01" },
                new ShopItem { itemId = "deal_bp_rickshaw", displayName = "Daily Deal: Rickshaw Blueprints x10", type = ShopItemType.BlueprintPack, coinPrice = 12000, blueprintCount = 10, carId = "rickshaw_racer_01" },
                new ShopItem { itemId = "deal_tokens_50", displayName = "Daily Deal: 50 Chai Tokens", type = ShopItemType.TokenPack, coinPrice = 4000, tokenAmount = 50 },
                new ShopItem { itemId = "deal_coins_5000", displayName = "Daily Deal: 5000 Coins", type = ShopItemType.TokenPack, tokenPrice = 40, coinAmount = 5000 },
                new ShopItem { itemId = "deal_car_thar", displayName = "Daily Deal: Thar Trail", type = ShopItemType.Car, coinPrice = 20000, carId = "thar_trail_01", carClass = "C" },
            };
            foreach (var entry in Data.dailyDeals)
            {
                foreach (var item in catalog)
                {
                    if (item.itemId != entry.itemId) continue;
                    var copy = new ShopItem
                    {
                        itemId = item.itemId, displayName = item.displayName, type = item.type,
                        coinPrice = Mathf.RoundToInt(item.coinPrice * (1f - entry.discountPercent)),
                        tokenPrice = Mathf.RoundToInt(item.tokenPrice * (1f - entry.discountPercent)),
                        carId = item.carId, carClass = item.carClass, blueprintCount = item.blueprintCount,
                        tokenAmount = item.tokenAmount, coinAmount = item.coinAmount,
                        isDailyDeal = true, discountPercent = entry.discountPercent,
                    };
                    result.Add(copy);
                }
            }
            return result;
        }

        public bool BuyWithCoins(ShopItem item)
        {
            var economy = Economy;
            if (economy == null || item == null) return false;
            if (item.coinPrice <= 0) return false;
            if (item.type == ShopItemType.Car && economy.OwnsCar(item.carId)) return false;
            if (item.type == ShopItemType.BlueprintPack)
            {
                if (!FairEconomyGuard.Instance.CanBuyBlueprints(item.blueprintCount, out string bpReason))
                {
                    Debug.Log($"[Shop] {bpReason}");
                    return false;
                }
            }
            if (!economy.SpendCoins(item.coinPrice, $"shop_{item.itemId}")) return false;
            GrantItem(item);
            if (item.type == ShopItemType.BlueprintPack) FairEconomyGuard.Instance.RecordBlueprintPurchase(item.blueprintCount);
            EventBus.Publish(new ShopPurchaseEvent(item.itemId, true));
            return true;
        }

        public bool BuyWithTokens(ShopItem item)
        {
            var economy = Economy;
            if (economy == null || item == null) return false;
            if (item.tokenPrice <= 0) return false;
            if (item.type == ShopItemType.Car)
            {
                if (!FairEconomyGuard.Instance.CanUnlockCarWithTokens(item.carClass, out string reason))
                {
                    Debug.Log($"[Shop] {reason}");
                    return false;
                }
                if (economy.OwnsCar(item.carId)) return false;
            }
            if (!economy.SpendTokens(item.tokenPrice, $"shop_{item.itemId}")) return false;
            GrantItem(item);
            EventBus.Publish(new ShopPurchaseEvent(item.itemId, true));
            return true;
        }

        public async Task<bool> BuyWithRealMoneyAsync(ShopItem item)
        {
            if (item == null || item.realMoneyUsd <= 0f) return false;
            if (!ServiceLocator.TryGet<IIAPService>(out var iap)) return false;
            string productId = item.itemId switch
            {
                "tokens_100" => "chai_tokens_100",
                "tokens_550" => "chai_tokens_500",
                "tokens_1200" => "chai_tokens_1200",
                "tokens_3000" => "chai_tokens_3000",
                "bundle_starter" => "starter_pack",
                "bundle_blossom" => "starter_pack",
                _ => item.itemId,
            };
            bool ok = await iap.PurchaseAsync(productId);
            if (!ok) return false;
            GrantItem(item);
            EventBus.Publish(new ShopPurchaseEvent(item.itemId, true));
            return true;
        }

        private void GrantItem(ShopItem item)
        {
            var economy = Economy;
            if (economy == null) return;
            if (item.coinAmount > 0) economy.AddCoins(item.coinAmount, $"shop_{item.itemId}");
            if (item.tokenAmount > 0) economy.AddTokens(item.tokenAmount, $"shop_{item.itemId}");
            if (item.blueprintCount > 0 && !string.IsNullOrEmpty(item.carId))
                ProgressionManager.Instance.AddBlueprints(item.carId, item.blueprintCount, "shop");
            if (item.type == ShopItemType.Car && !string.IsNullOrEmpty(item.carId))
                economy.UnlockCar(item.carId);
            if (item.type == ShopItemType.SeasonPass)
            {
                var pass = SeasonPassManager.Instance;
                if (pass != null) _ = pass.BuyPremiumWithTokensAsync();
            }
        }

        public async Task<bool> WatchAdForCoinsAsync()
        {
            if (!ServiceLocator.TryGet<IAdsService>(out var ads)) return false;
            var guard = FairEconomyGuard.Instance;
            if (!guard.CanWatchRewardedAd(out string reason)) { Debug.Log($"[Shop] {reason}"); return false; }
            int coins = Math.Min(BalanceTables.AdRewardCoins, guard.RemainingAdCoinsToday());
            if (coins <= 0) return false;
            bool watched = await ads.ShowRewardedAdAsync("shop_free_coins");
            if (!watched) return false;
            guard.RecordAdReward(coins, 0);
            Economy?.AddCoins(coins, "rewarded_ad");
            return true;
        }
    }
}
