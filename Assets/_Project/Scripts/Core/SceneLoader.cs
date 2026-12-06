using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DesiDrift.Core
{
    public static class SceneLoader
    {
        public static async Task LoadSceneAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Single)
        {
            if (string.IsNullOrEmpty(sceneName)) throw new System.ArgumentException("Scene name is empty", nameof(sceneName));
            var op = SceneManager.LoadSceneAsync(sceneName, mode);
            op.allowSceneActivation = true;
            while (!op.isDone) await Task.Yield();
            await Task.Yield();
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
        }

        public static async Task LoadSceneAdditiveAsync(string sceneName)
        {
            await LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        }

        public static async Task UnloadSceneAsync(string sceneName)
        {
            var op = SceneManager.UnloadSceneAsync(sceneName);
            while (op != null && !op.isDone) await Task.Yield();
        }
    }
}
