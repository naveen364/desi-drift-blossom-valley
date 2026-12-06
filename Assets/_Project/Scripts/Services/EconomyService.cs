using System.Threading.Tasks;
using UnityEngine;
using DesiDrift.Core;

namespace DesiDrift.Services
{
    public interface IEconomyService
    {
        Task InitializeAsync();
        int Coins { get; }
        int ChaiTokens { get; }
        int Level { get; }
        int Xp { get; }
        int XpForNextLevel { get; }
        bool AddCoins(int amount, string source);
        bool SpendCoins(int amount, string reason);
        bool AddTokens(int amount, string source);
        bool SpendTokens(int amount, string reason);
        void AddXp(int amount, string source);
        bool OwnsCar(string carId);
        bool UnlockCar(string carId);
    }

    public class EconomyService : IEconomyService
    {
        private readonly ISaveService _save;
        public int Coins => _save.Data.coins;
        public int ChaiTokens => _save.Data.chaiTokens;
        public int Level => _save.Data.level;
        public int Xp => _save.Data.xp;
        public int XpForNextLevel => 100 * _save.Data.level;

        public EconomyService(ISaveService save) { _save = save; }

        public Task InitializeAsync() => Task.CompletedTask;

        public bool AddCoins(int amount, string source)
        {
            if (amount <= 0) return false;
            _save.Data.coins += amount;
            EventBus.Publish(new CoinsChangedEvent(_save.Data.coins, amount));
            _ = _save.SaveAsync();
            return true;
        }

        public bool SpendCoins(int amount, string reason)
        {
            if (amount <= 0 || _save.Data.coins < amount) return false;
            _save.Data.coins -= amount;
            EventBus.Publish(new CoinsChangedEvent(_save.Data.coins, -amount));
            _ = _save.SaveAsync();
            return true;
        }

        public bool AddTokens(int amount, string source)
        {
            if (amount <= 0) return false;
            _save.Data.chaiTokens += amount;
            EventBus.Publish(new TokensChangedEvent(_save.Data.chaiTokens, amount));
            _ = _save.SaveAsync();
            return true;
        }

        public bool SpendTokens(int amount, string reason)
        {
            if (amount <= 0 || _save.Data.chaiTokens < amount) return false;
            _save.Data.chaiTokens -= amount;
            EventBus.Publish(new TokensChangedEvent(_save.Data.chaiTokens, -amount));
            _ = _save.SaveAsync();
            return true;
        }

        public void AddXp(int amount, string source)
        {
            if (amount <= 0) return;
            _save.Data.xp += amount;
            while (_save.Data.xp >= XpForNextLevel)
            {
                _save.Data.xp -= XpForNextLevel;
                _save.Data.level++;
                AddCoins(500, "level_up");
                Debug.Log($"[Economy] Level up to {_save.Data.level}");
            }
            EventBus.Publish(new XpChangedEvent(_save.Data.level, _save.Data.xp, XpForNextLevel));
            _ = _save.SaveAsync();
        }

        public bool OwnsCar(string carId) => _save.Data.ownedCarIds.Contains(carId);

        public bool UnlockCar(string carId)
        {
            if (OwnsCar(carId)) return false;
            _save.Data.ownedCarIds.Add(carId);
            EventBus.Publish(new CarUnlockedEvent(carId));
            _ = _save.SaveAsync();
            return true;
        }
    }
}
