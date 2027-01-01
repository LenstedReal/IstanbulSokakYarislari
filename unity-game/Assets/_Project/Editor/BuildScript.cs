// LR / Istanbul Sokak Yarislari - Komut satiri build (GitHub Actions / game-ci unity-builder, buildMethod).
// game-ci'nin gecirdigi argumanlar: -customBuildPath -buildVersion -androidVersionCode -androidExportType
// -androidKeystoreName -androidKeystorePass -androidKeyaliasName -androidKeyaliasPass
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LR.EditorTools
{
    public static class BuildScript
    {
        /// <summary>Surum komut satirindan verildiyse true (on-derleme kancasi ezmez).</summary>
        public static bool ExplicitVersion;

        static Dictionary<string, string> Args()
        {
            var d = new Dictionary<string, string>();
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++)
            {
                if (!a[i].StartsWith("-")) continue;
                string k = a[i].TrimStart('-');
                string v = i + 1 < a.Length && !a[i + 1].StartsWith("-") ? a[i + 1] : "";
                d[k] = v;
            }
            return d;
        }

        static string Get(Dictionary<string, string> d, string k, string def = "")
        {
            string v;
            if (d.TryGetValue(k, out v) && !string.IsNullOrEmpty(v)) return v;
            var env = Environment.GetEnvironmentVariable(k.ToUpperInvariant());
            return string.IsNullOrEmpty(env) ? def : env;
        }

        [MenuItem("LR/Build/Android AAB (Play Store)")]
        public static void BuildAndroidAab() { Build(true); }

        [MenuItem("LR/Build/Android APK (test)")]
        public static void BuildAndroidApk() { Build(false); }

        /// <summary>game-ci buildMethod: LR.EditorTools.BuildScript.BuildAndroid</summary>
        public static void BuildAndroid()
        {
            var a = Args();
            string export = Get(a, "androidExportType", "androidAppBundle");
            string path = Get(a, "customBuildPath", "");
            bool aab = export == "androidAppBundle" || path.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);
            Build(aab);
        }

        static void Build(bool aab)
        {
            var a = Args();
            ProjectSetup.Run();

            // oz testler (fizik kalibrasyonu, ekonomi)
            int passed;
            var fails = LR.Economy.SelfTests.Run(out passed);
            Debug.Log("[LR] Oz testler: " + passed + " gecti, " + fails.Count + " basarisiz");
            foreach (var f in fails) Debug.LogError("[LR] TEST: " + f);
            // test hatasi build'i durdurmaz; gunlukte gorunur

            string version = Get(a, "buildVersion", "");
            if (version.StartsWith("v")) version = version.Substring(1);
            ExplicitVersion = !string.IsNullOrEmpty(version) && version != "none" && !version.StartsWith("0.0.");   // etiketsiz depoda game-ci 0.0.N uretir
            if (!ExplicitVersion) version = "3.0.0";   // = ProjectSetup.Version
            PlayerSettings.bundleVersion = version;
            int code;
            if (int.TryParse(Get(a, "androidVersionCode", ""), out code) && code > 0) PlayerSettings.Android.bundleVersionCode = code;

            // imzalama: release anahtari (GitHub Secrets)
            string ks = Get(a, "androidKeystoreName", "");
            if (!string.IsNullOrEmpty(ks) && File.Exists(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(ks);
                PlayerSettings.Android.keystorePass = Get(a, "androidKeystorePass", "");
                PlayerSettings.Android.keyaliasName = Get(a, "androidKeyaliasName", "");
                PlayerSettings.Android.keyaliasPass = Get(a, "androidKeyaliasPass", "");
                Debug.Log("[LR] Release anahtari ile imzalaniyor: " + Path.GetFileName(ks));
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
                if (aab) Debug.LogWarning("[LR] Keystore bulunamadi; AAB debug anahtariyla imzalanacak (Play Store kabul etmez).");
            }

            EditorUserBuildSettings.buildAppBundle = aab;
            string outPath = Get(a, "customBuildPath", "");
            if (string.IsNullOrEmpty(outPath)) outPath = "build/Android/IstanbulSokakYarislari" + (aab ? ".aab" : ".apk");
            if (aab && !outPath.EndsWith(".aab")) outPath = Path.ChangeExtension(outPath, ".aab");
            if (!aab && !outPath.EndsWith(".apk")) outPath = Path.ChangeExtension(outPath, ".apk");
            var dir = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = outPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var sum = report.summary;
            Debug.Log("[LR] Build sonucu: " + sum.result + " · " + (sum.totalSize / (1024 * 1024)) + " MB · " + outPath);
            if (Application.isBatchMode) EditorApplication.Exit(sum.result == BuildResult.Succeeded ? 0 : 1);
        }

        [MenuItem("LR/Oz Testleri Calistir")]
        public static void RunTests()
        {
            int passed;
            var fails = LR.Economy.SelfTests.Run(out passed);
            Debug.Log("[LR] Oz testler: " + passed + " gecti, " + fails.Count + " basarisiz");
            foreach (var f in fails) Debug.LogError("[LR] TEST: " + f);
        }
    }
}
