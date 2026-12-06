using System.Threading.Tasks;
using UnityEngine;

namespace DesiDrift.Services
{
    public interface IAdsService
    {
        bool IsRewardedReady(string placement);
        Task<bool> ShowRewardedAdAsync(string placement);
        void ShowInterstitial(string placement);
    }

    public class AdsService : IAdsService
    {
        public bool IsRewardedReady(string placement) => true;

        public async Task<bool> ShowRewardedAdAsync(string placement)
        {
            Debug.Log($"[Ads] Rewarded ad requested: {placement} (stub, grants reward)");
            await Task.Delay(500);
            return true;
        }

        public void ShowInterstitial(string placement) => Debug.Log($"[Ads] Interstitial requested: {placement} (stub)");
    }
}
