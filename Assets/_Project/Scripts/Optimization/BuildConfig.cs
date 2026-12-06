namespace DesiDrift.Optimization
{
    /// <summary>
    /// Single source of truth for Android build settings. The editor script
    /// (Editor/DesiDriftBuild.cs) reads these values; runtime code never
    /// references UnityEditor, so this file is safe in player builds.
    /// Keystore values are NOT stored here: set them in the editor script
    /// via environment variables or Unity's PlayerSettings (see README).
    /// Play Asset Delivery: base game (install-time) stays under 150 MB;
    /// tracks and music are fast-follow / on-demand packs.
    /// </summary>
    public static class BuildConfig
    {
        public const string PackageName = "com.pandit.desidrift";
        public const string ProductName = "Desi Drift: Blossom Valley";
        public const string CompanyName = "Pandit Games";
        public const string Version = "1.0.0";
        public const int BundleVersionCode = 1;
        public const int MinSdkVersion = 24;
        public const int TargetSdkVersion = 34;

        public const string KeystoreEnvVar = "DESI_DRIFT_KEYSTORE_PATH";
        public const string KeystorePasswordEnvVar = "DESI_DRIFT_KEYSTORE_PASS";
        public const string KeyAliasEnvVar = "DESI_DRIFT_KEY_ALIAS";
        public const string KeyPasswordEnvVar = "DESI_DRIFT_KEY_PASS";

        public const long BaseAabBudgetBytes = 150L * 1024 * 1024;

        public static class AssetDelivery
        {
            public const string InstallTimePack = "install_time";
            public const string FastFollowTracksPack = "tracks_fast_follow";
            public const string OnDemandMusicPack = "music_on_demand";
            public const string OnDemandCharactersPack = "characters_on_demand";
        }

        public static class TextureSettings
        {
            public const string CompressionFormat = "ASTC 6x6";
            public const int MaxTextureSizeMobile = 1024;
            public const int MaxTextureSizeHero = 2048;
            public const bool MipmapsEnabled = true;
            public const bool CrunchCompressionForUi = false;
        }

        public static class ShaderStripping
        {
            public static readonly string[] StrippedVariants = {
                "FOG_EXP2_OFF", "LIGHTMAP_OFF", "DIRLIGHTMAP_OFF",
                "SHADOWS_SOFT_OFF", "INSTANCING_OFF"
            };
            public const bool StripUnusedVariants = true;
            public const bool StripDebugShaders = true;
        }

        public static class Batching
        {
            public const bool GpuInstancingForPetals = true;
            public const bool GpuInstancingForTrees = true;
            public const bool StaticBatchingForValley = true;
            public const bool DynamicBatchingForSmallProps = true;
            public const int MaxDrawCallsTarget = 120;
        }
    }
}
