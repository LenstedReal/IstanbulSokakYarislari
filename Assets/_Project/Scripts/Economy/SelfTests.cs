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
            check(VehicleCatalog.All.Length == 15, "Katalogda 15 arac olmali");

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

            // Hatali kalkis: CIK'tan 1 sn once kalkip frenlemezse cizgiyi erken gecer
            {
                var sim = new DragSimulation(); sim.Reset(spec, 1f);
                bool launched = false;
                for (int i = 0; i < 400 && sim.Phase != RacePhase.Finished; i++)
                {
                    float t = i * DragSimulation.FixedDt;
                    var inp = new DragInput { Throttle = true };
                    if (!launched && t >= 2.0f) { inp.LeftPressed = true; launched = true; }
                    if (t >= 3.0f && !sim.GoSignaled) sim.SignalGo();
                    sim.Step(inp);
                }
                check(sim.FalseStart, "Erken kalkis hatali kalkis sayilmali");
            }
            // Erken kalkis + fren: hatali kalkis olmamali
            {
                var sim = new DragSimulation(); sim.Reset(spec, 1f);
                bool launched = false;
                for (int i = 0; i < 400 && sim.Phase != RacePhase.Finished; i++)
                {
                    float t = i * DragSimulation.FixedDt;
                    var inp = new DragInput { Throttle = true };
                    if (!launched && t >= 2.6f) { inp.LeftPressed = true; launched = true; }
                    if (launched && !sim.GoSignaled && sim.DistanceM > 1.6f) inp.LeftHeld = true;
                    if (t >= 3.0f && !sim.GoSignaled) sim.SignalGo();
                    sim.Step(inp);
                }
                check(!sim.FalseStart, "Frenle bekleyen arac hatali kalkis yapmamali");
            }
            // Hic kalkis yapilmazsa CIK+0.5 sn'de zayif kalkis
            {
                var sim = new DragSimulation(); sim.Reset(spec, 1f);
                sim.SignalGo();
                for (int i = 0; i < 40; i++) sim.Step(new DragInput());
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
            check(UpgradeMath.LevelCost(CarClass.B, 2) == 16600, "B sinifi Lv2 maliyeti 16600 olmali");
            // Kariyer araclari katalogda
            foreach (var r in Career.Rivals) check(VehicleCatalog.Get(r.CarId) != null, "Kariyer araci yok: " + r.CarId);
            passed = okCount;
            return fails;
        }
    }
}
