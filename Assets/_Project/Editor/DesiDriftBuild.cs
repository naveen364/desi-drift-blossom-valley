using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using DesiDrift.Optimization;

/// <summary>
/// Editor build pipeline for Desi Drift. Menu: Desi Drift / Build Android AAB.
/// Reads keystore settings from environment variables (never hard-coded):
///   DESI_DRIFT_KEYSTORE_PATH, DESI_DRIFT_KEYSTORE_PASS,
///   DESI_DRIFT_KEY_ALIAS, DESI_DRIFT_KEY_PASS
/// If no keystore is set, the build runs unsigned (debug) and logs a warning
/// instead of failing, so CI and first-time local builds still work.
/// Play Asset Delivery: install-time scenes are in Build Settings; track and
/// music Addressable groups are configured as fast-follow / on-demand in the
/// Addressables Groups window (see MODULE_12_13_README.md).
/// </summary>
public static class DesiDriftBuild
{
    private const string BuildFolder = "Builds/Android";

    [MenuItem("Desi Drift/Build Android AAB (Release)")]
    public static void BuildAndroidAabRelease()
    {
        BuildAndroid(BuildOptions.None, "desi-drift-release.aab");
    }

    [MenuItem("Desi Drift/Build Android APK (Debug, for device testing)")]
    public static void BuildAndroidApkDebug()
    {
        BuildAndroid(BuildOptions.Development | BuildOptions.AllowDebugging, "desi-drift-debug.apk");
    }

    [MenuItem("Desi Drift/Apply Android Player Settings")]
    public static void ApplyPlayerSettings()
    {
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, BuildConfig.PackageName);
        PlayerSettings.companyName = BuildConfig.CompanyName;
        PlayerSettings.productName = BuildConfig.ProductName;
        PlayerSettings.bundleVersion = BuildConfig.Version;
        PlayerSettings.Android.bundleVersionCode = BuildConfig.BundleVersionCode;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)BuildConfig.MinSdkVersion;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)BuildConfig.TargetSdkVersion;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.useCustomKeystore = false;
        EditorUtility.DisplayDialog("Desi Drift", "Android Player Settings applied from BuildConfig.", "OK");
    }

    private static void BuildAndroid(BuildOptions options, string fileName)
    {
        ApplyPlayerSettings();
        ConfigureSigning();

        Directory.CreateDirectory(BuildFolder);
        string outputPath = Path.Combine(BuildFolder, fileName);
        string[] scenes = GetEnabledScenes();

        var buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = options
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            long sizeBytes = new FileInfo(outputPath).Length;
            Debug.Log($"[Build] SUCCEEDED: {outputPath} ({sizeBytes / (1024f * 1024f):F1} MB)");
            if (sizeBytes > BuildConfig.BaseAabBudgetBytes)
                Debug.LogWarning($"[Build] Base size {sizeBytes / (1024f * 1024f):F1} MB exceeds the {BuildConfig.BaseAabBudgetBytes / (1024f * 1024f):F0} MB budget. Move tracks/music to PAD packs.");
            EditorUtility.DisplayDialog("Desi Drift Build", $"Build succeeded.\n{outputPath}\n{sizeBytes / (1024f * 1024f):F1} MB", "OK");
        }
        else
        {
            Debug.LogError($"[Build] FAILED: {summary.result}. See Console for errors.");
            EditorUtility.DisplayDialog("Desi Drift Build", $"Build failed: {summary.result}", "OK");
        }
    }

    private static string[] GetEnabledScenes()
    {
        var scenes = new System.Collections.Generic.List<string>();
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled) scenes.Add(scene.path);
        }
        if (scenes.Count == 0) throw new InvalidOperationException("No scenes enabled in Build Settings. Add Boot, MainMenu, CareerMap, Garage, PreRace, Race, Results.");
        return scenes.ToArray();
    }

    private static void ConfigureSigning()
    {
        string keystorePath = Environment.GetEnvironmentVariable(BuildConfig.KeystoreEnvVar);
        string keystorePass = Environment.GetEnvironmentVariable(BuildConfig.KeystorePasswordEnvVar);
        string keyAlias = Environment.GetEnvironmentVariable(BuildConfig.KeyAliasEnvVar);
        string keyPass = Environment.GetEnvironmentVariable(BuildConfig.KeyPasswordEnvVar);

        if (string.IsNullOrEmpty(keystorePath) || !File.Exists(keystorePath))
        {
            Debug.LogWarning("[Build] No keystore configured (env DESI_DRIFT_KEYSTORE_PATH). Building unsigned. Set the env vars before a store release.");
            PlayerSettings.Android.useCustomKeystore = false;
            return;
        }

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystorePath;
        PlayerSettings.Android.keystorePass = keystorePass ?? string.Empty;
        PlayerSettings.Android.keyaliasName = keyAlias ?? string.Empty;
        PlayerSettings.Android.keyaliasPass = keyPass ?? string.Empty;
        Debug.Log("[Build] Custom keystore configured from environment variables.");
    }
}
