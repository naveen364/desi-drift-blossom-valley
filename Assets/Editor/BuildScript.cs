using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// CI + local batch-safe Android build. Called by GameCI via
/// buildMethod: BuildScript.BuildAndroidApk (see .github/workflows/build-android.yml).
/// Batch-safe: no EditorUtility dialogs, throws on failure so CI fails loudly.
/// Values mirror DesiDrift.Optimization.BuildConfig; kept self-contained so the
/// build works even if an Optimization script has a compile problem.
/// </summary>
public static class BuildScript
{
    private const string PackageName = "com.pandit.desidrift";
    private const string CompanyName = "Pandit Games";
    private const string ProductName = "Desi Drift: Blossom Valley";
    private const string BundleVersion = "1.0.0";
    private const int BundleVersionCode = 1;

    [MenuItem("Desi Drift/Build Android APK (CI-safe)")]
    public static void BuildAndroidApk() => BuildAndroid("desi-drift.apk", appBundle: false);

    [MenuItem("Desi Drift/Build Android AAB (CI-safe)")]
    public static void BuildAndroidAab() => BuildAndroid("desi-drift.aab", appBundle: true);

    private static void BuildAndroid(string fileName, bool appBundle)
    {
        ApplyAndroidPlayerSettings();
        EditorUserBuildSettings.buildAppBundle = appBundle;
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
            throw new Exception("[BuildScript] No enabled scenes in Build Settings. Expected 7 scenes starting with Boot.");
        string outputDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Android");
        Directory.CreateDirectory(outputDir);
        string outputPath = Path.Combine(outputDir, fileName);
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        Debug.Log($"[BuildScript] Building {scenes.Length} scenes -> {outputPath} (appBundle={appBundle})");
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"[BuildScript] Build FAILED: {report.summary.result} ({report.summary.totalErrors} errors). See Editor.log.");
        long sizeMB = new FileInfo(outputPath).Length / (1024 * 1024);
        Debug.Log($"[BuildScript] SUCCEEDED: {outputPath} ({sizeMB} MB)");
        if (sizeMB > 150)
            Debug.LogWarning("[BuildScript] Output exceeds the 150 MB base budget - move tracks/music to Play Asset Delivery packs.");
    }

    private static void ApplyAndroidPlayerSettings()
    {
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageName);
        PlayerSettings.companyName = CompanyName;
        PlayerSettings.productName = ProductName;
        PlayerSettings.bundleVersion = BundleVersion;
        PlayerSettings.Android.bundleVersionCode = BundleVersionCode;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard_2_0);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        Debug.Log("[BuildScript] Android Player Settings applied.");
    }
}
