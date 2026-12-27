using System;
using LR.SharedPhysics;
using LR.Economy;

class Program
{
    // This isolates fixed-tick physics from Unity input and presentation.
    static (float time, int tick, float speed) Run(DragCarSpec car, float grip, int fps, bool early)
    {
        var s = new DragSimulation();
        s.Reset(car,grip);
        int tick=0, acc=0;
        for(int frame=0; frame<fps*46; frame++)
        {
            acc+=DragSimulation.TickRate;
            while(acc>=fps)
            {
                acc-=fps;
                if(tick==300) s.SignalGo();
                var input=new DragInput {
                    Throttle=s.Phase!=RacePhase.Staging || s.RpmNormalized<(car.LaunchPerfectMin+car.LaunchPerfectMax)*.5f,
                    LeftPressed=tick==(early?100:300) || (s.GoSignaled && s.NitroCharge>=1f && !s.NitroActive),
                    ShiftPressed=s.Phase==RacePhase.Racing && !s.Shifting && s.Gear<s.GearCount && s.RpmNormalized>=(car.ShiftPerfectMin+car.ShiftPerfectMax)*.5f
                };
                s.Step(input);
                if(!float.IsFinite(s.SpeedMs)|| !float.IsFinite(s.Rpm) || !float.IsFinite(s.DistanceM))throw new Exception("Nonfinite state");
                if(early && s.FalseStart && tick<300)return (0,tick,0);
                if(s.FalseStart || (early && tick>=300))throw new Exception("Launch classification");
                if(s.Phase==RacePhase.Finished && !early && s.FinishTimeSec>0)return(s.FinishTimeSec,tick,s.SpeedMs);
                tick++;
            }
        }
        throw new Exception("No finish");
    }
    static void Main()
    {
        int count=0;
        foreach(var model in VehicleCatalog.All)
        foreach(float grip in new[]{.72f,.84f,1f})
        foreach(int dist in new[]{400,800})
        foreach(float tune in new[]{0f,.5f,1f})
        {
            var car=CarTuning.BuildForProgress(model,tune);
            car.TrackLengthM=dist;
            var expected=Run(car,grip,30,false);
            foreach(int fps in new[]{60,90,120})
                if(Run(car,grip,fps,false)!=expected)throw new Exception(model.Id+" timing drift");
            Run(car,grip,60,true);
            count++;
        }
        Console.WriteLine($"{count} matched groups, {4*count} completed runs, {count} false starts");
    }
}
