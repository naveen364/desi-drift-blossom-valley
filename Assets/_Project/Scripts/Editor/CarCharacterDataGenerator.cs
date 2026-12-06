#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using DesiDrift.Cars;
using DesiDrift.Characters;
using DesiDrift.Data;

namespace DesiDrift.Editor
{
    /// <summary>
    /// Module 4/5 editor tool: generates real CarData / CharacterData .asset
    /// files from the static catalogs (which mirror ScriptableObjects/*.json),
    /// plus the CarDatabase and CharacterDatabase that reference them.
    /// Menu: Desi Drift &gt; Generate Car + Character Data
    /// Output: Assets/_Project/ScriptableObjects/Cars/*.asset and Characters/*.asset
    /// </summary>
    public static class CarCharacterDataGenerator
    {
        private const string CarFolder = "Assets/_Project/ScriptableObjects/Cars";
        private const string CharacterFolder = "Assets/_Project/ScriptableObjects/Characters";

        [MenuItem("Desi Drift/Generate Car + Character Data")]
        public static void GenerateAll()
        {
            GenerateCars();
            GenerateCharacters();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Desi Drift] Generated all CarData and CharacterData assets.");
        }

        [MenuItem("Desi Drift/Generate Car Data Only")]
        public static void GenerateCars()
        {
            Directory.CreateDirectory(CarFolder);
            var database = GetOrCreateDatabase<CarDatabase>(CarFolder, "CarDatabase");
            database.PopulateFromCatalog();
            foreach (var car in database.AllCars)
            {
                string path = $"{CarFolder}/{car.carId}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<CarData>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(car, existing);
                    EditorUtility.SetDirty(existing);
                }
                else
                {
                    car.name = car.carId;
                    AssetDatabase.CreateAsset(car, path);
                }
            }
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Desi Drift] Generated {database.Count} CarData assets in {CarFolder}");
        }

        [MenuItem("Desi Drift/Generate Character Data Only")]
        public static void GenerateCharacters()
        {
            Directory.CreateDirectory(CharacterFolder);
            var database = GetOrCreateDatabase<CharacterDatabase>(CharacterFolder, "CharacterDatabase");
            database.PopulateFromCatalog();
            foreach (var character in database.AllCharacters)
            {
                string path = $"{CharacterFolder}/{character.characterId}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<CharacterData>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(character, existing);
                    EditorUtility.SetDirty(existing);
                }
                else
                {
                    character.name = character.characterId;
                    AssetDatabase.CreateAsset(character, path);
                }
            }
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Desi Drift] Generated {database.Count} CharacterData assets in {CharacterFolder}");
        }

        private static T GetOrCreateDatabase<T>(string folder, string assetName) where T : ScriptableObject
        {
            string path = $"{folder}/{assetName}.asset";
            var database = AssetDatabase.LoadAssetAtPath<T>(path);
            if (database == null)
            {
                database = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(database, path);
            }
            return database;
        }
    }
}
#endif
