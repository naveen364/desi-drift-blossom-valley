using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DesiDrift.Services
{
    public interface IIAPService
    {
        Task<bool> PurchaseAsync(string productId);
        Task RestorePurchasesAsync();
        List<string> GetAvailableProducts();
    }

    public class IAPService : IIAPService
    {
        private readonly List<string> _products = new List<string> { "chai_tokens_100", "chai_tokens_500", "season_pass_premium", "starter_pack" };

        public List<string> GetAvailableProducts() => new List<string>(_products);

        public async Task<bool> PurchaseAsync(string productId)
        {
            Debug.Log($"[IAP] Purchase requested: {productId} (stub, succeeds in editor)");
            await Task.Delay(500);
            return _products.Contains(productId);
        }

        public Task RestorePurchasesAsync()
        {
            Debug.Log("[IAP] Restore purchases (stub)");
            return Task.CompletedTask;
        }
    }
}
