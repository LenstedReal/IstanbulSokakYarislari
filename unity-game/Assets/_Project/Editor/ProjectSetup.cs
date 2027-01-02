// LR / Istanbul Sokak Yarislari - Proje kurulumu (Editor). Build oncesi otomatik calisir; elle:
// Menu > LR > Projeyi Kur. Sahneyi, shader referans malzemelerini, oyuncu ayarlarini ve ikonlari hazirlar.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LR.EditorTools
{
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        public const string IconPath = "Assets/_Project/Art/Icon/app_icon.png";
        public const string IconFgPath = "Assets/_Project/Art/Icon/app_icon_fg.png";
        public const string IconBgPath = "Assets/_Project/Art/Icon/app_icon_bg.png";
        public const string BundleId = "com.lenstedreal.istanbulstreetracing";   // Ingilizce paket adi (Play Store)
        public const string Version = "3.0.0";
        public const int VersionCode = 300;
        static readonly string[] Shaders = { "LR/Lit", "LR/LitFade", "LR/Unlit", "LR/WetRoad", "LR/BlobShadow", "LR/Additive", "LR/Badge", "LR/Crowd", "LR/Smoke", "LR/Garage", "Hidden/LR/PostFX" };

        static ProjectSetup()
        {
            // Projeyi ilk acista sahne yoksa kur (batchmode disinda)
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath)) Run();
            };
        }

        [MenuItem("LR/Projeyi Kur")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            EnsureFolders();
            CreateShaderRefs();
            AddAlwaysIncludedShaders();
            ConfigurePlayer();
            ConfigureIcons();
            CreateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[LR] Proje kurulumu tamam.");
        }

        static void EnsureFolders()
        {
            foreach (var d in new[] { "Assets/_Project/Scenes", "Assets/_Project/Resources/ShaderRefs" })
                if (!AssetDatabase.IsValidFolder(d))
                {
                    var parent = Path.GetDirectoryName(d).Replace('\\', '/');
                    AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
                }
        }

        static void CreateShaderRefs()
        {
            foreach (var name in Shaders)
            {
                var sh = Shader.Find(name);
                if (sh == null) { Debug.LogError("[LR] Shader bulunamadi: " + name); continue; }
                string file = name == "Hidden/LR/PostFX" ? "LR_PostFX" : name.Replace("LR/", "LR_");
                string path = "Assets/_Project/Resources/ShaderRefs/" + file + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
                else if (m.shader != sh) { m.shader = sh; EditorUtility.SetDirty(m); }
            }
        }

        static void AddAlwaysIncludedShaders()
        {
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs == null || gs.Length == 0) return;
            var so = new SerializedObject(gs[0]);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;
            var have = new HashSet<Shader>();
            for (int i = 0; i < arr.arraySize; i++)
            {
                var s = arr.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (s != null) have.Add(s);
            }
            foreach (var name in Shaders)
            {
                var sh = Shader.Find(name);
                if (sh == null || have.Contains(sh)) continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Lenstedreal";
            PlayerSettings.productName = "Istanbul Street Racing";   // uygulama adi Ingilizce (telefonda ve Play Store)
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SplashScreen.show = false;            // motorun acilisi kapali: "Made with Unity" logosu baslik kartinda
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.optimizedFramePacing = true;   // kareler esit aralikla gosterilir: 90/120 FPS akici gorunur
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;   // tam ekran: durum/gezinme cubugu gizli
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
        }

        static void ConfigureIcons()
        {
            Prepare(IconPath, false);
            Prepare(IconFgPath, false);
            Prepare(IconBgPath, false);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) { Debug.LogWarning("[LR] Uygulama ikonu yok: " + IconPath); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
#if UNITY_ANDROID
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFgPath);
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconBgPath);
            var android = BuildTargetGroup.Android;
            SetKind(android, UnityEditor.Android.AndroidPlatformIconKind.Legacy, icon, null);
            SetKind(android, UnityEditor.Android.AndroidPlatformIconKind.Round, icon, null);
            if (fg != null && bg != null) SetKind(android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, bg, fg);
#endif
        }

#if UNITY_ANDROID
        static void SetKind(BuildTargetGroup t, PlatformIconKind kind, Texture2D a, Texture2D b)
        {
            var icons = PlayerSettings.GetPlatformIcons(t, kind);
            for (int i = 0; i < icons.Length; i++)
            {
                if (b != null) icons[i].SetTextures(a, b);
                else icons[i].SetTexture(a);
            }
            PlayerSettings.SetPlatformIcons(t, kind, icons);
        }
#endif

        static void Prepare(string path, bool sprite)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            bool changed = false;
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (changed) imp.SaveAndReimport();
        }

        static bool SceneValid()
        {
            if (!File.Exists(ScenePath)) return false;
            try
            {
                var sc = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                foreach (var go in sc.GetRootGameObjects())
                    if (go.GetComponent<LR.Game.GameBoot>() != null) return true;
            }
            catch (System.Exception e) { Debug.LogWarning("[LR] Sahne acilamadi, yeniden olusturulacak: " + e.Message); }
            return false;
        }

        /// <summary>Unity Build Automation (Cloud Build) icin Pre-Export metodu.</summary>
        public static void RunCloud() { Run(); }

        static void CreateScene()
        {
            if (!SceneValid())
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var go = new GameObject("GameBoot");
                go.AddComponent<LR.Game.GameBoot>();
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }

    /// <summary>
    /// Her build oncesi son guvence: Cloud Build'de Pre-Export metodu ayarlanmasa bile
    /// yatay ekran, paket adi, acilis ekrani ve sahne listesi dogru olur.
    /// (Renk uzayi / IL2CPP gibi yeniden import isteyen ayarlar burada degistirilmez, sadece kontrol edilir.)
    /// </summary>
    public sealed class LRBuildGuard : UnityEditor.Build.IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return -1000; } }

        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            // yatay ekran: uygulama acilirken bile dikey gorunmez
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.companyName = "Lenstedreal";
            PlayerSettings.productName = "Istanbul Street Racing";   // uygulama adi Ingilizce (telefonda ve Play Store)
            PlayerSettings.SplashScreen.show = false;            // motorun acilisi kapali: "Made with Unity" logosu baslik kartinda
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.optimizedFramePacing = true;   // kareler esit aralikla gosterilir: 90/120 FPS akici gorunur
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;   // tam ekran: durum/gezinme cubugu gizli
            PlayerSettings.Android.startInFullscreen = true;
            if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel24)
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            // paket adi ve surum her derlemede sabitlenir (Cloud Build varsayilan ayarlariyla da dogru cikar)
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ProjectSetup.BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, ProjectSetup.BundleId);
            if (!BuildScript.ExplicitVersion) PlayerSettings.bundleVersion = ProjectSetup.Version;
            if (PlayerSettings.Android.bundleVersionCode < ProjectSetup.VersionCode) PlayerSettings.Android.bundleVersionCode = ProjectSetup.VersionCode;

            if (!File.Exists(ProjectSetup.ScenePath))
                throw new UnityEditor.Build.BuildFailedException("[LR] Sahne yok: " + ProjectSetup.ScenePath);
            bool listed = false;
            foreach (var sc in EditorBuildSettings.scenes) if (sc.enabled && sc.path == ProjectSetup.ScenePath) listed = true;
            if (!listed) EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ProjectSetup.ScenePath, true) };

            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                Debug.LogWarning("[LR] Renk uzayi Linear degil. Cloud Build > Advanced > Pre-Export Method: LR.EditorTools.ProjectSetup.RunCloud");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
                Debug.LogWarning("[LR] IL2CPP degil (64-bit icin gerekli). Pre-Export Method: LR.EditorTools.ProjectSetup.RunCloud");
            Debug.Log("[LR] Build guvencesi: yatay ekran, paket " + PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));
        }
    }

    /// <summary>UI gorselleri: mip yok, net; dunya/arac verisi (.bytes) dokunulmaz.</summary>
    public sealed class LRTexturePost : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/_Project/Art/Icon"))
            {
                // ikonlar: sikistirmasiz, olceksiz (build sirasinda yeniden import gerekmesin)
                var ic = (TextureImporter)assetImporter;
                ic.textureCompression = TextureImporterCompression.Uncompressed;
                ic.npotScale = TextureImporterNPOTScale.None;
                ic.mipmapEnabled = false;
                return;
            }
            if (assetPath.StartsWith("Assets/_Project/Resources/Brand"))
            {
                // amblem/plaka: ultra net (mip + anizotropik + trilinear), normal ve maske dogrusal
                var b = (TextureImporter)assetImporter;
                bool nrm = assetPath.EndsWith("_n.png"), msk = assetPath.EndsWith("_m.png");
                b.textureType = nrm ? TextureImporterType.NormalMap : TextureImporterType.Default;
                b.sRGBTexture = !(nrm || msk);
                b.alphaIsTransparency = !(nrm || msk);
                b.mipmapEnabled = true;
                b.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                b.wrapMode = TextureWrapMode.Clamp;
                b.filterMode = FilterMode.Trilinear;
                b.anisoLevel = 8;
                b.npotScale = TextureImporterNPOTScale.None;
                b.maxTextureSize = 2048;
                b.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (assetPath.StartsWith("Assets/_Project/Resources/World/ufuk_"))   // sabah / ogle / aksam ufku
            {
                var uf = (TextureImporter)assetImporter;
                uf.mipmapEnabled = false; uf.maxTextureSize = 2048; uf.wrapMode = TextureWrapMode.Clamp; uf.filterMode = FilterMode.Bilinear;
                uf.npotScale = TextureImporterNPOTScale.None; uf.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (assetPath.StartsWith("Assets/_Project/Resources/World/led_") || assetPath.StartsWith("Assets/_Project/Resources/World/start_"))   // yol kenari panolari: egik bakista okunsun
            {
                var led = (TextureImporter)assetImporter;
                led.mipmapEnabled = true; led.maxTextureSize = 4096; led.wrapMode = assetPath.Contains("led_serit") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; led.filterMode = FilterMode.Trilinear; led.anisoLevel = 8;
                led.npotScale = TextureImporterNPOTScale.None; led.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (!assetPath.StartsWith("Assets/_Project/Resources/UI")) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Default;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.maxTextureSize = (assetPath.Contains("title_card") || assetPath.Contains("loading_bg")) ? 4096 : 2048;   // baslik karti tam cozunurlukte (2560)
            imp.textureCompression = assetPath.EndsWith("unity_made.png") ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;   // ince ® isareti bozulmasin
        }
    }
}
