// LR / Istanbul Sokak Yarislari - Ekranlar arasi oyun akisi ve yaris oturumu kurulumu.
using System.Collections;
using LR.Economy;
using UnityEngine;

namespace LR.Game
{
    public sealed class MapRequest
    {
        public RaceMode Mode;
        public int CareerIndex = -1;
        public int CareerStep = -1;
        public RaceRule Rule;
        public Tyre Tyre;
        public int WeatherPick = -1;     // test surusunde oyuncunun sectigi hava
        public int PartPick = -1;        // ve saat
        public string TestCarId;
        public int Table;                // dort kisilik yarista masa: 0 sokak, 1 gece, 2 buyuk
        public bool Tutorial;
        public MapRequest(RaceMode m) { Mode = m; }
    }

    public static class GameFlow
    {
        public const string GarageTrack = "bogaz";
        public static MonoBehaviour Runner;

        public static void ReturnToGarage(string screen = "garage", object arg = null)
        {
            if (Time.unscaledTime - _returnAt < 0.8f) return;      // ayni anda iki donus baslamaz
            _returnAt = Time.unscaledTime;
            Runner.StartCoroutine(ReturnCo(screen, arg));
        }

        static float _returnAt = -10f;
        static bool _opened;      // acilis filmi uygulama basina bir kez

        static IEnumerator ReturnCo(string screen, object arg)
        {
            bool first = !_opened;      // oyun yeni acildi: yukleme boyunca acilis filmi oynar
            if (!first) yield return UIRoot.I.WipeClose();      // eski ekran ve sahne degisimi panjur arkasinda kalir
            if (RaceController.I != null) RaceController.I.Cleanup();
            Time.timeScale = 1f;
            GameSettings.KeepAwake(false);
            var loading = UIRoot.I.Get<ScreenLoading>("loading");
            bool needTrack = first || WorldManager.I.Current == null || WorldManager.I.Current.Id != GarageTrack;
            if (needTrack)
            {
                UIRoot.I.Go("loading", first ? "opening" : "load.garage", false);
                if (!first) UIRoot.I.WipeOpen();
                while (!loading.FilmReady) yield return null;
            }
            _opened = true;
            Weather.Now = Weather.Default(Tracks.Get(GarageTrack));
            Weather.Part = DayPart.Night;
            yield return WorldManager.LoadTrack(GarageTrack, 400f, p => loading.SetProgress(p * 0.8f));
            var p0 = SaveSystem.P;
            yield return Stage.I.ShowGarageCar(p0.SelectedCarId, p0.Find(p0.SelectedCarId));
            if (needTrack)
            {
                loading.SetProgress(1f);
                // film bitsin / cubuk dolsun, sonra garaj turuncu panjurla acilir
                for (float w = 0f; w < (first ? 14f : 3.4f) && !loading.Done; w += Time.unscaledDeltaTime) yield return null;
                yield return UIRoot.I.WipeClose();
            }
            Stage.I.EnterGarage();
            AudioSynth.I.Music(true);
            bool newSeason = Prog.RollSeason();
            UIRoot.I.Go(screen, arg, false);
            for (int i = 0; i < 4; i++) yield return null;      // yeni ekran ve garaj isigi panjur acilmadan oturur
            UIRoot.I.WipeOpen();
            if (newSeason) UIRoot.I.ToastAchievement(Loc.T("pass.new_season", SaveSystem.P.SeasonNo));
        }

        /// <summary>Harita secimi sonrasi: oturumu kur ve yarisi baslat.</summary>
        public static void Launch(MapRequest req, string trackId, float distance)
        {
            var p = SaveSystem.P;
            if (req.Mode == RaceMode.Daily && p.DailyTrialDay == SaveSystem.Today) { ReturnToGarage("modes"); return; }
            var s = new RaceSession { Mode = req.Mode, TrackId = trackId, Distance = distance, CareerIndex = req.CareerIndex, CareerStep = req.CareerStep, Rule = req.Rule, Tyre = req.Tyre, Tutorial = req.Tutorial,
                Weather = req.Tutorial ? WeatherKind.Clear : (req.WeatherPick >= 0 ? (WeatherKind)req.WeatherPick : Weather.ForRule(req.Rule, Weather.For(req.Mode, Tracks.Get(trackId)))),
                Part = req.Tutorial ? DayPart.Night : (req.PartPick >= 0 ? (DayPart)req.PartPick : Weather.PartFor(req.Mode, Tracks.Get(trackId), req.CareerIndex, req.CareerStep)) };
            var me = RaceController.PlayerEntry(req.TestCarId, req.Mode == RaceMode.Series);
            s.Entries.Add(me);
            var car = VehicleCatalog.Get(me.CarId);
            int seed = (int)(SaveSystem.Now % 100000);
            switch (req.Mode)
            {
                case RaceMode.Career:
                    {
                        var rv = Career.Race(req.CareerIndex, req.CareerStep);
                        var e = RaceController.AiEntry(rv.Name, rv.CarId, rv.Progress, rv.Skill, "");
                        s.Entries.Add(e);
                        break;
                    }
                case RaceMode.FourP:
                    s.Bet = FourPFee(car.Class, req.Table);
                    if (p.Cash < s.Bet) { UIRoot.I.TxError(TxResult.NotEnoughCash); ReturnToGarage(); return; }
                    for (int i = 0; i < 3; i++)
                    {
                        // ayni isim ya da ayni arac + renk iki kez cikmasin
                        RaceEntry e = null;
                        for (int tryN = 0; tryN < 24; tryN++)
                        {
                            e = RaceController.MatchRival(me.PR, car.Class, seed + i * 31 + tryN * 977, 0.48f + i * 0.08f + req.Table * 0.09f);      // buyuk masada rakipler daha usta
                            bool clash = false;
                            foreach (var o in s.Entries)
                                if (o.Name == e.Name || (!o.Player && o.CarId == e.CarId && o.Look != null && o.Look.PaintHex == e.Look.PaintHex)) clash = true;
                            if (!clash) break;
                        }
                        s.Entries.Add(e);
                    }
                    p.Cash -= s.Bet;
                    Prog.Notify();
                    break;
                case RaceMode.Series:
                    s.Entries.Add(RaceController.MatchRival(me.PR + 6, car.Class, (int)(p.SeriesWeek % 100000) * 101 + p.SeriesStep * 7, 0.18f + 0.025f * p.SeriesStep));
                    break;
                case RaceMode.Test:
                    if (req.Tutorial) { s.Entries.Add(RaceController.AiEntry(Career.Rivals[0].Name, Career.Rivals[0].CarId, 0f, 0.05f, "#0F3D91")); break; }
                    s.Entries.Add(RaceController.MatchRival(me.PR, car.Class, seed, 0.55f));
                    break;
                default:
                    s.Entries.Add(RaceController.MatchRival(me.PR, car.Class, seed, req.Mode == RaceMode.Daily ? 0.62f : 0.55f));
                    break;
            }
            RaceController.I.Begin(s);      // garajdaki arac panjur kapaninca gizlenir
        }

        /// <summary>Kariyer: verilen ya da siradaki yarisi dogrudan baslatir (pist ve kural yarisa bagli).</summary>
        public static void LaunchCareer(int boss = -1, int step = -1)
        {
            var p = SaveSystem.P;
            if (boss < 0) { boss = p.CareerIndex; step = p.CareerStep; }
            if (boss >= Career.Count) { ReturnToGarage("career"); return; }
            var r = Career.Race(boss, step);
            Launch(new MapRequest(RaceMode.Career) { CareerIndex = boss, CareerStep = step, Rule = r.Rule }, CareerTrack(boss, step), r.Rule == RaceRule.Long ? 800f : 400f);
        }

        public static string CareerTrack(int boss, int step) { return Tracks.All[(boss + step + 1) % Tracks.All.Length].Id; }

        static long Week { get { return SaveSystem.Today / 7; } }

        /// <summary>Haftanin odunc arac serisi; yeni haftada basa doner.</summary>
        public static void RollSeries()
        {
            var p = SaveSystem.P;
            if (p.SeriesWeek == Week) return;
            p.SeriesWeek = Week; p.SeriesStep = 0;
            SaveSystem.MarkDirty();
        }
        public static string SeriesCar() { return Career.SeriesCar(Week); }

        public static void LaunchSeries()
        {
            RollSeries();
            var p = SaveSystem.P;
            if (p.SeriesStep >= Career.SeriesRaces) { ReturnToGarage("modes"); return; }
            Launch(new MapRequest(RaceMode.Series) { TestCarId = SeriesCar() }, Tracks.All[p.SeriesStep % Tracks.All.Length].Id, p.SeriesStep % 4 == 3 ? 800f : 400f);
        }

        /// <summary>Uc gunluk turnuva; sure bitince galibiyetler sifirlanir.</summary>
        public static void RollCup()
        {
            var p = SaveSystem.P;
            long id = Career.CupId(SaveSystem.Today);
            if (p.CupNo == id) return;
            p.CupNo = id; p.CupWins = 0; p.CupClaimed = 0;
            SaveSystem.MarkDirty();
        }

        public static void LaunchCup()
        {
            RollCup();
            var rule = Career.CupRule(SaveSystem.Today);
            Launch(new MapRequest(RaceMode.Cup) { Rule = rule }, Tracks.All[SaveSystem.P.CupWins % Tracks.All.Length].Id, rule == RaceRule.Long ? 800f : 400f);
        }

        /// <summary>Egitim yarisi: oyuncunun kendi araci, acik hava, kolay rakip. Odul ve kayip yok.</summary>
        public static void LaunchTutorial()
        {
            Launch(new MapRequest(RaceMode.Test) { Tutorial = true, TestCarId = SaveSystem.P.SelectedCarId }, "taksim", 400f);
        }

        public static long FourPFee(CarClass c)
        {
            switch (c) { case CarClass.S: return 60000; case CarClass.A: return 25000; default: return 8000; }
        }

        /// <summary>Masanin giris ucreti: 1, 2,5 ya da 6 kat.</summary>
        public static long FourPFee(CarClass c, int table)
        {
            long f = FourPFee(c);
            return table >= 2 ? f * 6 : (table == 1 ? f * 5 / 2 : f);
        }

        public static long BetLimit(CarClass c)
        {
            switch (c) { case CarClass.S: return Rewards.MaxBet; case CarClass.A: return 350000; default: return 150000; }
        }

        /// <summary>Gunluk deneme: her gun farkli, oyuncunun sahip olmadigi bir arac.</summary>
        public static string DailyTrialCar()
        {
            var p = SaveSystem.P;
            var rng = new System.Random((int)(SaveSystem.Today % 100000) * 31 + 7);
            for (int i = 0; i < 30; i++)
            {
                var c = VehicleCatalog.All[rng.Next(VehicleCatalog.All.Length)];
                if (p.Find(c.Id) == null) return c.Id;
            }
            return VehicleCatalog.All[rng.Next(VehicleCatalog.All.Length)].Id;
        }
    }
}
