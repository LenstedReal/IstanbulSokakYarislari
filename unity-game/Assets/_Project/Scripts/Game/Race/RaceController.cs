// LR / Istanbul Sokak Yarislari - Yaris akisi: yukleme -> (bahis) -> sinematik giris -> geri sayim ->
// sabit adimli fizik (0,01 sn) -> bitis agir cekim -> sonuc ve oduller.
using System;
using System.Collections;
using System.Collections.Generic;
using LR.Economy;
using LR.SharedPhysics;
using UnityEngine;

namespace LR.Game
{
    public enum RaceStage { Idle, Loading, Bet, Intro, Countdown, Racing, Finishing, Done }

    public sealed class RaceController : MonoBehaviour
    {
        public static RaceController I { get; private set; }
        public RaceSession S { get; private set; }
        public RaceStage StageNow { get; private set; }
        public float Clock { get; private set; }          // geri sayim saati
        public int CountNumber { get; private set; }      // 3,2,1 / 0 = CIK
        public bool IntroSkip;
        public const float GoAt = 4.2f;

        // oyuncu girdisi (HUD baglar)
        public HoldButton LeftBtn, RightBtn;
        int _leftSeen, _rightSeen;
        double _acc;
        float _finishWait;
        bool _slowmo;
        int _lastShiftCount;
        LaunchQuality _lastLaunch;
        public event Action<string, Color> Feedback;   // HUD geri bildirimi (anahtar, renk)
        public event Action<int> CountTick;

        void Awake() { I = this; }

        /// <summary>Her aracin kendi burnu cizgide durur: fizik ve goruntu ayni noktayi olcer.</summary>
        static float Nose(RaceEntry e) { return e.Rig != null ? e.Rig.NoseZ : 2.35f; }

        public static float CarZ(RaceEntry e)
        {
            if (e.Sim == null || e.Sim.Spec == null) return -2.4f;
            return e.Sim.DistanceM - e.Sim.Spec.StageGapM - Nose(e);
        }

        /// <summary>Gorsel konum: iki sabit fizik adimi arasinda ara degerleme (100 Hz fizik, ekran 60+ Hz: sarsinti/ziplama olmaz).</summary>
        public static float CarZ(RaceEntry e, float alpha)
        {
            if (e.Sim == null || e.Sim.Spec == null) return -2.4f;
            float d = Mathf.LerpUnclamped(e.PrevDist, e.Sim.DistanceM, Mathf.Clamp01(alpha));
            if (e.PrevDist > e.Sim.DistanceM || e.Sim.DistanceM - e.PrevDist > 5f) d = e.Sim.DistanceM;   // yeniden baslatma / ilk kare
            return d - e.Sim.Spec.StageGapM - Nose(e);
        }

        // ---------- oturum kurulum yardimcilari
        public static RaceEntry PlayerEntry(string carIdOverride = null, bool loan = false)
        {
            var p = SaveSystem.P;
            string id = string.IsNullOrEmpty(carIdOverride) ? p.SelectedCarId : carIdOverride;
            var own = loan ? null : p.Find(id);      // odunc arac: oyuncunun kendi yukseltmesi sayilmaz
            var e = new RaceEntry { Name = p.PlayerName, CarId = id, Player = true, Look = own };
            if (own != null) { e.Spec = CarTuning.Build(id, own.Levels, own.Pro, own.ProSel).Clone(); e.Spec.TorqueScale *= Ledger.WearPower(own); e.PR = UpgradeMath.PR(VehicleCatalog.Get(id), own.Levels, own.Pro); }
            else
            {
                var c = VehicleCatalog.Get(id);
                e.Spec = CarTuning.BuildForProgress(c, 0.35f).Clone();
                e.PR = (int)Math.Round(c.StockPR + (c.MaxPR - c.StockPR) * 0.35f);
            }
            return e;
        }

        public static RaceEntry AiEntry(string name, string carId, float progress, float skill, string paint = "")
        {
            var c = VehicleCatalog.Get(carId) ?? VehicleCatalog.All[0];
            var e = new RaceEntry { Name = name, CarId = c.Id, Progress = progress, Skill = skill, Player = false };
            e.Spec = CarTuning.BuildForProgress(c, Mathf.Clamp01(progress)).Clone();
            e.PR = (int)Math.Round(c.StockPR + (c.MaxPR - c.StockPR) * Mathf.Clamp01(progress));
            e.Look = new OwnedCar { Id = c.Id, PaintHex = paint };
            return e;
        }

        static readonly string[] AiNames = { "Kara Şimşek", "Sofia Marin", "Gece Kartalı", "Diego Santos", "Fener Dumanı", "Elena Petrova", "Balat Hayaleti", "Alex Novak", "Ataşehir Kurdu", "Kenji Arata", "Etiler Gölgesi", "Nina Kowalski", "Pendik Kaplanı", "Jake Miller", "Moda Kuzgunu", "Leila Haddad" };
        static readonly string[] AiPaints = { "", "#1B1E24", "#E8E9EC", "#0F3D91", "#7A0A12", "#2C5E3A", "#C8A13A", "#4A2B6B" };

        /// <summary>Oyuncu PR'ina yakin rastgele rakip (ayni sinif, +-25 PR hedefi).</summary>
        public static RaceEntry MatchRival(int playerPr, CarClass cls, int seed, float skillBase = 0.45f)
        {
            var rng = new System.Random(seed);
            var pool = new List<CarInfo>();
            // etkinlik araci (kariyer odulu) rakip havuzunda yok: ruhsatla erken kazanilmasin
            foreach (var c in VehicleCatalog.All) if (c.Class == cls && c.PriceCurrency != Currency.Event) pool.Add(c);
            if (pool.Count == 0) foreach (var c in VehicleCatalog.All) if (c.Class == cls) pool.Add(c);
            // adil eslesme: rakip ortalamada oyuncudan biraz zayif, bazen guclu (-28..+12 PR)
            int target = playerPr + rng.Next(-28, 13);
            // hedef PR'i kendi araliginda barindiran arac (eskiden stok PR'i hedefin ustundeki arac secilip rakip guclu kaliyordu)
            var fit = new List<CarInfo>();
            foreach (var c in pool) if (c.StockPR <= target && target <= c.MaxPR) fit.Add(c);
            CarInfo best = null;
            if (fit.Count > 0) best = fit[rng.Next(fit.Count)];
            else
            {
                int bestD = int.MaxValue;
                foreach (var c in pool)
                {
                    int d = Math.Min(Math.Abs(target - c.StockPR), Math.Abs(target - c.MaxPR));
                    if (d < bestD) { bestD = d; best = c; }
                }
            }
            float prog = Mathf.Clamp01((target - best.StockPR) / (float)Math.Max(1, best.MaxPR - best.StockPR));
            string name = AiNames[rng.Next(AiNames.Length)];
            return AiEntry(name, best.Id, prog, Mathf.Clamp01(skillBase + (float)rng.NextDouble() * 0.2f), AiPaints[rng.Next(AiPaints.Length)]);
        }

        // ---------- akis
        public void Begin(RaceSession s)
        {
            StopAllCoroutines();
            StartCoroutine(BeginCo(s));
        }

        IEnumerator BeginCo(RaceSession s)
        {
            S = s;
            StageNow = RaceStage.Loading;
            Time.timeScale = 1f;
            GameSettings.KeepAwake(true);
            AudioSynth.I.Music(false);
            var loading = UIRoot.I.Get<ScreenLoading>("loading");
            yield return UIRoot.I.WipeClose();
            UIRoot.I.Go("loading", "load.track", false);
            Stage.I.HideGarageCar(true);
            UIRoot.I.WipeOpen();
            float trackPart = 0.7f;
            Weather.Now = s.Weather;
            Weather.Part = s.Part;
            yield return WorldManager.LoadTrack(s.TrackId, s.Distance, p => loading.SetProgress(p * trackPart));
            // araclar
            int n = s.Entries.Count;
            WorldManager.I.ParkedCars(n <= 2);
            for (int i = 0; i < n; i++)
            {
                var e = s.Entries[i];
                CarRig rig = null;
                bool lod = !e.Player && n > 2;
                int idx = i;
                yield return CarRig.Spawn(e.CarId, e.Look, lod, r => rig = r);
                loading.SetProgress(trackPart + (1f - trackPart) * (idx + 1) / (float)n);
                if (rig == null) continue;
                SetupRig(e, rig, e.Player || e == s.MainRival);   // 4'lu yarista uzak rakiplerin motoru calmaz (ses kanali)
            }
            // seritler
            if (n == 2) { s.Entries[0].LaneX = 1.75f; s.Entries[1].LaneX = -1.75f; }
            else
            {
                float[] lanes = { 3.75f, 1.25f, -1.25f, -3.75f };
                for (int i = 0; i < n; i++) s.Entries[i].LaneX = lanes[Mathf.Min(i, 3)];
            }
            int seed = Environment.TickCount;
            foreach (var e in s.Entries)
            {
                SetupSim(s, e, seed++);
                PlaceCar(e);
            }
            loading.SetProgress(1f);
            for (float w = 0f; w < 3.4f && !loading.Done; w += Time.unscaledDeltaTime) yield return null;      // gosterge yarida kesilmez
            if (s.Weather == WeatherKind.Rain) AudioSynth.I.AmbienceRain(0.45f); else AudioSynth.I.AmbienceCrowd(0.38f);
            yield return new WaitForSecondsRealtime(0.15f);

            if (s.Mode == RaceMode.Bet || s.Mode == RaceMode.PinkSlip)
            {
                yield return UIRoot.I.WipeClose();
                StageNow = RaceStage.Bet;
                var me = s.PlayerEntry; var rv = s.MainRival;
                Stage.I.EnterBet(me.Rig != null ? me.Rig.transform : null, rv.Rig != null ? rv.Rig.transform : null);
                if (WorldManager.I != null) WorldManager.I.Follow = Stage.I.Cam.transform;
                UIRoot.I.Go("bet", s, false);
                yield return Settle();
                UIRoot.I.WipeOpen();
                yield break;   // bahis ekrani StartRace ya da Abort cagirir
            }
            StartRace();
        }

        void SetupRig(RaceEntry e, CarRig rig, bool voice)
        {
            rig.transform.SetParent(transform, false);
            e.Rig = rig;
            rig.IsPlayer = e.Player;
            rig.Drive = e.Spec.Drive;
            rig.EnableHeadlights(e.Player);
            if (voice) rig.AttachVoice(e.Player ? 1f : 0.35f);
        }

        /// <summary>Nitro yalniz aracta acilmissa (Nitro parcasi en az bir kez yukseltilmisse) calisir. Odunc araclarda aciktir; rakipte kendi yukseltmesine bakar.</summary>
        public static bool HasNitro(RaceEntry e)
        {
            if (!e.Player) return e.Progress >= 0.056f;
            return e.Look == null || e.Look.Levels == null || e.Look.Levels.Length <= (int)Part.Nitro || e.Look.Levels[(int)Part.Nitro] > 1;
        }

        static void SetupSim(RaceSession s, RaceEntry e, int seed)
        {
            var track = Tracks.Get(s.TrackId);
            e.Spec.TrackLengthM = s.Distance;
            e.Sim = new DragSimulation();
            e.CoastV = -1f;
            if (e.Rig != null) e.Rig.EndCoast();
            if (s.Rule == RaceRule.NoNitro || !HasNitro(e)) { e.Spec.NitroStartCharge = 0f; e.Spec.NitroChargePerPerfect = 0f; }
            // ozel lastik yalniz bolge ekraninda secilir; usta rakip de dogru lastigi takar
            var ty = e.Player ? s.Tyre : (s.Tyre != Tyre.Street && e.Skill >= 0.5f ? Weather.Best(track, s.Weather) : Tyre.Street);
            e.Sim.Reset(e.Spec, Weather.Grip(track, s.Weather, ty));
            if (!e.Player) e.Ai = new AIDriver(e.Skill, seed);
            if (e.Rig != null) e.Rig.Sim = e.Sim;
        }

        bool InBet(RaceSession s) { return S == s && StageNow == RaceStage.Bet; }

        /// <summary>Bahis oncesi rakip degistirme: eski arac uzaklasir, yenisi yanasir. done(false): yuklenemedi, eski rakip kaldi.</summary>
        public void SwapRival(RaceEntry e, Action<bool> done)
        {
            if (S == null || e == null || !InBet(S) || S.Mode != RaceMode.Bet || e == S.MainRival) { done(false); return; }
            // Runner'da calisir: Abort -> StopAllCoroutines model yuklemesini yarida kesip onbellegi kilitlemesin
            GameFlow.Runner.StartCoroutine(SwapCo(S, e, done));
        }

        IEnumerator SwapCo(RaceSession s, RaceEntry e, Action<bool> done)
        {
            CarRig rig = null;
            bool loaded = false, dropped = false;
            GameFlow.Runner.StartCoroutine(CarRig.Spawn(e.CarId, e.Look, false, r =>
            {
                loaded = true;
                if (r == null) return;
                if (dropped) { Destroy(r.gameObject); return; }
                r.gameObject.SetActive(false);   // sirasi gelene kadar gorunmez
                rig = r;
            }));
            while (InBet(s) && !Stage.I.BetReady) yield return null;   // onceki arac once yerine otursun
            if (InBet(s)) Stage.I.BetSwapOut();
            float t = 0f;
            while (InBet(s) && t < 25f && (!loaded || !Stage.I.BetSwapGone)) { t += Time.unscaledDeltaTime; yield return null; }
            if (!InBet(s))
            {
                // oyuncu bu arada cikti: gec gelen arac sahnede kalmasin
                dropped = true;
                if (rig != null) Destroy(rig.gameObject);
                yield break;
            }
            var old = s.MainRival;
            if (rig == null)
            {
                dropped = true;
                Stage.I.BetSwapIn(old.Rig != null ? old.Rig.transform : null);
                done(false);
                yield break;
            }
            rig.gameObject.SetActive(true);
            SetupRig(e, rig, true);
            e.LaneX = old.LaneX;
            SetupSim(s, e, Environment.TickCount);
            PlaceCar(e);
            s.Entries[s.Entries.IndexOf(old)] = e;
            Stage.I.BetSwapIn(rig.transform);
            if (old.Rig != null) Destroy(old.Rig.gameObject);
            old.Rig = null; old.Sim = null; old.Ai = null;
            done(true);
            yield return null;
            yield return null;
            if (InBet(s)) CarLibrary.Trim(4);   // denenen araclarin sablonlari bellekte birikmesin
        }

        void PlaceCar(RaceEntry e)
        {
            if (e.Rig == null) return;
            if (e.Sim != null) e.PrevDist = e.Sim.DistanceM;
            e.Rig.transform.position = new Vector3(e.LaneX, 0f, CarZ(e));
            e.Rig.transform.rotation = Quaternion.identity;
        }

        public void StartRace()
        {
            StopAllCoroutines();
            StartCoroutine(RaceCo());
        }

        public void Abort()
        {
            PinkGuard.Disarm();
            StopAllCoroutines();
            Cleanup();
            Time.timeScale = 1f;
            GameFlow.ReturnToGarage();
        }

        float _resume;   // arka plandan donuste kisa hazirlik (fizik bekler)

        void OnApplicationPause(bool paused)
        {
            if (paused) DropLock();
            else if (StageNow == RaceStage.Countdown || StageNow == RaceStage.Racing) _resume = 1f;
        }

        void OnApplicationFocus(bool focus) { if (!focus) DropLock(); }

        /// <summary>Bildirim/arama parmagi dusurdu: kilit acilir ama arac yurumez (oyuncunun hatasi degil, elenmesin).</summary>
        void DropLock()
        {
            var me = S != null ? S.PlayerEntry : null;
            if (me != null && me.Sim != null && StageNow == RaceStage.Countdown) me.Sim.Disarm();
        }

        IEnumerator RaceCo()
        {
            yield return UIRoot.I.WipeClose();      // kalkis dizilisi panjur arkasinda kurulur
            Stage.I.EndBet();
            foreach (var e in S.Entries) PlaceCar(e);
            var me = S.PlayerEntry;
            var rv = S.MainRival;
            if (me == null || me.Rig == null)
            {
                // arac modeli yuklenemedi: yarisi baslatmadan garaja don (bahis kesildiyse iade)
                Debug.LogError("[Race] oyuncu araci yuklenemedi");
                if (S.Bet > 0 && (S.Mode == RaceMode.Bet || S.Mode == RaceMode.FourP)) { SaveSystem.P.Cash += S.Bet; S.Bet = 0; Prog.Notify(); }
                UIRoot.I.Toast("err.generic");
                UIRoot.I.WipeOpen();
                Abort();
                yield break;
            }
            Stage.I.BeginRace(me.Rig.transform, rv != null && rv.Rig != null ? rv.Rig.transform : null);
            // ilk alev, nitro ve dumanda takilma olmasin: efektler perde arkasinda bir kez cizilir, bellek simdi toplanir
            foreach (var e in S.Entries) if (e.Rig != null) e.Rig.Prewarm();
            GC.Collect();

            // ---- sinematik giris (dokunarak atlanabilir)
            StageNow = RaceStage.Intro;
            if (S.Mode == RaceMode.PinkSlip) PinkGuard.Arm(S.PlayerEntry.CarId);   // tanitim dahil: uygulama kapatilirsa hukmen yenilgi
            AudioSynth.I.RaceMusic(true);
            IntroSkip = false;
            UIRoot.I.Go("race", this, false);
            var pt = me.Rig.transform;
            Stage.I.Cinematic(pt, new Vector3(-2.6f, 0.45f, 6.2f), new Vector3(-1.2f, 0.6f, 4.6f), new Vector3(0, 0.7f, 0), new Vector3(0, 0.8f, 0.4f), 1.9f, 34f, 30f);
            yield return Settle();
            UIRoot.I.WipeOpen();
            yield return WaitShot(1.9f);
            if (!IntroSkip && rv != null && rv.Rig != null)
            {
                Stage.I.Cinematic(rv.Rig.transform, new Vector3(2.2f, 0.55f, 5.4f), new Vector3(1.0f, 0.75f, 4.2f), new Vector3(0, 0.7f, 0), new Vector3(0, 0.9f, 0.5f), 1.9f, 32f, 28f, 0.75f);
                yield return WaitShot(1.9f);
            }
            if (!IntroSkip)
            {
                Stage.I.Cinematic(pt, new Vector3(-0.8f, 1.6f, -9.5f), new Vector3(-1.9f, 2.4f, -12.5f), new Vector3(-1.75f, 0.9f, 6f), new Vector3(-1.75f, 1.0f, 12f), 1.6f, 40f, 46f);
                yield return WaitShot(1.6f);
            }
            Stage.I.BeginRace(me.Rig.transform, rv != null && rv.Rig != null ? rv.Rig.transform : null, IntroSkip ? 0.5f : 0.9f);      // kamera yan kadraja suzulerek oturur

            // ---- geri sayim + yaris
            StageNow = RaceStage.Countdown;
            Clock = 0f; CountNumber = 4; _acc = 0f; _finishWait = 0f; _slowmo = false;
            _leftSeen = LeftBtn != null ? LeftBtn.PressCount : 0;
            _rightSeen = RightBtn != null ? RightBtn.PressCount : 0;
            _lastShiftCount = 0; _lastLaunch = LaunchQuality.None; _lastEarly = 0;
            int ticks = 0;
            int startTick = (int)Math.Round(GoAt * DragSimulation.TickRate);
            _resume = 0f;
            bool resuming = false;
            while (StageNow != RaceStage.Done)
            {
                if (_resume > 0f)
                {
                    // uygulamaya geri donuldu: parmaklar yerine gelene kadar yaris bir an bekler
                    if (!resuming) { resuming = true; Fire("race.resume", Pal.Gold2); }
                    _resume -= Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    yield return null;
                    continue;
                }
                resuming = false;
                if (S.Tutorial && !_slowmo)
                {
                    // egitim: vites ani gelince zaman yavaslar, oyuncu yesil bolgeyi gorur
                    var ts = me.Sim;
                    bool teach = StageNow == RaceStage.Racing && ts.Phase == RacePhase.Racing && ts.ShiftCount < 3 && !ts.Shifting && ts.Gear < ts.GearCount && ts.RpmNormalized >= ts.PerfectMinNow - 0.05f;
                    Time.timeScale = teach ? 0.4f : 1f;
                }
                // Consume elapsed time in tick units. A slow frame may straddle green.
                _acc += (double)Time.deltaTime * DragSimulation.TickRate;
                int guard = 0;
                while (_acc >= 1.0 && guard++ < 40)
                {
                    _acc -= 1.0;
                    foreach (var e in S.Entries) if (e.Sim != null) e.PrevDist = e.Sim.DistanceM;
                    StepAll();
                    ticks++;
                    Clock = ticks / (float)DragSimulation.TickRate;
                    if (ticks == startTick)
                    {
                        foreach (var e in S.Entries) e.Sim.SignalGo();
                        if (StageNow == RaceStage.Countdown) StageNow = RaceStage.Racing;
                        if (S.Weather != WeatherKind.Rain) AudioSynth.I.AmbienceCrowd(0.8f);      // GO: kalabalik cosar
                    }
                    else if (ticks == startTick + 5 * DragSimulation.TickRate && S.Weather != WeatherKind.Rain) AudioSynth.I.AmbienceCrowd(0.38f);
                    int num = Math.Max(0, Math.Min(4, (startTick - ticks + DragSimulation.TickRate - 1) / DragSimulation.TickRate));
                    if (num != CountNumber)
                    {
                        CountNumber = num;
                        AudioSynth.I.Play(num == 0 ? Sfx.Go : Sfx.Beep);
                        if (CountTick != null) CountTick(num);
                    }
                }
                float alpha = Mathf.Clamp01((float)_acc);
                foreach (var e in S.Entries) if (e.Rig != null && e.CoastV < 0f) e.Rig.transform.position = new Vector3(e.LaneX, 0f, CarZ(e, alpha));
                WatchPlayer(me);
                if (CheckFinish(me)) break;
                yield return null;
            }
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.6f);
            var result = BuildResult();
            Apply(result);
            StageNow = RaceStage.Done;
            AudioSynth.I.RaceMusic(false);
            UIRoot.I.Go("results", result, false);
        }

        /// <summary>Cizgiyi gecen arac yerinde donmaz: bir an serbest akar, sonra fren yapip durur. Sure ve siralama bitmis olur, yalniz gorunum.</summary>
        void Update()
        {
            if (S == null || (StageNow != RaceStage.Racing && StageNow != RaceStage.Finishing && StageNow != RaceStage.Done)) return;
            float dt = Time.deltaTime;
            foreach (var e in S.Entries)
            {
                if (e.Rig == null || e.Sim == null) continue;
                if (e.CoastV < 0f)
                {
                    if (e.Sim.Phase != RacePhase.Finished && StageNow != RaceStage.Done) continue;
                    e.CoastV = Mathf.Max(0f, e.Sim.SpeedMs); e.CoastM = 0f;
                    e.CoastZ = e.Rig.transform.position.z;
                    e.Rig.BeginCoast(e.CoastV);
                    e.CoastT = 0f;
                }
                e.CoastT += dt;
                float brake = Mathf.Lerp(1.5f, 27f, Mathf.Clamp01((e.CoastT - 0.45f) / 0.7f));      // m/s2: once gaz kesilir, sonra fren
                float v = Mathf.Max(0f, e.CoastV - brake * dt);
                e.CoastM += (e.CoastV + v) * 0.5f * dt;
                float acc = dt > 0f ? (v - e.CoastV) / dt : 0f;
                e.CoastV = v;
                e.Rig.transform.position = new Vector3(e.LaneX, 0f, e.CoastZ + e.CoastM);
                e.Rig.Coast(v, v > 0.05f ? acc : 0f);
            }
        }

        /// <summary>Yeni sahnenin ortam isigi ve ilk kareleri panjur arkasinda oturur: sahne bir an simsiyah gorunmez.</summary>
        static IEnumerator Settle()
        {
            DynamicGI.UpdateEnvironment();
            float t = 0f;
            for (int i = 0; i < 6 || t < 0.30f; i++) { t += Mathf.Min(Time.unscaledDeltaTime, 0.05f); yield return null; }
        }

        IEnumerator WaitShot(float dur)
        {
            float t = 0f;
            while (t < dur && !IntroSkip) { t += Time.deltaTime; yield return null; }
        }

        void StepAll()
        {
            DragInput pin = new DragInput();
            if (LeftBtn != null)
            {
                pin.LeftHeld = LeftBtn.Held;
                if (LeftBtn.PressCount != _leftSeen) { _leftSeen = LeftBtn.PressCount; pin.LeftPressed = true; }
            }
            if (RightBtn != null)
            {
                pin.Throttle = RightBtn.Held;
                if (RightBtn.PressCount != _rightSeen) { _rightSeen = RightBtn.PressCount; if (S.PlayerEntry.Sim.Phase == RacePhase.Racing) pin.ShiftPressed = true; }
            }
            bool nitroBefore = S.PlayerEntry.Sim.NitroActive;
            foreach (var e in S.Entries)
            {
                if (e.Sim.Phase == RacePhase.Finished) continue;
                var inp = e.Player ? pin : e.Ai.Step(e.Sim);
                e.Sim.Step(inp);
            }
            var ps = S.PlayerEntry.Sim;
            if (!nitroBefore && ps.NitroActive)
            {
                AudioSynth.I.Play(Sfx.Nitro, 0.9f);
                Stage.I.Shake(0.5f);
                Prog.Report(Stat.NitroUse);
                Haptics.Pulse(40);
            }
        }

        int _lastEarly;

        void WatchPlayer(RaceEntry me)
        {
            var sim = me.Sim;
            if (sim.LaunchResult != _lastLaunch && sim.LaunchResult != LaunchQuality.None)
            {
                _lastLaunch = sim.LaunchResult;
                switch (sim.LaunchResult)
                {
                    case LaunchQuality.Perfect: Fire("fb.launch_perfect", Pal.Green); AudioSynth.I.Play(Sfx.ShiftPerfect); break;
                    case LaunchQuality.Good: Fire("fb.launch_good", Pal.Gold2); break;
                    case LaunchQuality.WheelSpin: Fire("fb.launch_spin", Pal.Red2); AudioSynth.I.Play(Sfx.Screech, 0.8f); break;
                    default: Fire("fb.launch_bog", Pal.Red2); break;
                }
                Stage.I.Shake(sim.LaunchResult == LaunchQuality.Perfect ? 0.6f : 0.4f);
            }
            if (sim.ShiftCount != _lastShiftCount)
            {
                _lastShiftCount = sim.ShiftCount;
                AudioSynth.I.Play(Sfx.Shift, 0.6f);
                switch (sim.LastShift)
                {
                    case ShiftQuality.Perfect: Fire("fb.shift_perfect", Pal.Green); AudioSynth.I.Play(Sfx.ShiftPerfect, 0.8f); Haptics.Pulse(20); break;
                    case ShiftQuality.Good: Fire("fb.shift_good", Pal.Gold2); break;
                    case ShiftQuality.Early: Fire("fb.shift_early", Pal.Red2); break;
                    case ShiftQuality.Late: Fire("fb.shift_late", Pal.Red2); break;
                }
                Stage.I.Shake(sim.LastShift == ShiftQuality.Perfect ? 0.45f : 0.3f);
                if (sim.LastShift == ShiftQuality.Perfect) Stage.I.Kick(1.0f);
            }
            if (sim.EarlyReleaseCount != _lastEarly)
            {
                _lastEarly = sim.EarlyReleaseCount;
                if (_lastEarly > 0) { Fire("fb.early_release", Pal.Orange); Haptics.Pulse(15); }
            }
            if (sim.FalseStart && StageNow != RaceStage.Finishing)
            {
                Fire("fb.false_start", Pal.Red2);
                StageNow = RaceStage.Finishing;
                _finishWait = 1.6f;
                me.Dq = true;
            }
        }

        void Fire(string key, Color c) { if (Feedback != null) Feedback(key, c); }

        bool CheckFinish(RaceEntry me)
        {
            float dt = Time.unscaledDeltaTime;
            // bitise yakin cekismede agir cekim
            if (!_slowmo && me.Sim.Progress01 > 0.975f && me.Sim.Phase != RacePhase.Finished)
            {
                bool close = false;   // herhangi bir rakiple basa bas
                foreach (var e in S.Entries) if (!e.Player && e.Sim != null && Mathf.Abs(e.Sim.DistanceM - me.Sim.DistanceM) < 9f) close = true;
                if (close)
                {
                    _slowmo = true;
                    Stage.I.FinishShot(me.Rig.transform);
                }
            }
            // agir cekime yumusak girilir, cizgiden sonra yumusak cikilir
            if (_slowmo) Time.timeScale = Mathf.MoveTowards(Time.timeScale, me.Sim.Phase == RacePhase.Finished ? 1f : 0.35f, dt * (me.Sim.Phase == RacePhase.Finished ? 1.5f : 4.5f));

            if (StageNow == RaceStage.Finishing)
            {
                _finishWait -= dt;
                if (_finishWait <= 0f) return true;
                return false;
            }
            if (me.Sim.Phase == RacePhase.Finished)
            {
                StageNow = RaceStage.Finishing;
                bool allDone = true;
                foreach (var e in S.Entries) if (e.Sim.Phase != RacePhase.Finished) allDone = false;
                _finishWait = allDone ? 2.6f : 3.0f;      // cizgiyi gecis ve fren gorulsun
                if (!_slowmo) Stage.I.FinishShot(me.Rig.transform);
                bool first = true;      // cizgiyi kim once gecti: sonuc ekranindan once hemen yazilir
                foreach (var e in S.Entries) if (!e.Player && !e.Dq && e.Sim.Phase == RacePhase.Finished && e.Sim.FinishTimeSec < me.Sim.FinishTimeSec) first = false;
                Fire(first ? "res.won" : "res.lost", first ? Pal.Gold2 : UIX.Snow);
            }
            return false;
        }

        // ---------- sonuc
        RaceResult BuildResult()
        {
            var r = new RaceResult { Session = S };
            var me = S.PlayerEntry;
            // oyuncu erken elendiyse (hatali kalkis) rakipler arka planda yarisi bitirir: gercek sure (tahmini 160 sn degil)
            foreach (var e in S.Entries)
            {
                if (e.Player || e.Ai == null || e.Sim == null || e.Dq) continue;
                if (!e.Sim.GoSignaled) e.Sim.SignalGo();
                int g = 0;
                while (e.Sim.Phase != RacePhase.Finished && g++ < 4000) e.Sim.Step(e.Ai.Step(e.Sim));
            }
            // bitirmeyenler icin tahmini sure
            var times = new List<KeyValuePair<float, RaceEntry>>();
            foreach (var e in S.Entries)
            {
                float t;
                if (e.Dq) t = 999f;
                else if (e.Sim.Phase == RacePhase.Finished) t = e.Sim.FinishTimeSec;
                else
                {
                    float remain = S.Distance + e.Spec.StageGapM - e.Sim.DistanceM;
                    t = e.Sim.TimeSec + remain / Mathf.Max(5f, e.Sim.SpeedMs);
                }
                if (e.Sim.FalseStart) t = 999f;
                times.Add(new KeyValuePair<float, RaceEntry>(t, e));
            }
            times.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i < times.Count; i++) times[i].Value.Place = i + 1;
            r.Place = me.Place;
            r.Won = me.Place == 1 && !me.Dq && !me.Sim.FalseStart;
            r.FalseStart = me.Sim.FalseStart;
            foreach (var kv in times) if (kv.Value == me) r.Time = kv.Key;
            var rv = S.MainRival;
            foreach (var kv in times) if (kv.Value == rv) r.RivalTime = kv.Key;
            r.Reaction = me.Sim.ReactionSec;
            r.RivalReaction = rv != null ? rv.Sim.ReactionSec : 0f;
            r.TopKmh = me.Sim.TopSpeedKmh;
            r.PerfectShifts = me.Sim.PerfectShiftCount;
            r.Shifts = me.Sim.ShiftCount;
            r.Launch = me.Sim.LaunchResult;
            r.NitroSec = me.Spec.NitroDurationSec;
            return r;
        }

        void Apply(RaceResult r)
        {
            PinkGuard.Disarm();
            var p = SaveSystem.P;
            var me = S.PlayerEntry;
            var rv = S.MainRival;
            var car = VehicleCatalog.Get(me.CarId);
            int rivalPr = rv != null ? rv.PR : me.PR;
            long baseReward = Rewards.BaseReward(car.Class, me.PR, rivalPr);
            bool fled = S.BetFled;   // rakip kacti: yaris yapilmadi; galibiyet, gorev ve rekor sayilmaz
            if (!S.Rewardless && !fled)
            {
                p.Races++;
                Ledger.AddWear(me.Look, Ledger.WearPerRace + (r.Launch == LaunchQuality.WheelSpin ? 2 : 0) + (S.Rule == RaceRule.Long ? 2 : 0));
                Prog.Report(Stat.Race);
                if (r.Launch == LaunchQuality.Perfect) { p.PerfectLaunches++; Prog.Report(Stat.PerfectLaunch); }
                p.PerfectShifts += r.PerfectShifts;
                Prog.Report(Stat.PerfectShift, r.PerfectShifts);
            }
            if (r.Won && !S.Rewardless && !fled)
            {
                p.Wins++;
                Prog.Report(Stat.Win);
                if (S.Distance >= 800f) Prog.Report(Stat.Win800);
                if (S.Weather == WeatherKind.Rain || S.Weather == WeatherKind.Snow) Prog.Report(Stat.WetWin);
                if (!r.Fled && r.Time > 1f && r.Time < 900f)
                {
                    if (S.Distance < 800f)
                    {
                        if (p.BestTimeSec <= 0f || r.Time < p.BestTimeSec) p.BestTimeSec = r.Time;
                        int ti = Tracks.IndexOf(S.TrackId);
                        if (ti < p.Best400.Length && (p.Best400[ti] <= 0f || r.Time < p.Best400[ti])) p.Best400[ti] = r.Time;
                    }
                    else if (p.BestTime800 <= 0f || r.Time < p.BestTime800) p.BestTime800 = r.Time;
                }
            }

            switch (S.Mode)
            {
                case RaceMode.Career:
                    {
                        var rival = Career.Rivals[Mathf.Clamp(S.CareerIndex, 0, Career.Count - 1)];
                        bool boss = S.CareerStep >= Career.Steps - 1;
                        if (r.Won && !boss)
                        {
                            // semt ekibi: patrona giden uc yaris
                            var cr = Career.Race(S.CareerIndex, S.CareerStep);
                            bool fresh = S.CareerIndex == p.CareerIndex && S.CareerStep == p.CareerStep;
                            r.Lines.Add(new KeyValuePair<string, long>("res.victory", fresh ? cr.Cash : cr.Cash / 5));
                            if (fresh) { p.CareerStep++; r.CareerAdvanced = true; }
                        }
                        else if (r.Won)
                        {
                            bool first = S.CareerIndex == p.CareerIndex && p.CareerStep >= Career.Steps - 1;   // tam odul yalnizca ilk galibiyette
                            r.Lines.Add(new KeyValuePair<string, long>("res.challenger", first ? rival.CashReward : rival.CashReward / 5));
                            if (first)
                            {
                                r.Gold += rival.GoldReward;
                                if (rival.ProCardReward >= 0) p.ProCards[rival.ProCardReward]++;
                                p.CareerIndex++;
                                p.CareerStep = 0;
                                r.CareerAdvanced = true;
                                if (p.CareerIndex >= Career.Count && !p.EventCarUnlocked)
                                {
                                    p.EventCarUnlocked = true;
                                    if (Ledger.GrantCar(p, Career.EventCarId) == TxResult.Ok) r.WonCarId = Career.EventCarId;
                                    r.CareerComplete = true;
                                }
                            }
                        }
                        break;
                    }
                case RaceMode.Bet:
                    // rakip kacti: bahis henuz kesilmemisti, kazanc = rakibin bahsi
                    if (S.BetFled) { r.Won = true; r.Fled = true; r.Lines.Add(new KeyValuePair<string, long>("res.fled_bonus", S.Bet)); }
                    else if (r.Won) { r.Lines.Add(new KeyValuePair<string, long>("res.bet_win", Rewards.BetPayout(BetMode.OneVsOne, S.Bet, 1))); p.BetWins++; Prog.Report(Stat.BetWin); }
                    break;
                case RaceMode.FourP:
                    {
                        long pay = Rewards.BetPayout(BetMode.FourWinnerShare, S.Bet, r.Place);
                        if (pay > 0) r.Lines.Add(new KeyValuePair<string, long>(r.Place == 1 ? "res.pot_first" : "res.pot_second", pay));
                        if (r.Won) { p.BetWins++; Prog.Report(Stat.BetWin); }
                        break;
                    }
                case RaceMode.PinkSlip:
                    if (r.Won && rv != null)
                    {
                        int[] lv = new int[8];
                        int lvl = 1 + Mathf.RoundToInt(rv.Progress * 9f);
                        for (int i = 0; i < 8; i++) lv[i] = Mathf.Clamp(lvl, 1, 10);
                        var tx = Ledger.GrantCar(p, rv.CarId, lv);
                        if (tx == TxResult.Ok) r.WonCarId = rv.CarId;
                        else r.Lines.Add(new KeyValuePair<string, long>("res.pink_cash", Rewards.PinkDuplicateCash(VehicleCatalog.Get(rv.CarId))));
                        p.PinkWins++;
                        Prog.Report(Stat.PinkWin);
                    }
                    else if (!r.Won)
                    {
                        if (Ledger.LoseCar(p, me.CarId) == TxResult.Ok) r.LostCarId = me.CarId;
                    }
                    break;
                case RaceMode.Quick:
                    if (r.Won) r.Lines.Add(new KeyValuePair<string, long>("res.victory", baseReward));
                    else r.Lines.Add(new KeyValuePair<string, long>("res.participation", baseReward / 5));
                    break;
                case RaceMode.Series:
                    if (r.Won && p.SeriesStep < Career.SeriesRaces)
                    {
                        r.Lines.Add(new KeyValuePair<string, long>("res.victory", Career.SeriesReward(p.SeriesStep)));
                        p.SeriesStep++;
                        if (p.SeriesStep == Career.SeriesRaces / 2) { p.Crates[1]++; r.Lines.Add(new KeyValuePair<string, long>("res.crate_silver", 0)); }
                        if (p.SeriesStep >= Career.SeriesRaces) { r.Gold += 25; r.Lines.Add(new KeyValuePair<string, long>("res.series_done", 100000)); }
                    }
                    break;
                case RaceMode.Cup:
                    if (r.Won)
                    {
                        r.Lines.Add(new KeyValuePair<string, long>("res.victory", baseReward));
                        p.CupWins++;
                        while (p.CupClaimed < Career.CupGoals.Length && p.CupWins >= Career.CupGoals[p.CupClaimed])
                        {
                            r.Lines.Add(new KeyValuePair<string, long>("res.cup_goal|" + Career.CupGoals[p.CupClaimed], Career.CupCash[p.CupClaimed]));
                            r.Gold += Career.CupGold[p.CupClaimed];
                            p.CupClaimed++;
                        }
                    }
                    break;
                case RaceMode.Daily:
                    if (r.Won && p.DailyTrialDay != SaveSystem.Today)
                    {
                        p.DailyTrialDay = SaveSystem.Today;
                        r.Lines.Add(new KeyValuePair<string, long>("res.daily_trial", 30000 + 2000L * p.Level));
                        r.Gold += 5;
                    }
                    break;
            }
            if (!S.Rewardless && r.Won && !r.Fled)
            {
                if (r.Launch == LaunchQuality.Perfect) r.Lines.Add(new KeyValuePair<string, long>("res.perfect_launch", Rewards.PerfectLaunchBonus(baseReward)));
                if (r.PerfectShifts > 0) r.Lines.Add(new KeyValuePair<string, long>("res.perfect_shifts|" + r.PerfectShifts, Rewards.PerfectShiftBonus(baseReward, r.PerfectShifts)));
            }
            long total = 0;
            foreach (var l in r.Lines) total += l.Value;
            r.TotalCash = total;
            // gecmiste net kazanc: yaristan once kesilen bahis/giris ucreti dusulur
            long net = total;
            if ((S.Mode == RaceMode.Bet && !S.BetFled) || S.Mode == RaceMode.FourP) net -= S.Bet;
            if (!S.Rewardless)
            {
                p.Cash += total;
                p.TotalEarned += Math.Max(0, total);
                p.Gold += r.Gold;
                r.Xp = fled ? 60 : (r.Won ? 450 : 150) + r.PerfectShifts * 20 + (r.Launch == LaunchQuality.Perfect ? 50 : 0);
                Prog.AddXp(r.Xp);
                if (r.Won && !fled && p.Wins % 5 == 0) { p.Crates[1]++; r.Lines.Add(new KeyValuePair<string, long>("res.crate_silver", 0)); }
                Prog.AddHistory(new RaceRecord
                {
                    Track = S.TrackId, Mode = S.Mode.ToString(), CarId = me.CarId, Rival = rv != null ? rv.Name : "",
                    Time = r.Time, RivalTime = r.RivalTime, Won = r.Won, Earned = net, UnixMs = SaveSystem.Now
                });
            }
            Prog.Notify();
            SaveSystem.SaveNow();
            AudioSynth.I.Play(r.Won ? Sfx.Win : Sfx.Lose);
            Prog.AnnounceAchievements();
        }

        /// <summary>Rakip bahiste kacarsa yaris yapilmadan sonuc.</summary>
        public void RivalFled()
        {
            S.BetFled = true;
            var r = new RaceResult { Session = S, Won = true, Fled = true, Place = 1 };
            Apply(r);
            Cleanup();
        }

        public void Cleanup()
        {
            Stage.I.EndBet();
            if (S != null)
                foreach (var e in S.Entries) if (e.Rig != null) Destroy(e.Rig.gameObject);
            StageNow = RaceStage.Idle;
            AudioSynth.I.RaceMusic(false);
            AudioSynth.I.StopAmbience(0.6f);
        }
    }

    /// <summary>Ruhsat yarisi surerken uygulama kapatilirsa bir sonraki acilista arac kaybedilir (kacis yolu kapali).</summary>
    public static class PinkGuard
    {
        const string Key = "isy_pink_pending";
        public static void Arm(string carId) { PlayerPrefs.SetString(Key, carId ?? ""); PlayerPrefs.Save(); }
        public static void Disarm() { if (PlayerPrefs.HasKey(Key)) { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); } }
        /// <summary>Acilista cagrilir; yarim kalan ruhsat yarisi varsa araci dusurur. Dusen aracin kimligini dondurur.</summary>
        public static string Resolve()
        {
            if (!PlayerPrefs.HasKey(Key)) return null;
            string id = PlayerPrefs.GetString(Key);
            Disarm();
            if (string.IsNullOrEmpty(id) || SaveSystem.P == null) return null;
            if (Ledger.LoseCar(SaveSystem.P, id) != TxResult.Ok) return null;
            SaveSystem.P.Races++;
            SaveSystem.SaveNow();
            return id;
        }
    }
}
