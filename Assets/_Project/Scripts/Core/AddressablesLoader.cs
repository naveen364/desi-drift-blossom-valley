using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

namespace DesiDrift.Core
{
    public static class AddressablesLoader
    {
        public static async Task<T> LoadAssetAsync<T>(string key) where T : Object
        {
            var handle = Addressables.LoadAssetAsync<T>(key);
            await handle.Task;
            if (handle.Status != AsyncOperationStatus.Succeeded)
                throw new System.Exception($"Addressables failed to load {key}: {handle.OperationException?.Message}");
            return handle.Result;
        }

        public static async Task<GameObject> LoadPrefabAsync(string key) => await LoadAssetAsync<GameObject>(key);

        public static async Task LoadSceneAddressableAsync(string key)
        {
            var handle = Addressables.LoadSceneAsync(key, LoadSceneMode.Single);
            await handle.Task;
            if (handle.Status != AsyncOperationStatus.Succeeded)
                throw new System.Exception($"Addressables scene load failed for {key}");
        }

        public static void Release<T>(T asset) where T : Object
        {
            if (asset != null) Addressables.Release(asset);
        }
    }
}
