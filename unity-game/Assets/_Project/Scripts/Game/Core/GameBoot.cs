// LR / Istanbul Sokak Yarislari - Giris noktasi. Sahnedeki tek nesne bu bilesendir (ProjectSetup olusturur);
// tum yoneticiler, arayuz ve ekranlar kodla kurulur.
using UnityEngine;

namespace LR.Game
{
    public sealed class GameBoot : MonoBehaviour
    {
        static bool _booted;
        float _saveTimer;

        /// <summary>Tam ekran (centik dahil) — sistem cubuklari geri gelirse tekrar gizlenir.</summary>
        static void ImmersiveOn()
        {
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            Screen.fullScreen = true;
        }

        void OnApplicationFocus(bool focus) { if (focus) { ImmersiveOn(); SaveSystem.FixClock(); } }

        void Awake()
        {
            if (_booted) { Destroy(gameObject); return; }
            _booted = true;
            DontDestroyOnLoad(gameObject);
            CrashLog.Init();
            Application.runInBackground = false;
            Input.multiTouchEnabled = true;
            ImmersiveOn();
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;

            GameSettings.Load();
            SaveSystem.Load();
            PinkGuard.Resolve();   // yarim kalan ruhsat yarisi = hukmen yenilgi
            Prog.PrimeAnnouncements();
            Loc.Init(GameSettings.Language);
            GameSettings.Apply();
            Shader.SetGlobalFloat("_LRReflOn", 0f);
            Shader.SetGlobalFloat("_LRWet", 0.4f);
            Shader.SetGlobalTexture("_LRReflTex", Texture2D.blackTexture);

            gameObject.AddComponent<AudioSynth>();
            var world = new GameObject("World");
            world.transform.SetParent(transform, false);
            world.AddComponent<WorldManager>();
            var stage = new GameObject("Stage");
            stage.transform.SetParent(transform, false);
            stage.AddComponent<Stage>();
            var race = new GameObject("Race");
            race.transform.SetParent(transform, false);
            race.AddComponent<RaceController>();
            GameFlow.Runner = this;

            var ui = new GameObject("UI");
            ui.transform.SetParent(transform, false);
            var root = ui.AddComponent<UIRoot>();
            root.Init();
            Register<ScreenSplash>(root, "splash");
            Register<ScreenLoading>(root, "loading");
            Register<ScreenGarage>(root, "garage");
            Register<ScreenUpgrade>(root, "upgrade");
            Register<ScreenCustomize>(root, "customize");
            Register<ScreenCollection>(root, "collection");
            Register<ScreenInventory>(root, "inventory");
            Register<ScreenModes>(root, "modes");
            Register<ScreenMap>(root, "map");
            Register<ScreenCareer>(root, "career");
            Register<ScreenBet>(root, "bet");
            Register<ScreenRace>(root, "race");
            Register<ScreenResults>(root, "results");
            Register<ScreenShop>(root, "shop");
            Register<ScreenLeagues>(root, "leagues");
            Register<ScreenSettings>(root, "settings");
            Register<ScreenProfile>(root, "profile");
            Register<ScreenPass>(root, "pass");
            root.Go("splash", null, false);
        }

        static void Register<T>(UIRoot root, string id) where T : UIScreen
        {
            var go = new GameObject("Ctl_" + id);
            go.transform.SetParent(root.transform, false);
            root.Register(id, go.AddComponent<T>());
        }

        void Update()
        {
            _saveTimer += Time.unscaledDeltaTime;
            if (_saveTimer > 2f) { _saveTimer = 0f; SaveSystem.Tick(); }
        }

        void OnApplicationPause(bool paused) { if (paused) { SaveSystem.SaveNow(); GameSettings.Save(); } }   // Android uygulamayi arka planda oldurebilir
        void OnApplicationQuit() { SaveSystem.SaveNow(); GameSettings.Save(); }
    }
}
