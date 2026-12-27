using System;
using LR.Economy;
using LR.SharedPhysics;

static class Program
{
    static void Main()
    {
        var errors = SelfTests.Run(out int passed);
        Console.WriteLine($"{passed} self checks passed");
        foreach (string error in errors) Console.Error.WriteLine(error);
        if (errors.Count != 0) Environment.Exit(1);
        int combinations = 0;
        foreach (var car in VehicleCatalog.All)
        foreach (float grip in new[] { .84f, 1f, .72f, 1f })
        foreach (int distance in new[] {400,800})
        {
            var spec = CarTuning.BuildForProgress(car, 0f);
            spec.TrackLengthM = distance;
            float stock = ReferenceDriver.PerfectRunTime(spec, grip);
            spec = CarTuning.BuildForProgress(car, 1f);
            spec.TrackLengthM = distance;
            float full = ReferenceDriver.PerfectRunTime(spec, grip);
            if (!(0 < full && full < stock && stock < 40))
                throw new Exception($"{car.Id} {grip} {distance}: stock={stock}, tuned={full}");
            combinations++;
        }
        Console.WriteLine($"{combinations} stock/tuned track scenarios passed");
    }
}
