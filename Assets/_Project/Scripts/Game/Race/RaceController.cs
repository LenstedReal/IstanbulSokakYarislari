// LR / Istanbul Sokak Yarislari - Yaris akisi: yukleme -> (bahis) -> sinematik giris -> geri sayim ->
// sabit adimli fizik (0,02 sn) -> bitis agir cekim -> sonuc ve oduller.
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
        float _acc;
        float _finishWait;
        bool _slowmo;
        int _lastShiftCount;
        LaunchQuality _lastLaunch;
        public event Action<string, Color> Feedback;   // HUD geri bildirimi (anahtar, renk)
        public event Action<int> CountTick;

        void Awake() { I = this; }

        public static float CarZ(RaceEntry e)
        {
            if (e.Sim == null || e.Sim.Spec == null) return -2.4f;
            return e.Sim.DistanceM - e.Sim.Spec.StageGapM - 2.35f;
        }

        // ---------- oturum kurulum yardimcilari
        public static RaceEntry PlayerEntry(string carIdOverride = null)
        {
            var p = SaveSystem.P;
            string id = string.IsNullOrEmpty(carIdOverride) ? p.SelectedCarId : carIdOverride;
            var own = p.Find(id);
            var e = new RaceEntry { Name = p.PlayerName, CarId = id, Player = true, Look = own };
            if (own != null) { e.Spec = CarTuning.Build(id, own.Levels, own.Pro); e.PR = UpgradeMath.PR(VehicleCatalog.Get(id), own.Levels, own.Pro); }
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

        static readonly string[] AiNames = { "Kara Şimşek", "Moda Kuzgunu", "Gece Kartalı", "Haliç Tayfası", "Fener Dumanı", "Eminönü Rüzgarı", "Balat Hayaleti", "Kuzguncuk Tilkisi", "Ataşehir Kurdu", "Maslak Bulutu", "Etiler Gölgesi", "Pendik Kaplanı" };
        static readonly string[] AiPaints = { "", "#1B1E24", "#E8E9EC", "#0F3D91", "#7A0A12", "#2C5E3A", "#C8A13A", "#4A2B6B" };

        /// <summary>Oyuncu PR'ina yakin rastgele rakip (ayni sinif, +-25 PR hedefi).</summary>
        public static RaceEntry MatchRival(int playerPr, CarClass cls, int seed, float skillBase = 0.6f)
        {
            var rng = new System.Random(seed);
            var pool = new List<CarInfo>();
            foreach (var c in VehicleCatalog.All) if (c.Class == cls) pool.Add(c);
            CarInfo best = pool[rng.Next(pool.Count)];
            float prog = 0.5f;
            for (int tries = 0; tries < 12; tries++)
            {
                var c = pool[rng.Next(pool.Count)];
                if (playerPr < c.StockPR - 30 || playerPr > c.MaxPR + 30) continue;
                best = c;
                break;
            }
            int target = playerPr + rng.Next(-20, 26);
            prog = Mathf.Clamp01((target - best.StockPR) / (float)Math.Max(1, best.MaxPR - best.StockPR));
            string name = AiNames[rng.Next(AiNames.Length)];
            return AiEntry(name, best.Id, prog, Mathf.Clamp01(skillBase + (float)rng.NextDouble() * 0.25f), AiPaints[rng.Next(AiPaints.Length)]);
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
            AudioSynth.I.Music(false);
            var loading = UIRoot.I.Get<ScreenLoading>("loading");
            UIRoot.I.Go("loading", "load.track", false);
            Stage.I.HideGarageCar(true);
            float trackPart = 0.7f;
            yield return WorldManager.LoadTrack(s.TrackId, s.Distance, p => loading.SetProgress(p * trackPart));
            // araclar
            int n = s.Entries.Count;
            for (int i = 0; i < n; i++)
            {
                var e = s.Entries[i];
                CarRig rig = null;
                bool lod = !e.Player && n > 2;
                int idx = i;
                yield return CarRig.Spawn(e.CarId, e.Look, lod, r => rig = r);
                loading.SetProgress(trackPart + (1f - trackPart) * (idx + 1) / (float)n);
                if (rig == null) continue;
                rig.transform.SetParent(transform, false);
                e.Rig = rig;
                rig.IsPlayer = e.Player;
                rig.Drive = e.Spec.Drive;
                rig.EnableHeadlights(e.Player);
                rig.AttachVoice(e.Player ? 1f : 0.35f);
            }
            // seritler
            if (n == 2) { s.Entries[0].LaneX = 1.75f; s.Entries[1].LaneX = -1.75f; }
            else
            {
                float[] lanes = { 3.75f, 1.25f, -1.25f, -3.75f };
                for (int i = 0; i < n; i++) s.Entries[i].LaneX = lanes[Mathf.Min(i, 3)];
            }
            var track = Tracks.Get(s.TrackId);
            int seed = Environment.TickCount;
            foreach (var e in s.Entries)
            {
                e.Spec.TrackLengthM = s.Distance;
                e.Sim = new DragSimulation();
                e.Sim.Reset(e.Spec, track.Grip);
                if (!e.Player) e.Ai = new AIDriver(e.Skill, seed++);
                if (e.Rig != null) { e.Rig.Sim = e.Sim; PlaceCar(e); }
            }
            loading.SetProgress(1f);
            yield return new WaitForSecondsRealtime(0.15f);

            if (s.Mode == RaceMode.Bet || s.Mode == RaceMode.PinkSlip)
            {
                StageNow = RaceStage.Bet;
                var me = s.PlayerEntry; var rv = s.MainRival;
                Stage.I.EnterBet(me.Rig != null ? me.Rig.transform : null, rv.Rig != null ? rv.Rig.transform : null);
                if (WorldManager.I != null) WorldManager.I.Follow = Stage.I.Cam.transform;
                UIRoot.I.Go("bet", s, false);
                yield break;   // bahis ekrani StartRace ya da Abort cagirir
            }
            StartRace();
        }

        void PlaceCar(RaceEntry e)
        {
            if (e.Rig == null) return;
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
            StopAllCoroutines();
            Cleanup();
            Time.timeScale = 1f;
            GameFlow.ReturnToGarage();
        }

        IEnumerator RaceCo()
        {
            foreach (var e in S.Entries) PlaceCar(e);
            var me = S.PlayerEntry;
            var rv = S.MainRival;
            Stage.I.BeginRace(me.Rig.transform, rv != null && rv.Rig != null ? rv.Rig.transform : null);

            // ---- sinematik giris (dokunarak atlanabilir)
            StageNow = RaceStage.Intro;
            IntroSkip = false;
            UIRoot.I.Go("race", this, false);
            var pt = me.Rig.transform;
            Stage.I.Cinematic(pt, new Vector3(-2.6f, 0.45f, 6.2f), new Vector3(-1.2f, 0.6f, 4.6f), new Vector3(0, 0.7f, 0), new Vector3(0, 0.8f, 0.4f), 1.7f, 34f, 30f);
            AudioSynth.I.Play(Sfx.Whoosh, 0.7f);
            yield return WaitShot(1.7f);
            if (!IntroSkip && rv != null && rv.Rig != null)
            {
                Stage.I.Cinematic(rv.Rig.transform, new Vector3(2.2f, 0.55f, 5.4f), new Vector3(1.0f, 0.75f, 4.2f), new Vector3(0, 0.7f, 0), new Vector3(0, 0.9f, 0.5f), 1.5f, 32f, 28f);
                yield return WaitShot(1.5f);
            }
            if (!IntroSkip)
            {
                Stage.I.Cinematic(pt, new Vector3(-0.8f, 1.6f, -9.5f), new Vector3(-1.9f, 2.4f, -12.5f), new Vector3(-1.75f, 0.9f, 6f), new Vector3(-1.75f, 1.0f, 12f), 1.6f, 40f, 46f);
                yield return WaitShot(1.6f);
            }
            Stage.I.BeginRace(me.Rig.transform, rv != null && rv.Rig != null ? rv.Rig.transform : null);

            // ---- geri sayim + yaris
            StageNow = RaceStage.Countdown;
            Clock = 0f; CountNumber = 4; _acc = 0f; _finishWait = 0f; _slowmo = false;
            _leftSeen = LeftBtn != null ? LeftBtn.PressCount : 0;
            _rightSeen = RightBtn != null ? RightBtn.PressCount : 0;
            _lastShiftCount = 0; _lastLaunch = LaunchQuality.None;
            bool goSent = false;
            while (StageNow != RaceStage.Done)
            {
                float dt = Time.deltaTime;
                Clock += dt;
                // geri sayim sesleri
                int num = Clock < 1.2f ? 4 : (Clock < 2.2f ? 3 : (Clock < 3.2f ? 2 : (Clock < GoAt ? 1 : 0)));
                if (num != CountNumber)
                {
                    CountNumber = num;
                    if (num > 0 && num < 4) AudioSynth.I.Play(Sfx.Beep);
                    if (num == 0) AudioSynth.I.Play(Sfx.Go);
                    if (CountTick != null) CountTick(num);
                }
                if (!goSent && Clock >= GoAt)
                {
                    goSent = true;
                    foreach (var e in S.Entries) e.Sim.SignalGo();
                    StageNow = RaceStage.Racing;
                }
                // sabit adim fizik
                _acc += dt;
                int guard = 0;
                while (_acc >= DragSimulation.FixedDt && guard++ < 10)
                {
                    _acc -= DragSimulation.FixedDt;
                    StepAll();
                }
                foreach (var e in S.Entries) if (e.Rig != null) e.Rig.transform.position = new Vector3(e.LaneX, 0f, CarZ(e));
                WatchPlayer(me);
                if (CheckFinish(me)) break;
                yield return null;
            }
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.6f);
            var result = BuildResult();
            Apply(result);
            StageNow = RaceStage.Done;
            UIRoot.I.Go("results", result, false);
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
                Stage.I.Shake(0.8f);
                Prog.Report(Stat.NitroUse);
                Haptics.Pulse(40);
            }
        }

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
                Stage.I.Shake(0.5f);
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
                Stage.I.Shake(0.35f);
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
                var rv = S.MainRival;
                if (rv != null && Mathf.Abs(rv.Sim.DistanceM - me.Sim.DistanceM) < 9f)
                {
                    _slowmo = true;
                    Time.timeScale = 0.35f;
                    Stage.I.FinishShot(me.Rig.transform);
                }
            }
            if (_slowmo && me.Sim.Phase == RacePhase.Finished) { Time.timeScale = Mathf.MoveTowards(Time.timeScale, 1f, dt * 1.5f); }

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
                _finishWait = allDone ? 1.2f : 2.4f;
                if (!_slowmo) Stage.I.FinishShot(me.Rig.transform);
            }
            return false;
        }

        // ---------- sonuc
        RaceResult BuildResult()
        {
            var r = new RaceResult { Session = S };
            var me = S.PlayerEntry;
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
            var p = SaveSystem.P;
            var me = S.PlayerEntry;
            var rv = S.MainRival;
            var car = VehicleCatalog.Get(me.CarId);
            int rivalPr = rv != null ? rv.PR : me.PR;
            long baseReward = Rewards.BaseReward(car.Class, me.PR, rivalPr);
            if (!S.Rewardless)
            {
                p.Races++;
                Prog.Report(Stat.Race);
                if (r.Launch == LaunchQuality.Perfect) { p.PerfectLaunches++; Prog.Report(Stat.PerfectLaunch); }
                p.PerfectShifts += r.PerfectShifts;
                Prog.Report(Stat.PerfectShift, r.PerfectShifts);
            }
            if (r.Won && !S.Rewardless)
            {
                p.Wins++;
                Prog.Report(Stat.Win);
                if (S.Distance >= 800f) Prog.Report(Stat.Win800);
                if (Tracks.Get(S.TrackId).Wet >= 0.5f) Prog.Report(Stat.WetWin);
                if (!r.Fled && r.Time > 1f && r.Time < 900f)
                {
                    if (S.Distance < 800f) { if (p.BestTimeSec <= 0f || r.Time < p.BestTimeSec) p.BestTimeSec = r.Time; }
                    else if (p.BestTime800 <= 0f || r.Time < p.BestTime800) p.BestTime800 = r.Time;
                }
            }

            switch (S.Mode)
            {
                case RaceMode.Career:
                    {
                        var rival = Career.Rivals[Mathf.Clamp(S.CareerIndex, 0, Career.Count - 1)];
                        if (r.Won)
                        {
                            r.Lines.Add(new KeyValuePair<string, long>("res.challenger", rival.CashReward));
                            r.Gold += rival.GoldReward;
                            if (rival.ProCardReward >= 0) p.ProCards[rival.ProCardReward]++;
                            if (S.CareerIndex == p.CareerIndex)
                            {
                                p.CareerIndex++;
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
                    if (S.BetFled) { r.Won = true; r.Fled = true; r.Lines.Add(new KeyValuePair<string, long>("res.fled_bonus", S.Bet)); p.Cash += S.Bet; }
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
                        else r.Lines.Add(new KeyValuePair<string, long>("res.pink_cash", VehicleCatalog.Get(rv.CarId).PriceCurrency == Currency.Cash ? VehicleCatalog.Get(rv.CarId).Price / 2 : 500000));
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
            if (S.Mode == RaceMode.Bet && S.BetFled) total -= S.Bet;   // nakit zaten eklendi
            r.TotalCash = total;
            if (!S.Rewardless)
            {
                p.Cash += total;
                p.TotalEarned += Math.Max(0, total);
                p.Gold += r.Gold;
                r.Xp = (r.Won ? 450 : 150) + r.PerfectShifts * 20 + (r.Launch == LaunchQuality.Perfect ? 50 : 0);
                Prog.AddXp(r.Xp);
                if (r.Won && p.Crates != null && p.Races % 5 == 0) { p.Crates[1]++; r.Lines.Add(new KeyValuePair<string, long>("res.crate_silver", 0)); }
                Prog.AddHistory(new RaceRecord
                {
                    Track = S.TrackId, Mode = S.Mode.ToString(), CarId = me.CarId, Rival = rv != null ? rv.Name : "",
                    Time = r.Time, RivalTime = r.RivalTime, Won = r.Won, Earned = total, UnixMs = SaveSystem.Now
                });
            }
            if (S.Mode == RaceMode.Bet && S.BetFled) r.TotalCash = S.Bet;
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
            if (S != null)
                foreach (var e in S.Entries) if (e.Rig != null) Destroy(e.Rig.gameObject);
            StageNow = RaceStage.Idle;
        }
    }
}
