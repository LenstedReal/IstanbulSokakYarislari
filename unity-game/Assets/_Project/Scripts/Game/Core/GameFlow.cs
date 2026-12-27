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
        public string TestCarId;
        public bool Tutorial;
        public MapRequest(RaceMode m) { Mode = m; }
    }

    public static class GameFlow
    {
        public const string GarageTrack = "bogaz";
        public static MonoBehaviour Runner;

        public static void ReturnToGarage(string screen = "garage", object arg = null)
        {
            Runner.StartCoroutine(ReturnCo(screen, arg));
        }

        static IEnumerator ReturnCo(string screen, object arg)
        {
            yield return UIRoot.I.FadeTo(1f, 0.2f);
            if (RaceController.I != null) RaceController.I.Cleanup();
            Time.timeScale = 1f;
            GameSettings.KeepAwake(false);
            var loading = UIRoot.I.Get<ScreenLoading>("loading");
            bool needTrack = WorldManager.I.Current == null || WorldManager.I.Current.Id != GarageTrack;
            if (needTrack) UIRoot.I.Go("loading", "load.garage", false);
            yield return UIRoot.I.FadeTo(0f, 0.15f);
            Weather.Now = Weather.Default(Tracks.Get(GarageTrack));
            yield return WorldManager.LoadTrack(GarageTrack, 400f, p => loading.SetProgress(p * 0.8f));
            var p0 = SaveSystem.P;
            yield return Stage.I.ShowGarageCar(p0.SelectedCarId, p0.Find(p0.SelectedCarId));
            loading.SetProgress(1f);
            Stage.I.EnterGarage();
            AudioSynth.I.Music(true);
            bool newSeason = Prog.RollSeason();
            UIRoot.I.Go(screen, arg, false);
            if (newSeason) UIRoot.I.ToastAchievement(Loc.T("pass.new_season", SaveSystem.P.SeasonNo));
        }

        /// <summary>Harita secimi sonrasi: oturumu kur ve yarisi baslat.</summary>
        public static void Launch(MapRequest req, string trackId, float distance)
        {
            var p = SaveSystem.P;
            var s = new RaceSession { Mode = req.Mode, TrackId = trackId, Distance = distance, CareerIndex = req.CareerIndex, Tutorial = req.Tutorial, Weather = req.Tutorial ? WeatherKind.Clear : Weather.For(req.Mode, Tracks.Get(trackId)) };
            var me = RaceController.PlayerEntry(req.TestCarId);
            s.Entries.Add(me);
            var car = VehicleCatalog.Get(me.CarId);
            int seed = (int)(SaveSystem.Now % 100000);
            switch (req.Mode)
            {
                case RaceMode.Career:
                    {
                        var rv = Career.Rivals[Mathf.Clamp(req.CareerIndex, 0, Career.Count - 1)];
                        var e = RaceController.AiEntry(rv.Name, rv.CarId, rv.Progress, rv.Skill, "");
                        s.Entries.Add(e);
                        break;
                    }
                case RaceMode.FourP:
                    s.Bet = FourPFee(car.Class);
                    if (p.Cash < s.Bet) { UIRoot.I.TxError(TxResult.NotEnoughCash); ReturnToGarage(); return; }
                    for (int i = 0; i < 3; i++)
                    {
                        // ayni isim ya da ayni arac + renk iki kez cikmasin
                        RaceEntry e = null;
                        for (int tryN = 0; tryN < 24; tryN++)
                        {
                            e = RaceController.MatchRival(me.PR, car.Class, seed + i * 31 + tryN * 977, 0.48f + i * 0.08f);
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
                case RaceMode.Test:
                    if (req.Tutorial) { s.Entries.Add(RaceController.AiEntry(Career.Rivals[0].Name, Career.Rivals[0].CarId, 0f, 0.05f, "#0F3D91")); break; }
                    s.Entries.Add(RaceController.MatchRival(me.PR, car.Class, seed, 0.55f));
                    break;
                default:
                    s.Entries.Add(RaceController.MatchRival(me.PR, car.Class, seed, req.Mode == RaceMode.Daily ? 0.62f : 0.55f));
                    break;
            }
            Stage.I.HideGarageCar(true);
            RaceController.I.Begin(s);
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
