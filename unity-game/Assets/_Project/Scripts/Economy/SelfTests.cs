// LR / Istanbul Sokak Yarislari - Paketsiz oz-testler (Editor menusu ve build sirasinda calisir).
using System;
using System.Collections.Generic;
using LR.SharedPhysics;

namespace LR.Economy
{
    public static class SelfTests
    {
        public static List<string> Run(out int passed)
        {
            var fails = new List<string>();
            int okCount = 0;
            Action<bool, string> check = (ok, msg) => { if (ok) okCount++; else fails.Add(msg); };

            // Katalog
            var ids = new HashSet<string>();
            foreach (var c in VehicleCatalog.All) check(ids.Add(c.Id), "Tekrarlanan arac kimligi: " + c.Id);
            check(VehicleCatalog.All.Length == 21, "Katalogda 21 arac olmali");

            // Kalibrasyon: stok ve maks sureler
            foreach (var c in VehicleCatalog.All)
            {
                var s0 = CarTuning.BuildForProgress(c, 0f);
                float t0 = ReferenceDriver.PerfectRunTime(s0, 1f);
                check(Math.Abs(t0 - c.StockSec) < 0.08f, c.Id + " stok sure " + t0.ToString("0.000") + " hedef " + c.StockSec);
                var s1 = CarTuning.BuildForProgress(c, 1f);
                float t1 = ReferenceDriver.PerfectRunTime(s1, 1f);
                check(Math.Abs(t1 - c.MaxSec) < 0.08f, c.Id + " maks sure " + t1.ToString("0.000") + " hedef " + c.MaxSec);
            }

            var spec = CarTuning.BuildForProgress(VehicleCatalog.Get("kivilcim_88"), 0f);

            const int Rate = DragSimulation.TickRate;
            // Kilit basili tutulur: arac yesilden once kipirdamaz, yesil adiminda tepki 0 ile kalkar
            {
                var sim = new DragSimulation(); sim.Reset(spec, 1f);
                for (int i = 0; i < Rate * 2; i++) sim.Step(new DragInput { Throttle = true, LeftPressed = i == Rate, LeftHeld = i >= Rate });
                check(sim.Phase == RacePhase.Staging && sim.Armed && sim.DistanceM <= 0f, "Kilitli arac yesilden once kalkmamali");
                sim.SignalGo();
                sim.Step(new DragInput { Throttle = true, LeftHeld = true });
                check(sim.Phase == RacePhase.Racing && sim.ReactionSec <= 0f && !sim.FalseStart, "Kilitli arac yesil adiminda kalkmali");
                for (int i = 0; i < Rate * 3; i++) sim.Step(new DragInput { Throttle = true });
                check(sim.CrossedLine && sim.ReactionSec <= 0f, "Cizgi gecisi tepki suresini degistirmemeli");
            }
            // Kilit erken birakilir ve frene basilmaz: cizgi yesilden once gecilir, elenir
            {
                var sim = new DragSimulation(); sim.Reset(spec, 1f);
                for (int i = 0; i < Rate * 4; i++) sim.Step(new DragInput { Throttle = true, LeftPressed = i == Rate / 2, LeftHeld = i >= Rate / 2 && i < Rate });
                check(sim.EarlyReleaseCount == 1 && sim.FalseStart, "Yesilden once cizgiyi gecen elenmeli");
            }
            // Erken birakir ama frenle cizgiden once durur: elenmez
            {
                var sim = new DragSimulation(); sim.Reset(spec, 1f);
                bool brake = false;
                for (int i = 0; i < Rate * 4; i++)
                {
                    if (sim.DistanceM > 0.8f) brake = true;
                    sim.Step(new DragInput { Throttle = true, LeftPressed = i == Rate / 2, LeftHeld = (i >= Rate / 2 && i < Rate) || brake });
                }
                check(!sim.FalseStart && sim.DistanceM < spec.StageGapM, "Frenle bekleyen arac elenmemeli");
            }
            // Uygulama odagi kaybetti: kilit acilir, arac yurumez; yesilden sonra dokunus ayni adimda kaldirir
            {
                var sim = new DragSimulation(); sim.Reset(spec, 1f);
                for (int i = 0; i < Rate; i++) sim.Step(new DragInput { Throttle = true, LeftPressed = i == 10, LeftHeld = i >= 10 });
                sim.Disarm();
                for (int i = 0; i < Rate; i++) sim.Step(new DragInput { Throttle = true });
                check(sim.Phase == RacePhase.Staging && !sim.FalseStart, "Odak kaybi araci yurutmemeli");
                sim.SignalGo();
                for (int i = 0; i < 10; i++) sim.Step(new DragInput { Throttle = true });
                sim.Step(new DragInput { Throttle = true, LeftPressed = true });
                check(sim.Phase == RacePhase.Racing && Math.Abs(sim.ReactionSec - 0.1f) < 0.006f, "Yesilden sonraki dokunus aninda kaldirmali");
            }
            // Lastik/suspansiyon/fren etkileri kuru pistte katalog suresini bozmaz, islak pistte lastik ise yarar
            foreach (var c in VehicleCatalog.All)
            {
                var full = new[] { 1, 1, 1, 1, 10, 10, 10, 1 };
                var none = new int[8];
                var sp = CarTuning.Build(c.Id, full, none);
                float want = CarTuning.TargetTime(c, UpgradeMath.Progress(full, none));
                check(Math.Abs(ReferenceDriver.PerfectRunTime(sp, 1f) - want) < 0.10f, c.Id + " parca etkisi kuru sureyi bozdu");
                var raw = CarTuning.BuildForProgress(c, UpgradeMath.Progress(full, none));
                check(ReferenceDriver.PerfectRunTime(sp, 0.72f) <= ReferenceDriver.PerfectRunTime(raw, 0.72f) + 0.03f, c.Id + " lastik islakta ise yaramali");
            }
            // Hic kalkis yapilmazsa CIK+0.5 sn'de zayif kalkis
            {
                var sim = new DragSimulation(); sim.Reset(spec, 1f);
                sim.SignalGo();
                for (int i = 0; i < DragSimulation.TickRate; i++) sim.Step(new DragInput());
                check(sim.Phase == RacePhase.Racing && sim.LaunchResult == LaunchQuality.Bog, "Zorunlu kalkis zayif olmali");
            }
            // Nitro CIK'tan once calismaz
            {
                var sim = new DragSimulation(); sim.Reset(spec, 1f);
                sim.Step(new DragInput { LeftPressed = true });
                for (int i = 0; i < 10; i++) sim.Step(new DragInput { LeftPressed = true });
                check(!sim.NitroActive, "Nitro CIK'tan once calismamali");
            }
            // PR araligi ve maliyet
            var lv1 = new[] { 1, 1, 1, 1, 1, 1, 1, 1 }; var lv10 = new[] { 10, 10, 10, 10, 10, 10, 10, 10 };
            var p0 = new int[8]; var p3 = new[] { 3, 3, 3, 3, 3, 3, 3, 3 };
            foreach (var c in VehicleCatalog.All)
            {
                check(UpgradeMath.PR(c, lv1, p0) == c.StockPR, c.Id + " stok PR");
                check(UpgradeMath.PR(c, lv10, p3) == c.MaxPR, c.Id + " maks PR");
            }
            check(UpgradeMath.LevelCost(CarClass.B, 2) == 6000, "B sinifi Lv2 maliyeti 6000 olmali");
            // Kariyer araclari katalogda
            foreach (var r in Career.Rivals) check(VehicleCatalog.Get(r.CarId) != null, "Kariyer araci yok: " + r.CarId);
            for (int b = 0; b < Career.Count; b++)
                for (int st = 0; st < Career.Steps; st++)
                {
                    var cr = Career.Race(b, st);
                    check(VehicleCatalog.Get(cr.CarId) != null && cr.Cash > 0 && cr.Progress >= 0f && cr.Progress <= 1f, "Kariyer yarisi bozuk " + b + "/" + st);
                    check(st == Career.Steps - 1 || cr.PR <= Career.Race(b, Career.Steps - 1).PR + 12, "Ekip patrondan guclu " + b + "/" + st);
                }
            passed = okCount;
            return fails;
        }
    }
}
