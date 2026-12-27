// CI-only compile stubs: UnityEditor (only compiled in the UNITY_EDITOR configuration).
#pragma warning disable 0660, 0661, 0067, 0649, 0169, 0414, 0108, 0114, 1591
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Class)] public class InitializeOnLoadAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class InitializeOnLoadMethodAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class InitializeOnEnterPlayModeAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class MenuItem : Attribute
    {
        public string menuItem;
        public bool validate;
        public int priority;
        public MenuItem(string itemName) { }
        public MenuItem(string itemName, bool isValidateFunction) { }
        public MenuItem(string itemName, bool isValidateFunction, int priority) { }
    }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class CustomEditor : Attribute { public CustomEditor(Type inspectedType) { } public CustomEditor(Type inspectedType, bool editorForChildClasses) { } }

    public enum BuildTarget
    {
        NoTarget = -2, StandaloneOSX = 2, StandaloneWindows = 5, iOS = 9, Android = 13, StandaloneWindows64 = 19, WebGL = 20,
        WSAPlayer = 21, StandaloneLinux64 = 24, PS4 = 31, XboxOne = 33, tvOS = 37, Switch = 38, LinuxHeadlessSimulation = 41,
        GameCoreXboxSeries = 42, GameCoreXboxOne = 43, PS5 = 44, EmbeddedLinux = 45, QNX = 46, VisionOS = 47
    }
    public enum BuildTargetGroup { Unknown = 0, Standalone = 1, iOS = 4, Android = 7, WebGL = 13, WSA = 14, PS4 = 19, XboxOne = 21, tvOS = 25, Switch = 27, VisionOS = 36 }
    [Flags]
    public enum BuildOptions
    {
        None = 0, Development = 1, AutoRunPlayer = 4, ShowBuiltPlayer = 8, BuildAdditionalStreamedScenes = 16,
        AcceptExternalModificationsToPlayer = 32, ConnectWithProfiler = 256, AllowDebugging = 512, SymlinkSources = 1024,
        UncompressedAssetBundle = 2048, ConnectToHost = 4096, CustomConnectionID = 8192, BuildScriptsOnly = 32768,
        PatchPackage = 65536, CompressWithLz4 = 262144, CompressWithLz4HC = 524288, StrictMode = 2097152,
        IncludeTestAssemblies = 4194304, NoUniqueIdentifier = 8388608, WaitForPlayerConnection = 33554432,
        EnableCodeCoverage = 67108864, EnableDeepProfilingSupport = 268435456, DetailedBuildReport = 536870912
    }
    public enum ScriptingImplementation { Mono2x = 0, IL2CPP = 1, WinRTDotNET = 2, CoreCLR = 3 }
    public enum ManagedStrippingLevel { Disabled = 0, High = 1, Medium = 2, Low = 3, Minimal = 4 }
    public enum Il2CppCompilerConfiguration { Debug = 0, Release = 1, Master = 2 }
    public enum UIOrientation { Portrait = 0, PortraitUpsideDown = 1, LandscapeRight = 2, LandscapeLeft = 3, AutoRotation = 4 }
    public enum AndroidSdkVersions
    {
        AndroidApiLevelAuto = 0, AndroidApiLevel22 = 22, AndroidApiLevel23 = 23, AndroidApiLevel24 = 24, AndroidApiLevel25 = 25,
        AndroidApiLevel26 = 26, AndroidApiLevel27 = 27, AndroidApiLevel28 = 28, AndroidApiLevel29 = 29, AndroidApiLevel30 = 30,
        AndroidApiLevel31 = 31, AndroidApiLevel32 = 32, AndroidApiLevel33 = 33, AndroidApiLevel34 = 34, AndroidApiLevel35 = 35, AndroidApiLevel36 = 36
    }
    [Flags] public enum AndroidArchitecture : uint { None = 0, ARMv7 = 1, ARM64 = 2, X86 = 4, X86_64 = 8, All = 4294967295 }
    public enum AndroidPreferredInstallLocation { Auto = 0, PreferExternal = 1, ForceInternal = 2 }
    public enum AndroidBuildSystem { Internal = 0, Gradle = 1, ADT = 2, VisualStudio = 3 }
    public enum IconKind { Any = -1, Application = 0, Settings = 1, Notification = 2, Spotlight = 3, Store = 4 }
    public enum ImportAssetOptions { Default = 0, ForceUpdate = 1, ForceSynchronousImport = 8, ImportRecursive = 256, DontDownloadFromCacheServer = 8192, ForceUncompressedImport = 16384 }

    public class PlatformIconKind
    {
        public static readonly PlatformIconKind Any;
        public override string ToString() => throw null;
    }

    public class PlatformIcon
    {
        public int layerCount { get => throw null; set { } }
        public int maxLayerCount => throw null;
        public int minLayerCount => throw null;
        public int width => throw null;
        public int height => throw null;
        public PlatformIconKind kind => throw null;
        public Texture2D GetTexture(int layer = 0) => throw null;
        public Texture2D[] GetTextures() => throw null;
        public void SetTexture(Texture2D texture, int layer = 0) { }
        public void SetTextures(params Texture2D[] textures) { }
    }

    public struct BuildPlayerOptions
    {
        public string[] scenes { get => throw null; set { } }
        public string locationPathName { get => throw null; set { } }
        public string assetBundleManifestPath { get => throw null; set { } }
        public BuildTargetGroup targetGroup { get => throw null; set { } }
        public BuildTarget target { get => throw null; set { } }
        public int subtarget { get => throw null; set { } }
        public BuildOptions options { get => throw null; set { } }
        public string[] extraScriptingDefines { get => throw null; set { } }
    }

    public class BuildPipeline
    {
        public static bool isBuildingPlayer => throw null;
        public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions buildPlayerOptions) => throw null;
        public static Build.Reporting.BuildReport BuildPlayer(string[] levels, string locationPathName, BuildTarget target, BuildOptions options) => throw null;
        public static Build.Reporting.BuildReport BuildPlayer(EditorBuildSettingsScene[] levels, string locationPathName, BuildTarget target, BuildOptions options) => throw null;
    }

    public class EditorBuildSettingsScene
    {
        public EditorBuildSettingsScene() { }
        public EditorBuildSettingsScene(string path, bool enabled) { }
        public bool enabled { get => throw null; set { } }
        public string path { get => throw null; set { } }
    }

    public class EditorBuildSettings : UnityEngine.Object
    {
        public static EditorBuildSettingsScene[] scenes { get => throw null; set { } }
    }

    public class EditorUserBuildSettings
    {
        public static BuildTarget activeBuildTarget => throw null;
        public static BuildTargetGroup selectedBuildTargetGroup { get => throw null; set { } }
        public static bool development { get => throw null; set { } }
        public static bool buildAppBundle { get => throw null; set { } }
        public static bool exportAsGoogleAndroidProject { get => throw null; set { } }
        public static AndroidBuildSystem androidBuildSystem { get => throw null; set { } }
        public static bool SwitchActiveBuildTarget(BuildTargetGroup targetGroup, BuildTarget target) => throw null;
    }

    public sealed class EditorApplication
    {
        public delegate void CallbackFunction();
        public static CallbackFunction delayCall;
        public static CallbackFunction update;
        public static bool isPlaying { get => throw null; set { } }
        public static bool isPaused { get => throw null; set { } }
        public static bool isCompiling => throw null;
        public static bool isUpdating => throw null;
        public static double timeSinceStartup => throw null;
        public static string applicationPath => throw null;
        public static void Exit(int returnValue) { }
        public static bool ExecuteMenuItem(string menuItemPath) => throw null;
        public static void QueuePlayerLoopUpdate() { }
        public static event Action quitting { add { } remove { } }
        public static event Action<PlayModeStateChange> playModeStateChanged { add { } remove { } }
    }
    public enum PlayModeStateChange { EnteredEditMode = 0, ExitingEditMode = 1, EnteredPlayMode = 2, ExitingPlayMode = 3 }

    public sealed class EditorUtility
    {
        public static void SetDirty(UnityEngine.Object target) { }
        public static bool IsPersistent(UnityEngine.Object target) => throw null;
        public static bool DisplayDialog(string title, string message, string ok) => throw null;
        public static bool DisplayDialog(string title, string message, string ok, string cancel) => throw null;
        public static void DisplayProgressBar(string title, string info, float progress) { }
        public static bool DisplayCancelableProgressBar(string title, string info, float progress) => throw null;
        public static void ClearProgressBar() { }
        public static void RevealInFinder(string path) { }
        public static void CopySerialized(UnityEngine.Object source, UnityEngine.Object dest) { }
        public static void FocusProjectWindow() { }
        public static string OpenFilePanel(string title, string directory, string extension) => throw null;
        public static string SaveFilePanel(string title, string directory, string defaultName, string extension) => throw null;
    }

    public static class EditorPrefs
    {
        public static void SetInt(string key, int value) { }
        public static int GetInt(string key, int defaultValue = 0) => throw null;
        public static void SetBool(string key, bool value) { }
        public static bool GetBool(string key, bool defaultValue = false) => throw null;
        public static void SetString(string key, string value) { }
        public static string GetString(string key, string defaultValue = "") => throw null;
        public static bool HasKey(string key) => throw null;
        public static void DeleteKey(string key) { }
    }

    public sealed class AssetDatabase
    {
        public static void Refresh() { }
        public static void Refresh(ImportAssetOptions options) { }
        public static void SaveAssets() { }
        public static bool IsValidFolder(string path) => throw null;
        public static string CreateFolder(string parentFolder, string newFolderName) => throw null;
        public static void CreateAsset(UnityEngine.Object asset, string path) { }
        public static void AddObjectToAsset(UnityEngine.Object objectToAdd, string path) { }
        public static void ImportAsset(string path) { }
        public static void ImportAsset(string path, ImportAssetOptions options) { }
        public static bool DeleteAsset(string path) => throw null;
        public static string MoveAsset(string oldPath, string newPath) => throw null;
        public static bool CopyAsset(string path, string newPath) => throw null;
        public static bool Contains(UnityEngine.Object obj) => throw null;
        public static string GetAssetPath(UnityEngine.Object assetObject) => throw null;
        public static string AssetPathToGUID(string path) => throw null;
        public static string GUIDToAssetPath(string guid) => throw null;
        public static string[] FindAssets(string filter) => throw null;
        public static string[] FindAssets(string filter, string[] searchInFolders) => throw null;
        public static T LoadAssetAtPath<T>(string assetPath) where T : UnityEngine.Object => throw null;
        public static UnityEngine.Object LoadAssetAtPath(string assetPath, Type type) => throw null;
        public static UnityEngine.Object LoadMainAssetAtPath(string assetPath) => throw null;
        public static UnityEngine.Object[] LoadAllAssetsAtPath(string assetPath) => throw null;
        public static void StartAssetEditing() { }
        public static void StopAssetEditing() { }
    }

    public class AssetImporter : UnityEngine.Object
    {
        public string assetPath => throw null;
        public string userData { get => throw null; set { } }
        public string assetBundleName { get => throw null; set { } }
        public static AssetImporter GetAtPath(string path) => throw null;
        public void SaveAndReimport() { }
    }

    public enum TextureImporterType { Default = 0, Image = 0, NormalMap = 1, Bump = 1, GUI = 2, Cookie = 4, Lightmap = 6, Cursor = 7, Sprite = 8, SingleChannel = 10, Shadowmask = 11, DirectionalLightmap = 12 }
    public enum TextureImporterCompression { Uncompressed = 0, Compressed = 1, CompressedHQ = 2, CompressedLQ = 3 }
    public enum TextureImporterMipFilter { BoxFilter = 0, KaiserFilter = 1 }
    public enum TextureImporterNPOTScale { None = 0, ToNearest = 1, ToLarger = 2, ToSmaller = 3 }
    public enum TextureImporterAlphaSource { None = 0, FromInput = 1, FromGrayScale = 2 }
    public enum SpriteImportMode { None = 0, Single = 1, Multiple = 2, Polygon = 3 }
    public enum TextureImporterFormat { Automatic = -1, RGBA32 = 4, ARGB32 = 5, RGB24 = 3, ETC2_RGBA8 = 47, ASTC_4x4 = 48, ASTC_6x6 = 50, ASTC_8x8 = 51 }

    public class TextureImporterPlatformSettings
    {
        public string name { get => throw null; set { } }
        public bool overridden { get => throw null; set { } }
        public int maxTextureSize { get => throw null; set { } }
        public TextureImporterFormat format { get => throw null; set { } }
        public TextureImporterCompression textureCompression { get => throw null; set { } }
        public int compressionQuality { get => throw null; set { } }
        public bool crunchedCompression { get => throw null; set { } }
    }

    public sealed class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType { get => throw null; set { } }
        public TextureImporterCompression textureCompression { get => throw null; set { } }
        public bool crunchedCompression { get => throw null; set { } }
        public int compressionQuality { get => throw null; set { } }
        public bool mipmapEnabled { get => throw null; set { } }
        public TextureImporterMipFilter mipmapFilter { get => throw null; set { } }
        public float mipMapBias { get => throw null; set { } }
        public bool borderMipmap { get => throw null; set { } }
        public bool streamingMipmaps { get => throw null; set { } }
        public bool fadeout { get => throw null; set { } }
        public TextureImporterNPOTScale npotScale { get => throw null; set { } }
        public bool sRGBTexture { get => throw null; set { } }
        public bool alphaIsTransparency { get => throw null; set { } }
        public TextureImporterAlphaSource alphaSource { get => throw null; set { } }
        public bool isReadable { get => throw null; set { } }
        public int maxTextureSize { get => throw null; set { } }
        public FilterMode filterMode { get => throw null; set { } }
        public TextureWrapMode wrapMode { get => throw null; set { } }
        public TextureWrapMode wrapModeU { get => throw null; set { } }
        public TextureWrapMode wrapModeV { get => throw null; set { } }
        public int anisoLevel { get => throw null; set { } }
        public bool convertToNormalmap { get => throw null; set { } }
        public SpriteImportMode spriteImportMode { get => throw null; set { } }
        public float spritePixelsPerUnit { get => throw null; set { } }
        public Vector4 spriteBorder { get => throw null; set { } }
        public TextureImporterPlatformSettings GetDefaultPlatformTextureSettings() => throw null;
        public TextureImporterPlatformSettings GetPlatformTextureSettings(string platform) => throw null;
        public void SetPlatformTextureSettings(TextureImporterPlatformSettings platformSettings) { }
        public void ClearPlatformTextureSettings(string platform) { }
    }

    public class ModelImporter : AssetImporter
    {
        public float globalScale { get => throw null; set { } }
        public bool isReadable { get => throw null; set { } }
        public bool importAnimation { get => throw null; set { } }
    }

    public class AudioImporter : AssetImporter
    {
        public bool forceToMono { get => throw null; set { } }
        public bool loadInBackground { get => throw null; set { } }
    }

    public class AssetPostprocessor
    {
        public string assetPath { get => throw null; set { } }
        public AssetImporter assetImporter => throw null;
        public virtual uint GetVersion() => throw null;
        public virtual int GetPostprocessOrder() => throw null;
        public void LogWarning(string warning) { }
        public void LogWarning(string warning, UnityEngine.Object context) { }
        public void LogError(string warning) { }
        public void LogError(string warning, UnityEngine.Object context) { }
    }

    public enum SerializedPropertyType { Generic = -1, Integer = 0, Boolean = 1, Float = 2, String = 3, Color = 4, ObjectReference = 5, Enum = 7, Vector2 = 8, Vector3 = 9, Vector4 = 10, Rect = 11, ArraySize = 12 }

    public class SerializedProperty
    {
        public SerializedObject serializedObject => throw null;
        public string name => throw null;
        public string displayName => throw null;
        public string propertyPath => throw null;
        public SerializedPropertyType propertyType => throw null;
        public bool isArray => throw null;
        public int arraySize { get => throw null; set { } }
        public int intValue { get => throw null; set { } }
        public long longValue { get => throw null; set { } }
        public bool boolValue { get => throw null; set { } }
        public float floatValue { get => throw null; set { } }
        public double doubleValue { get => throw null; set { } }
        public string stringValue { get => throw null; set { } }
        public Color colorValue { get => throw null; set { } }
        public Vector2 vector2Value { get => throw null; set { } }
        public Vector3 vector3Value { get => throw null; set { } }
        public Vector4 vector4Value { get => throw null; set { } }
        public int enumValueIndex { get => throw null; set { } }
        public UnityEngine.Object objectReferenceValue { get => throw null; set { } }
        public SerializedProperty Copy() => throw null;
        public bool Next(bool enterChildren) => throw null;
        public bool NextVisible(bool enterChildren) => throw null;
        public SerializedProperty FindPropertyRelative(string relativePropertyPath) => throw null;
        public SerializedProperty GetArrayElementAtIndex(int index) => throw null;
        public void InsertArrayElementAtIndex(int index) { }
        public void DeleteArrayElementAtIndex(int index) { }
        public void ClearArray() { }
        public bool MoveArrayElement(int srcIndex, int dstIndex) => throw null;
    }

    public class SerializedObject : IDisposable
    {
        public SerializedObject(UnityEngine.Object obj) { }
        public SerializedObject(UnityEngine.Object[] objs) { }
        public UnityEngine.Object targetObject => throw null;
        public UnityEngine.Object[] targetObjects => throw null;
        public SerializedProperty GetIterator() => throw null;
        public SerializedProperty FindProperty(string propertyPath) => throw null;
        public bool ApplyModifiedProperties() => throw null;
        public bool ApplyModifiedPropertiesWithoutUndo() => throw null;
        public void Update() { }
        public void UpdateIfRequiredOrScript() { }
        public void Dispose() { }
    }

    public sealed class PlayerSettings : UnityEngine.Object
    {
        public static FullScreenMode fullScreenMode { get => throw null; set { } }
        public static string companyName { get => throw null; set { } }
        public static string productName { get => throw null; set { } }
        public static string bundleVersion { get => throw null; set { } }
        public static string applicationIdentifier { get => throw null; set { } }
        public static ColorSpace colorSpace { get => throw null; set { } }
        public static UIOrientation defaultInterfaceOrientation { get => throw null; set { } }
        public static bool allowedAutorotateToPortrait { get => throw null; set { } }
        public static bool allowedAutorotateToPortraitUpsideDown { get => throw null; set { } }
        public static bool allowedAutorotateToLandscapeRight { get => throw null; set { } }
        public static bool allowedAutorotateToLandscapeLeft { get => throw null; set { } }
        public static bool useAnimatedAutorotation { get => throw null; set { } }
        public static bool runInBackground { get => throw null; set { } }
        public static bool muteOtherAudioSources { get => throw null; set { } }
        public static bool stripEngineCode { get => throw null; set { } }
        public static bool gpuSkinning { get => throw null; set { } }
        public static bool graphicsJobs { get => throw null; set { } }
        public static bool use32BitDisplayBuffer { get => throw null; set { } }
        public static bool usePlayerLog { get => throw null; set { } }
        public static bool statusBarHidden { get => throw null; set { } }

        public static string GetApplicationIdentifier(Build.NamedBuildTarget buildTarget) => throw null;
        public static string GetApplicationIdentifier(BuildTargetGroup targetGroup) => throw null;
        public static void SetApplicationIdentifier(Build.NamedBuildTarget buildTarget, string identifier) { }
        public static void SetApplicationIdentifier(BuildTargetGroup targetGroup, string identifier) { }
        public static ScriptingImplementation GetScriptingBackend(Build.NamedBuildTarget buildTarget) => throw null;
        public static ScriptingImplementation GetScriptingBackend(BuildTargetGroup targetGroup) => throw null;
        public static void SetScriptingBackend(Build.NamedBuildTarget buildTarget, ScriptingImplementation backend) { }
        public static void SetScriptingBackend(BuildTargetGroup targetGroup, ScriptingImplementation backend) { }
        public static ManagedStrippingLevel GetManagedStrippingLevel(Build.NamedBuildTarget buildTarget) => throw null;
        public static ManagedStrippingLevel GetManagedStrippingLevel(BuildTargetGroup targetGroup) => throw null;
        public static void SetManagedStrippingLevel(Build.NamedBuildTarget buildTarget, ManagedStrippingLevel level) { }
        public static void SetManagedStrippingLevel(BuildTargetGroup targetGroup, ManagedStrippingLevel level) { }
        public static void SetIl2CppCompilerConfiguration(Build.NamedBuildTarget buildTarget, Il2CppCompilerConfiguration configuration) { }
        public static StackTraceLogType GetStackTraceLogType(LogType logType) => throw null;
        public static void SetStackTraceLogType(LogType logType, StackTraceLogType stackTraceType) { }
        public static string GetScriptingDefineSymbols(Build.NamedBuildTarget buildTarget) => throw null;
        public static void SetScriptingDefineSymbols(Build.NamedBuildTarget buildTarget, string defines) { }
        public static void SetScriptingDefineSymbols(Build.NamedBuildTarget buildTarget, string[] defines) { }
        public static Texture2D[] GetIcons(Build.NamedBuildTarget buildTarget, IconKind kind) => throw null;
        public static Texture2D[] GetIcons(BuildTargetGroup platform, IconKind kind) => throw null;
        public static void SetIcons(Build.NamedBuildTarget buildTarget, Texture2D[] icons, IconKind kind) { }
        public static void SetIcons(BuildTargetGroup platform, Texture2D[] icons, IconKind kind) { }
        public static PlatformIcon[] GetPlatformIcons(Build.NamedBuildTarget buildTarget, PlatformIconKind kind) => throw null;
        public static PlatformIcon[] GetPlatformIcons(BuildTargetGroup platform, PlatformIconKind kind) => throw null;
        public static void SetPlatformIcons(Build.NamedBuildTarget buildTarget, PlatformIconKind kind, PlatformIcon[] icons) { }
        public static void SetPlatformIcons(BuildTargetGroup platform, PlatformIconKind kind, PlatformIcon[] icons) { }
        public static PlatformIconKind[] GetSupportedIconKinds(Build.NamedBuildTarget buildTarget) => throw null;
        public static void SetUseDefaultGraphicsAPIs(BuildTarget platform, bool automatic) { }
        public static void SetGraphicsAPIs(BuildTarget platform, UnityEngine.Rendering.GraphicsDeviceType[] apis) { }
        public static UnityEngine.Rendering.GraphicsDeviceType[] GetGraphicsAPIs(BuildTarget platform) => throw null;

        public static class Android
        {
            public static int bundleVersionCode { get => throw null; set { } }
            public static AndroidSdkVersions minSdkVersion { get => throw null; set { } }
            public static AndroidSdkVersions targetSdkVersion { get => throw null; set { } }
            public static AndroidArchitecture targetArchitectures { get => throw null; set { } }
            public static AndroidPreferredInstallLocation preferredInstallLocation { get => throw null; set { } }
            public static bool useCustomKeystore { get => throw null; set { } }
            public static string keystoreName { get => throw null; set { } }
            public static string keystorePass { get => throw null; set { } }
            public static string keyaliasName { get => throw null; set { } }
            public static string keyaliasPass { get => throw null; set { } }
            public static bool renderOutsideSafeArea { get => throw null; set { } }
            public static bool forceInternetPermission { get => throw null; set { } }
            public static bool forceSDCardPermission { get => throw null; set { } }
            public static bool startInFullscreen { get => throw null; set { } }
            public static bool optimizedFramePacing { get => throw null; set { } }
            public static bool buildApkPerCpuArchitecture { get => throw null; set { } }
            public static bool splitApplicationBinary { get => throw null; set { } }
            public static bool minifyRelease { get => throw null; set { } }
            public static bool minifyDebug { get => throw null; set { } }
            public static bool chromeosInputEmulation { get => throw null; set { } }
        }

        public static class iOS
        {
            public static string buildNumber { get => throw null; set { } }
            public static string targetOSVersionString { get => throw null; set { } }
            public static string appleDeveloperTeamID { get => throw null; set { } }
            public static bool appleEnableAutomaticSigning { get => throw null; set { } }
            public static bool hideHomeButton { get => throw null; set { } }
            public static bool requiresFullScreen { get => throw null; set { } }
        }

        public static class SplashScreen
        {
            public static bool show { get => throw null; set { } }
            public static bool showUnityLogo { get => throw null; set { } }
            public static Color backgroundColor { get => throw null; set { } }
            public static float overlayOpacity { get => throw null; set { } }
        }
    }
}

namespace UnityEditor.Android
{
    public sealed class AndroidPlatformIconKind : PlatformIconKind
    {
        public static readonly PlatformIconKind Round;
        public static readonly PlatformIconKind Legacy;
        public static readonly PlatformIconKind Adaptive;
    }

    public interface IPostGenerateGradleAndroidProject : UnityEditor.Build.IOrderedCallback
    {
        void OnPostGenerateGradleAndroidProject(string path);
    }
}

namespace UnityEditor.Build
{
    public struct NamedBuildTarget : IEquatable<NamedBuildTarget>, IComparable<NamedBuildTarget>
    {
        public static readonly NamedBuildTarget Unknown;
        public static readonly NamedBuildTarget Standalone;
        public static readonly NamedBuildTarget Server;
        public static readonly NamedBuildTarget iOS;
        public static readonly NamedBuildTarget Android;
        public static readonly NamedBuildTarget WebGL;
        public static readonly NamedBuildTarget tvOS;
        public static readonly NamedBuildTarget VisionOS;
        public string TargetName => throw null;
        public static NamedBuildTarget FromBuildTargetGroup(BuildTargetGroup buildTargetGroup) => throw null;
        public BuildTargetGroup ToBuildTargetGroup() => throw null;
        public bool Equals(NamedBuildTarget other) => throw null;
        public int CompareTo(NamedBuildTarget other) => throw null;
        public static bool operator ==(NamedBuildTarget lhs, NamedBuildTarget rhs) => throw null;
        public static bool operator !=(NamedBuildTarget lhs, NamedBuildTarget rhs) => throw null;
        public override bool Equals(object obj) => throw null;
        public override int GetHashCode() => throw null;
    }

    public interface IOrderedCallback { int callbackOrder { get; } }
    public interface IPreprocessBuildWithReport : IOrderedCallback { void OnPreprocessBuild(Reporting.BuildReport report); }
    public interface IPostprocessBuildWithReport : IOrderedCallback { void OnPostprocessBuild(Reporting.BuildReport report); }
    public interface IProcessSceneWithReport : IOrderedCallback { void OnProcessScene(UnityEngine.SceneManagement.Scene scene, Reporting.BuildReport report); }

    public class BuildFailedException : Exception
    {
        public BuildFailedException(string message) : base(message) { }
        public BuildFailedException(Exception innerException) : base(null, innerException) { }
    }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Unknown = 0, Succeeded = 1, Failed = 2, Cancelled = 3 }

    public struct BuildSummary
    {
        public DateTime buildStartedAt => throw null;
        public DateTime buildEndedAt => throw null;
        public TimeSpan totalTime => throw null;
        public string outputPath => throw null;
        public BuildTarget platform => throw null;
        public BuildTargetGroup platformGroup => throw null;
        public BuildOptions options => throw null;
        public ulong totalSize => throw null;
        public int totalErrors => throw null;
        public int totalWarnings => throw null;
        public BuildResult result => throw null;
    }

    public sealed class BuildReport : UnityEngine.Object
    {
        public BuildSummary summary => throw null;
        public string SummarizeErrors() => throw null;
    }
}

namespace UnityEditor.SceneManagement
{
    using UnityEngine.SceneManagement;

    public enum NewSceneSetup { EmptyScene = 0, DefaultGameObjects = 1 }
    public enum NewSceneMode { Single = 0, Additive = 1 }
    public enum OpenSceneMode { Single = 0, Additive = 1, AdditiveWithoutLoading = 2 }

    public sealed class EditorSceneManager : SceneManager
    {
        public static Scene NewScene(NewSceneSetup setup) => throw null;
        public static Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => throw null;
        public static Scene OpenScene(string scenePath) => throw null;
        public static Scene OpenScene(string scenePath, OpenSceneMode mode) => throw null;
        public static bool SaveScene(Scene scene) => throw null;
        public static bool SaveScene(Scene scene, string dstScenePath) => throw null;
        public static bool SaveScene(Scene scene, string dstScenePath, bool saveAsCopy) => throw null;
        public static bool SaveOpenScenes() => throw null;
        public static bool MarkSceneDirty(Scene scene) => throw null;
        public static void MarkAllScenesDirty() { }
        public static bool SaveCurrentModifiedScenesIfUserWantsTo() => throw null;
        public static bool CloseScene(Scene scene, bool removeScene) => throw null;
    }
}
