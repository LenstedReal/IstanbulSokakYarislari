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
            var loading = UIRoot.I.Get<ScreenLoading>("loading");
            bool needTrack = WorldManager.I.Current == null || WorldManager.I.Current.Id != GarageTrack;
            if (needTrack) UIRoot.I.Go("loading", "load.garage", false);
            yield return UIRoot.I.FadeTo(0f, 0.15f);
            yield return WorldManager.LoadTrack(GarageTrack, 400f, p => loading.SetProgress(p * 0.8f));
            var p0 = SaveSystem.P;
            yield return Stage.I.ShowGarageCar(p0.SelectedCarId, p0.Find(p0.SelectedCarId));
            loading.SetProgress(1f);
            Stage.I.EnterGarage();
            AudioSynth.I.Music(true);
            UIRoot.I.Go(screen, arg, false);
        }

        /// <summary>Harita secimi sonrasi: oturumu kur ve yarisi baslat.</summary>
        public static void Launch(MapRequest req, string trackId, float distance)
        {
            var p = SaveSystem.P;
            var s = new RaceSession { Mode = req.Mode, TrackId = trackId, Distance = distance, CareerIndex = req.CareerIndex };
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
                    for (int i = 0; i < 3; i++) s.Entries.Add(RaceController.MatchRival(me.PR, car.Class, seed + i * 31, 0.36f + i * 0.08f));
                    s.Bet = FourPFee(car.Class);
                    p.Cash -= s.Bet;
                    Prog.Notify();
                    break;
                case RaceMode.PinkSlip:
                    {
                        var e = RaceController.MatchRival(me.PR, car.Class, seed, 0.45f);
                        // ruhsat yarisi: ayni sinif ve +-25 PR
                        e.Progress = Mathf.Clamp01(e.Progress);
                        s.Entries.Add(e);
                        break;
                    }
                default:
                    s.Entries.Add(RaceController.MatchRival(me.PR, car.Class, seed, req.Mode == RaceMode.Daily ? 0.50f : 0.42f));
                    break;
            }
            Stage.I.HideGarageCar(true);
            RaceController.I.Begin(s);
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
