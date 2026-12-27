class HS{s=new Set();Add(x){if(this.s.has(x))return false;this.s.add(x);return true}}
class LS extends Array{Add(x){this.push(x)}}
const nameof=()=>"";class ArgumentOutOfRangeException{}
const RND=(x,n=0)=>{const k=10**n;return Math.round(x*k)/k};
const ShiftQuality={None:0,Early:1,Good:2,Perfect:3,Late:4};
const LaunchQuality={None:0,Bog:1,Good:2,Perfect:3,WheelSpin:4};
const RacePhase={Staging:0,Racing:1,Finished:2};
const DriveType={RWD:0,FWD:1,AWD:2};
const LeftButtonMode={Launch:0,Brake:1,Nitro:2};
const CarClass={B:0,A:1,S:2};
const Currency={Cash:0,Gold:1,Event:2};
const Part={Motor:0,Aktarma:1,Turbo:2,Nitro:3,Lastik:4,Suspansiyon:5,Fren:6,Aerodinamik:7};
class DragCarSpec{
MassKg=1450;
WheelRadiusM=0.355;
DrivetrainEfficiency=0.90;
CdA=0.62;
ClA=0.25;
RollingResistance=0.015;
TireFriction=1.95;
TireKineticRatio=0.86;
Drive=DriveType.RWD;
RearWeightShare=0.55;
CgHeightM=0.48;
WheelbaseM=2.70;
IdleRpm=1000;
RedlineRpm=8200;
RpmPoints=[ 1000, 2500, 4000, 5500, 6500, 7500, 8200 ];
TorqueNm=[ 760, 1140, 1650, 1730, 1670, 1440, 760 ];
GearRatios=[ 3.15, 2.20, 1.62, 1.25, 1.00, 0.82 ];
FinalDrive=3.55;
TorqueScale=1;
TurboBoostMax=0;
TurboSpoolSec=0.55;
TurboOnsetRpm=2600;
LimiterCutSec=0.07;
Cylinders=8;
ShiftPerfectMin=0.86;
ShiftPerfectMax=0.92;
ShiftGoodMin=0.78;
ShiftGoodMax=0.97;
ShiftTimeSec=0.12;
PerfectShiftMult=1.10;
BadShiftMult=0.80;
ShiftBonusSec=1.0;
ShiftGraceSec=0.06;
SpinRpmFlare=0.06;
StageMaxFraction=0.95;
StageRpmRisePerSec=3600;
StageRpmFallPerSec=2600;
LaunchPerfectMin=0.66;
LaunchPerfectMax=0.80;
LaunchGoodMin=0.56;
LaunchGoodMax=0.88;
LaunchPerfectMult=1.15;
LaunchWheelSpinMult=0.80;
LaunchBogMult=0.86;
LaunchBonusSec=1.2;
ClutchSlipSpeedMs=2.5;
StageGapM=2.5;
AutoLaunchAfterGoSec=0.5;
BrakeDecelMs2=7.5;
TrackGripInfluence=0.5;
NitroForceN=5200;
NitroDurationSec=2.6;
NitroStartCharge=0.5;
NitroChargePerPerfect=0.25;
NitroRampSec=0.15;
TrackLengthM=400;
Clone(){
            let c = Object.assign(new DragCarSpec(),this);
            c.RpmPoints = this.RpmPoints.slice();
            c.TorqueNm = this.TorqueNm.slice();
            c.GearRatios = this.GearRatios.slice();
            return c;
        }
}
class DragSimulation{
_s=0;
_grip=1;
_go=0;
_goClock=0;
_crossed=0;
_armed=0;
_rolled=0;
_crossClock=0;
_stageRpm=0;
_slipRpm=0;
_shiftLock=0;
_shiftMult=1;
_shiftTimer=0;
_launchMult=1;
_launchTimer=0;
_nitroCharge=0;
_nitroLeft=0;
_limiterLock=0;
_prevAccel=0;
_spin=0;
_boost=0;
_sinceLaunch=0;
_graceGear=0;
_aboveT=0;
_lastShownN=0;
Phase=0;
TimeSec=0;
DistanceM=0;
SpeedMs=0;
get SpeedKmh(){ return this.SpeedMs * 3.6; }
AccelMs2=0;
Rpm=0;
get RpmNormalized(){ return this._s == null ? 0 : this.Rpm / this._s.RedlineRpm; }
Gear=0;
get GearCount(){ return this._s == null ? 0 : this._s.GearRatios.length; }
Slipping=0;
get Spin01(){ return this._spin; }
get WheelOmegaFree(){ return this._s == null ? 0 : this.SpeedMs / this._s.WheelRadiusM; }
get WheelOmegaDrive(){
                if (this._s == null) return 0;
                let free = this.SpeedMs / this._s.WheelRadiusM;
                if (this.Phase != RacePhase.Racing || this._shiftLock > 0) return free;
                let fromEngine = this.Rpm * DragSimulation.TwoPi / 60 / (this._s.GearRatios[this.Gear - 1] * this._s.FinalDrive);
                
                return fromEngine > free ? free + (fromEngine - free) * this._spin : free;
            }
get SlipRatio(){ let f = this.WheelOmegaFree; return f > 0.5 ? (this.WheelOmegaDrive - f) / f : (this._spin > 0 ? 1 : 0); }
get Boost01(){ return this._s == null || this._s.TurboBoostMax <= 0 ? 0 : this._boost / this._s.TurboBoostMax; }
get NitroActive(){ return this._nitroLeft > 0; }
get NitroCharge(){ return this._nitroCharge; }
get NitroRemainingSec(){ return this._nitroLeft; }
get GoSignaled(){ return this._go; }
Braking=0;
get OnLimiter(){ return this._limiterLock > 0; }
get Shifting(){ return this._shiftLock > 0; }
get LeftMode(){ return this.Phase == RacePhase.Staging ? LeftButtonMode.Launch : (this._go ? LeftButtonMode.Nitro : LeftButtonMode.Brake); }
get CrossedLine(){ return this._crossed; }
get Armed(){ return this._armed; }
Disarm(){ if (this.Phase == RacePhase.Staging) this._armed = false; }
EarlyReleaseCount=0;
FalseStart=0;
ReactionSec=0;
LaunchResult=0;
LastShift=0;
ShiftCount=0;
PerfectShiftCount=0;
FinishTimeSec=0;
TrapSpeedKmh=0;
ZeroTo100Sec=0;
TopSpeedKmh=0;
ShiftEvents=0;
BackfireEvents=0;
BlowOffEvents=0;
get Progress01(){
                if (this._s == null) return 0;
                let p = (this.DistanceM - this._s.StageGapM) / this._s.TrackLengthM;
                return p < 0 ? 0 : (p > 1 ? 1 : p);
            }
get Spec(){ return this._s; }
Reset(spec,gripMultiplier){
            this._s = spec;
            this._grip = 1 - spec.TrackGripInfluence * (1 - gripMultiplier);
            this.Phase = RacePhase.Staging;
            this._go = false; this._goClock = 0; this.Braking = false; this._armed = false; this._rolled = false; this.EarlyReleaseCount = 0;
            this._crossed = false; this._crossClock = 0;
            this._stageRpm = spec.IdleRpm; this._slipRpm = 0;
            this._shiftLock = 0; this._shiftMult = 1; this._shiftTimer = 0;
            this._launchMult = 1; this._launchTimer = 0;
            this._nitroCharge = spec.NitroStartCharge; this._nitroLeft = 0;
            this._limiterLock = 0; this._prevAccel = 0; this._spin = 0; this._boost = 0; this._sinceLaunch = 0;
            this.TimeSec = 0; this.DistanceM = 0; this.SpeedMs = 0; this.AccelMs2 = 0; this.Rpm = spec.IdleRpm; this.Gear = 1;
            this.Slipping = false; this.FalseStart = false; this.ReactionSec = 0;
            this.LaunchResult = LaunchQuality.None; this.LastShift = ShiftQuality.None;
            this.ShiftCount = 0; this.PerfectShiftCount = 0; this.FinishTimeSec = 0; this.TrapSpeedKmh = 0;
            this.ZeroTo100Sec = 0; this.TopSpeedKmh = 0;
            this._graceGear = 0; this._aboveT = 0; this._lastShownN = 0;
            this.ShiftEvents = 0; this.BackfireEvents = 0; this.BlowOffEvents = 0;
        }
SignalGo(){
            if (this._go) return;
            this._go = true;
            this._goClock = 0;
            if (this._crossed) this.ReactionSec = -this._crossClock;
            if (this.Phase == RacePhase.Racing)
            {
                
                this.ReactionSec = -this._sinceLaunch;
                this._launchTimer = this._s.LaunchBonusSec;
                this._sinceLaunch = 0;
            }
        }
Step(input){
            if (this._s == null || this.Phase == RacePhase.Finished) return;
            if (this._go) this._goClock += DragSimulation.FixedDt;
            if (this.Phase == RacePhase.Staging) this.StepStaging(input);
            else this.StepRacing(input);
        }
StepStaging(input){
            if (this._go) this.TimeSec += DragSimulation.FixedDt;   
            let target = input.Throttle ? this._s.RedlineRpm * this._s.StageMaxFraction : this._s.IdleRpm;
            let rate = input.Throttle ? this._s.StageRpmRisePerSec : this._s.StageRpmFallPerSec;
            this._stageRpm = DragSimulation.MoveToward(this._stageRpm, target, rate * DragSimulation.FixedDt);
            this.Rpm = this._stageRpm;
            
            let bt = input.Throttle ? this.BoostTarget(this._stageRpm) * 0.6 : 0;
            this._boost = DragSimulation.MoveToward(this._boost, bt, (this._s.TurboBoostMax / Math.max(0.05, this._s.TurboSpoolSec)) * DragSimulation.FixedDt);

            
            if (input.LeftPressed) this._armed = true;
            if (this._armed && (this._go || !input.LeftHeld))
            {
                this._armed = false;
                let held = this._go && this._goClock <= DragSimulation.FixedDt * 1.5 && !input.LeftPressed;   
                if (!this._go) this.EarlyReleaseCount++;
                this.BeginLaunch(false);
                if (held) this.ReactionSec = 0;
                return;
            }
            if (this._go && this._goClock >= this._s.AutoLaunchAfterGoSec) this.BeginLaunch(true);
        }
BeginLaunch(forced){
            let n = this._stageRpm / this._s.RedlineRpm;
            if (forced) { this.LaunchResult = LaunchQuality.Bog; this._launchMult = this._s.LaunchBogMult; }
            else if (n > this._s.LaunchGoodMax) { this.LaunchResult = LaunchQuality.WheelSpin; this._launchMult = this._s.LaunchWheelSpinMult; this._spin = 1; }
            else if (n >= this._s.LaunchPerfectMin && n <= this._s.LaunchPerfectMax)
            {
                this.LaunchResult = LaunchQuality.Perfect;
                this._launchMult = this._s.LaunchPerfectMult;
                this.AddNitro(this._s.NitroChargePerPerfect);
            }
            else if (n >= this._s.LaunchGoodMin && n <= this._s.LaunchGoodMax) { this.LaunchResult = LaunchQuality.Good; this._launchMult = 1; }
            else { this.LaunchResult = LaunchQuality.Bog; this._launchMult = this._s.LaunchBogMult; }
            this._launchTimer = this._s.LaunchBonusSec;
            
            this._slipRpm = Math.min(this._stageRpm, this._s.RedlineRpm * this._s.LaunchPerfectMax);
            this._rolled = !this._go;
            this.ReactionSec = this._go ? Math.max(0, this._goClock - DragSimulation.FixedDt) : 0;   
            this._sinceLaunch = 0;
            this.Phase = RacePhase.Racing;
        }
BoostTarget(rpm){
            if (this._s.TurboBoostMax <= 0) return 0;
            let k = (rpm - this._s.TurboOnsetRpm) / 2200;
            k = k < 0 ? 0 : (k > 1 ? 1 : k);
            return this._s.TurboBoostMax * k;
        }
StepRacing(input){
            let dt = DragSimulation.FixedDt;
            let ratio = this._s.GearRatios[this.Gear - 1] * this._s.FinalDrive;
            let wheelRpm = this.SpeedMs / this._s.WheelRadiusM * 60 / DragSimulation.TwoPi;
            let rpm = wheelRpm * ratio;
            
            this._sinceLaunch += dt;
            let hold = this._slipRpm * Math.max(0, 1 - this._sinceLaunch / 1.2);
            let clutchSlip = rpm < hold;   
            if (rpm < hold) rpm = hold;
            if (rpm < this._s.IdleRpm) rpm = this._s.IdleRpm;
            if (rpm > this._s.RedlineRpm) rpm = this._s.RedlineRpm;
            let shown = rpm * (1 + this._s.SpinRpmFlare * this._spin);   
            this.Rpm = shown > this._s.RedlineRpm ? this._s.RedlineRpm : shown;
            let shownN = this.Rpm / this._s.RedlineRpm;
            if (this.Gear != this._graceGear) { this._graceGear = this.Gear; this._aboveT = 0; this._lastShownN = shownN; }

            
            if (input.ShiftPressed && this.Gear < this._s.GearRatios.length && this._shiftLock <= 0 && !clutchSlip)
            {
                let nrm = shownN;
                let q = this.EvaluateShiftGraced(nrm, (shownN - this._lastShownN) / dt, this._aboveT);
                this.LastShift = q;
                this.ShiftCount++;
                this.ShiftEvents++;
                if (nrm > 0.80) this.BackfireEvents++;
                if (this._boost > this._s.TurboBoostMax * 0.35 && this._s.TurboBoostMax > 0) this.BlowOffEvents++;
                this.Gear++;
                this._shiftLock = this._s.ShiftTimeSec;
                this._shiftTimer = this._s.ShiftBonusSec;
                this._boost *= 0.80;
                this._limiterLock = 0;
                if (q == ShiftQuality.Perfect)
                {
                    this._shiftMult = this._s.PerfectShiftMult;
                    this.PerfectShiftCount++;
                    this.AddNitro(this._s.NitroChargePerPerfect);
                }
                else if (q == ShiftQuality.Good) this._shiftMult = 1;
                else this._shiftMult = this._s.BadShiftMult;
                ratio = this._s.GearRatios[this.Gear - 1] * this._s.FinalDrive;
            }

            if (shownN > this._s.ShiftPerfectMax && this._shiftLock <= 0) this._aboveT += dt;
            else if (shownN <= this._s.ShiftPerfectMax) this._aboveT = 0;
            this._lastShownN = shownN;

            
            if (this._go && input.LeftPressed && this._nitroCharge >= 1 && this._nitroLeft <= 0)
            {
                this._nitroLeft = this._s.NitroDurationSec;
                this._nitroCharge = 0;
            }

            
            let bTarget = this._shiftLock > 0 ? 0 : this.BoostTarget(rpm);
            let spoolRate = this._s.TurboBoostMax / Math.max(0.05, this._s.TurboSpoolSec);
            this._boost = DragSimulation.MoveToward(this._boost, bTarget, (bTarget > this._boost ? spoolRate : spoolRate * 2.5) * dt);

            
            if (this._limiterLock <= 0 && rpm >= this._s.RedlineRpm - 1 && this._shiftLock <= 0 && this.Gear < this._s.GearRatios.length + 1)
            {
                this._limiterLock = this._s.LimiterCutSec;
                this.BackfireEvents++;
            }

            
            let drive = 0;
            let spinning = false;
            if (this._shiftLock > 0)
            {
                this._shiftLock -= dt;
                this._spin = Math.max(0, this._spin - dt * 2.2);
            }
            else if (this._limiterLock > 0)
            {
                this._limiterLock -= dt;
                this._spin = Math.max(0, this._spin - dt * 2.2);
            }
            else
            {
                drive = this.Torque(rpm) * this._s.TorqueScale * (1 + this._boost) * ratio * this._s.DrivetrainEfficiency / this._s.WheelRadiusM;
                if (this._shiftTimer > 0) drive *= 1 + (this._shiftMult - 1) * Math.min(1, this._shiftTimer / this._s.ShiftBonusSec);
                let launchF = 1;
                if (this._launchTimer > 0) launchF = 1 + (this._launchMult - 1) * Math.min(1, this._launchTimer / this._s.LaunchBonusSec);
                drive *= launchF;

                
                let m = this._s.MassKg;
                let down = 0.5 * DragSimulation.AirDensity * this._s.ClA * this.SpeedMs * this.SpeedMs;
                let transfer = m * this._prevAccel * this._s.CgHeightM / this._s.WheelbaseM;
                let load;
                switch (this._s.Drive)
                {
                    case DriveType.FWD: load = m * DragSimulation.Gravity * (1 - this._s.RearWeightShare) - transfer + down * 0.45; break;
                    case DriveType.AWD: load = m * DragSimulation.Gravity + down; break;
                    default: load = m * DragSimulation.Gravity * this._s.RearWeightShare + transfer + down * 0.55; break;
                }
                if (load < m * DragSimulation.Gravity * 0.2) load = m * DragSimulation.Gravity * 0.2;
                let traction = this._s.TireFriction * this._grip * load * launchF;
                let kinetic = traction * (this._s.TireKineticRatio + (1 - this._s.TireKineticRatio) * (1 - this._spin));
                if (drive > traction)
                {
                    spinning = true;
                    this._spin = Math.min(1, this._spin + dt * 3.5 * (drive / traction - 1 + 0.2));
                    drive = kinetic;
                }
                else
                {
                    this._spin = Math.max(0, this._spin - dt * 2.2);
                    if (drive > kinetic && this._spin > 0) drive = kinetic;
                }
            }
            this.Slipping = spinning || this._spin > 0.25;
            if (this._shiftTimer > 0) this._shiftTimer -= dt;
            if (this._launchTimer > 0) this._launchTimer -= dt;
            if (this._nitroLeft > 0)
            {
                let env = 1;
                if (this._s.NitroRampSec > 0) env = Math.min(1, Math.min((this._s.NitroDurationSec - this._nitroLeft + dt) / this._s.NitroRampSec, this._nitroLeft / this._s.NitroRampSec));
                drive += this._s.NitroForceN * env;
                this._nitroLeft -= dt;
                if (this._nitroLeft < 0) this._nitroLeft = 0;
            }

            
            this.Braking = !this._go && input.LeftHeld;
            if (this.Braking) drive = -this._s.BrakeDecelMs2 * this._s.MassKg;

            let resist = 0.5 * DragSimulation.AirDensity * this._s.CdA * this.SpeedMs * this.SpeedMs + this._s.RollingResistance * this._s.MassKg * DragSimulation.Gravity;
            if (this.SpeedMs <= 0 && drive < resist) resist = Math.max(0, drive);
            let accel = (drive - resist) / this._s.MassKg;
            let newSpeed = this.SpeedMs + accel * dt;
            if (newSpeed < 0) { newSpeed = 0; accel = -this.SpeedMs / dt; }
            this.AccelMs2 = accel;
            this._prevAccel = accel > 0 ? accel : 0;
            let prevKmh = this.SpeedMs * 3.6;
            this.SpeedMs = newSpeed;
            let step = this.SpeedMs * dt;
            this.DistanceM += step;
            if (this.SpeedKmh > this.TopSpeedKmh) this.TopSpeedKmh = this.SpeedKmh;

            
            if (!this._crossed && this.DistanceM >= this._s.StageGapM)
            {
                this._crossed = true;
                if (!this._go) this.FalseStart = true;
                else if (this._rolled) this.ReactionSec = this._goClock;   
            }
            if (this._crossed && !this._go) this._crossClock += dt;
            if (this._go) this.TimeSec += dt;
            if (this.ZeroTo100Sec <= 0 && prevKmh < 100 && this.SpeedKmh >= 100 && this.TimeSec > 0)
            {
                let f = (100 - prevKmh) / Math.max(1e-4, this.SpeedKmh - prevKmh);
                this.ZeroTo100Sec = this.TimeSec - dt + f * dt;
            }

            
            let finishAt = this._s.StageGapM + this._s.TrackLengthM;
            if (this.DistanceM >= finishAt)
            {
                let frac = step > 1e-6 ? (this.DistanceM - finishAt) / step : 0;
                this.FinishTimeSec = this.TimeSec - frac * dt;
                this.TrapSpeedKmh = this.SpeedMs * 3.6;
                this.Phase = RacePhase.Finished;
            }
        }
EvaluateShiftGraced(n,ratePerSec,aboveSec){
            let q = this.EvaluateShift(n);
            if (q == ShiftQuality.Perfect) return q;
            let g = this._s.ShiftGraceSec;
            if (n < this._s.ShiftPerfectMin && ratePerSec > 0 && n + ratePerSec * g >= this._s.ShiftPerfectMin) return ShiftQuality.Perfect;
            if (n > this._s.ShiftPerfectMax && aboveSec <= g) return ShiftQuality.Perfect;
            if (q == ShiftQuality.Early && ratePerSec > 0 && n + ratePerSec * g >= this._s.ShiftGoodMin) return ShiftQuality.Good;
            return q;
        }
EvaluateShift(rpmNorm){
            if (rpmNorm >= this._s.ShiftPerfectMin && rpmNorm <= this._s.ShiftPerfectMax) return ShiftQuality.Perfect;
            if (rpmNorm >= this._s.ShiftGoodMin && rpmNorm <= this._s.ShiftGoodMax) return ShiftQuality.Good;
            return rpmNorm < this._s.ShiftGoodMin ? ShiftQuality.Early : ShiftQuality.Late;
        }
Torque(rpm){
            let p = this._s.RpmPoints;
            let t = this._s.TorqueNm;
            let n = p.length;
            if (rpm <= p[0]) return t[0];
            if (rpm >= p[n - 1]) return t[n - 1];
            for (let i = 1; i < n; i++)
            {
                if (rpm <= p[i])
                {
                    let k = (rpm - p[i - 1]) / (p[i] - p[i - 1]);
                    return t[i - 1] + (t[i] - t[i - 1]) * k;
                }
            }
            return t[n - 1];
        }
AddNitro(amount){ this._nitroCharge = Math.min(1, this._nitroCharge + amount); }
static MoveToward(cur,target,maxDelta){
            if (Math.abs(target - cur) <= maxDelta) return target;
            return cur + Math.sign(target - cur) * maxDelta;
        }
}
DragSimulation.TickRate=100;
DragSimulation.FixedDt=1 / DragSimulation.TickRate;
DragSimulation.AirDensity=1.2;
DragSimulation.Gravity=9.81;
DragSimulation.TwoPi=6.2831855;
class ReferenceDriver{
static PerfectRunTime(spec,grip,maxSec = 40){
            let sim = new DragSimulation();
            sim.Reset(spec, grip);
            let launchN = (spec.LaunchPerfectMin + spec.LaunchPerfectMax) * 0.5;
            let shiftN = (spec.ShiftPerfectMin + spec.ShiftPerfectMax) * 0.5;
            
            let t = 0;
            let launched = false;
            let guard = Math.trunc(maxSec / DragSimulation.FixedDt) + 400;
            for (let i = 0; i < guard && sim.Phase != RacePhase.Finished; i++)
            {
                let inp = ({});
                if (sim.Phase == RacePhase.Staging)
                {
                    inp.Throttle = sim.RpmNormalized < launchN;
                    if (t >= 3 && !sim.GoSignaled) sim.SignalGo();
                    if (sim.GoSignaled && !launched && sim.RpmNormalized >= spec.LaunchPerfectMin && sim.RpmNormalized <= spec.LaunchPerfectMax)
                    { inp.LeftPressed = true; launched = true; }
                }
                else
                {
                    inp.Throttle = true;
                    if (!sim.Shifting && sim.RpmNormalized >= shiftN && sim.Gear < sim.GearCount) inp.ShiftPressed = true;
                    if (sim.NitroCharge >= 1 && !sim.NitroActive) inp.LeftPressed = true;
                }
                sim.Step(inp);
                t += DragSimulation.FixedDt;
            }
            return sim.Phase == RacePhase.Finished ? sim.FinishTimeSec : 999;
        }
}
class UpgradeMath{
static BasePartCost(c){
            switch (c) { case CarClass.S: return 40000; case CarClass.A: return 16000; default: return 5000; }
        }
static LevelCost(c,currentLevel){
            if (currentLevel < 1 || currentLevel >= UpgradeMath.MaxLevel) throw new ArgumentOutOfRangeException(nameof(currentLevel));
            return RND(UpgradeMath.BasePartCost(c) * Math.pow(UpgradeMath.CostGrowth, currentLevel - 1) / 100.0) * 100;
        }
static PartWeight(part){
            let w = 0;
            for (let s = 0; s < 4; s++) w += UpgradeMath.Contrib[part][s] * UpgradeMath.StatWeight[s];
            return w;
        }
static Progress(levels,pro){
            let total = 0, got = 0;
            for (let p = 0; p < UpgradeMath.PartCount; p++)
            {
                let w = UpgradeMath.PartWeight(p);
                total += w;
                let lv = (UpgradeMath.Clamp(levels[p], 1, UpgradeMath.MaxLevel) - 1) / (UpgradeMath.MaxLevel - 1);
                let pr = UpgradeMath.Clamp(pro[p], 0, UpgradeMath.ProTiers) / UpgradeMath.ProTiers;
                got += w * (lv * (1 - UpgradeMath.ProShare) + pr * UpgradeMath.ProShare);
            }
            return total > 0 ? got / total : 0;
        }
static PartLevel01(levels,pro,part){
            let i = part;
            return (UpgradeMath.Clamp(levels[i], 1, UpgradeMath.MaxLevel) - 1) / (UpgradeMath.MaxLevel - 1) * (1 - UpgradeMath.ProShare) + UpgradeMath.Clamp(pro[i], 0, UpgradeMath.ProTiers) / UpgradeMath.ProTiers * UpgradeMath.ProShare;
        }
static PR(car,levels,pro){
            return RND(car.StockPR + (car.MaxPR - car.StockPR) * UpgradeMath.Progress(levels, pro));
        }
static PhysicsMultipliers(levels,pro){let torque,grip,nitro,drag;
            let s = new Array(4).fill(0);
            let w = new Array(4).fill(0);
            for (let p = 0; p < UpgradeMath.PartCount; p++)
            {
                let lv = (UpgradeMath.Clamp(levels[p], 1, UpgradeMath.MaxLevel) - 1) / (UpgradeMath.MaxLevel - 1) * (1 - UpgradeMath.ProShare) + UpgradeMath.Clamp(pro[p], 0, UpgradeMath.ProTiers) / UpgradeMath.ProTiers * UpgradeMath.ProShare;
                for (let k = 0; k < 4; k++) { s[k] += UpgradeMath.Contrib[p][k] * lv; w[k] += UpgradeMath.Contrib[p][k]; }
            }
            let speed = s[0] / w[0], accel = s[1] / w[1], ctrl = s[2] / w[2], nit = s[3] / w[3];
            torque = 1 + 0.22 * accel + 0.08 * speed;
            grip = 1 + 0.18 * ctrl;
            nitro = 1 + 0.40 * nit;
            drag = 1 - 0.10 * speed;return [torque,grip,nitro,drag];
        }
static Clamp(v,a,b){ return v < a ? a : (v > b ? b : v); }
static Clamp(v,a,b){ return v < a ? a : (v > b ? b : v); }
}
UpgradeMath.PartCount=8;
UpgradeMath.MaxLevel=10;
UpgradeMath.ProTiers=3;
UpgradeMath.ProShare=0.15;
UpgradeMath.CostGrowth=1.20;
UpgradeMath.Contrib=[
            [0.55,0.45,0,0],   
            [0.30,0.60,0.10,0],
            [0.45,0.55,0,0],   
            [0,0,0,1],         
            [0,0.50,0.50,0],   
            [0,0.20,0.80,0],   
            [0,0,1,0],         
            [0.60,0,0.40,0],   
        ];
UpgradeMath.StatWeight=[ 0.32, 0.34, 0.18, 0.16 ];
class CarInfo{
Id=0;
Name=0;
Body=0;
Class=0;
StockPR=0;
MaxPR=0;
StockSec=0;
MaxSec=0;
PriceCurrency=0;
Price=0;
Starter=0;
constructor(id,name,c,body,stockPr,maxPr,stockSec,maxSec,cur,price,starter = false){
            this.Id = id; this.Name = name; this.Class = c; this.Body = body; this.StockPR = stockPr; this.MaxPR = maxPr;
            this.StockSec = stockSec; this.MaxSec = maxSec; this.PriceCurrency = cur; this.Price = price; this.Starter = starter;
        }
}
class VehicleCatalog{
static Get(id){
            for (let i = 0; i < VehicleCatalog.All.length; i++) if (VehicleCatalog.All[i].Id == id) return VehicleCatalog.All[i];
            return null;
        }
}
VehicleCatalog.All=[
            new CarInfo("alaz_x1",     "LR ALAZ X1",     CarClass.S, "Şeker kırmızısı geniş gövde performans coupe", 860, 995, 10.18, 9.09, Currency.Event, 2400000),
            new CarInfo("kuzgun_s9",   "LR KUZGUN S9",   CarClass.S, "Metalik gümüş çift şeritli süper coupe",       875, 1015, 10.06, 8.93, Currency.Cash, 2850000),
            new CarInfo("poyraz_zr",   "LR POYRAZ ZR",   CarClass.S, "Safir mavi aerodinamik GT süperkar",           900, 1050, 9.86, 8.65, Currency.Gold, 3200),
            new CarInfo("safak_v10",   "LR ŞAFAK V10",   CarClass.A, "Güneş sarısı ortadan motorlu süperkar",        785, 915, 10.78, 9.74, Currency.Gold, 1400),
            new CarInfo("tufan_k8",    "LR TUFAN K8",    CarClass.A, "Mat antrasit geniş gövde V8 coupe",        725, 860, 11.27, 10.18, Currency.Cash, 950000),
            new CarInfo("pars_400",    "LR KARAKURT 400",CarClass.A, "Obsidyen siyah 4 kapılı spor sedan",           745, 880, 11.11, 10.02, Currency.Cash, 1150000),
            new CarInfo("ayaz_gt",     "LR AYAZ GT",     CarClass.A, "İnci beyazı spor liftback coupe",              760, 895, 10.99, 9.90, Currency.Cash, 1350000),
            new CarInfo("kivilcim_88", "LR KIVILCIM 88", CarClass.B, "Yakut kırmızısı ışık şeritli turbo coupe",     460, 615, 13.40, 12.15, Currency.Cash, 85000, true),
            new CarInfo("yildirim_hb", "LR YILDIRIM HB", CarClass.B, "Kobalt mavi geniş gövde hot hatch",            520, 675, 12.92, 11.67, Currency.Cash, 240000),
            new CarInfo("doruk_20t",   "LR SERAP T",     CarClass.B, "Titanyum gri kompakt spor sedan",              555, 710, 12.64, 11.39, Currency.Cash, 340000),
            new CarInfo("zumrut_r",    "LR ZÜMRÜT R",    CarClass.B, "Zeytin yeşili performans sportback",           585, 735, 12.40, 11.19, Currency.Cash, 450000),
            new CarInfo("koray_v8",    "LR KORAY V8",    CarClass.A, "Bakır-turuncu çift şeritli GT coupe",      710, 845, 11.39, 10.30, Currency.Cash, 820000),
            new CarInfo("yanki_q",     "LR KARAYEL Q",   CarClass.B, "Buz beyazı kompakt performans sedan",         605, 755, 12.23, 11.03, Currency.Cash, 540000),
            new CarInfo("ruzgar_s",    "LR LODOS R",     CarClass.A, "Ametist moru üstü açık roadster",              770, 905, 10.91, 9.82, Currency.Cash, 1480000),
            new CarInfo("bozkurt_x",   "LR BOZKURT X",   CarClass.B, "Parlak siyah geniş gövde sokak SUV",           625, 775, 12.07, 10.87, Currency.Cash, 620000),
            new CarInfo("ada_rs", "LR ADA RS", CarClass.B, "Kısa tavanlı ralli hatchback", 545, 695, 12.72, 11.51, Currency.Cash, 305000),
            new CarInfo("sarnic_16", "LR SARNIÇ 16", CarClass.B, "Köşeli klasik iki kapılı sedan", 490, 645, 13.16, 11.91, Currency.Cash, 154000),
            new CarInfo("kordon_6", "LR KORDON 6", CarClass.A, "Uzun tavanlı beş kapılı spor wagon", 725, 865, 11.27, 10.14, Currency.Cash, 955000),
            new CarInfo("volkan_8", "LR VOLKAN 8", CarClass.A, "Uzun kaputlu iki kişilik GT", 798, 928, 10.68, 9.63, Currency.Cash, 1660000),
            new CarInfo("simsek_r", "LR ŞİMŞEK R", CarClass.S, "Alçak burunlu pist prototipi", 890, 1020, 9.94, 8.89, Currency.Cash, 3110000),
            new CarInfo("yakamoz_gt", "LR YAKAMOZ GT", CarClass.S, "Panoramik camlı spor fastback", 845, 980, 10.3, 9.21, Currency.Cash, 2230000),
        ];
class Rival{
Name=0;
District=0;
CarId=0;
Progress=0;
Skill=0;
CashReward=0;
GoldReward=0;
ProCardReward=0;
constructor(name,district,car,prog,skill,cash,gold,pro){ this.Name = name; this.District = district; this.CarId = car; this.Progress = prog; this.Skill = skill; this.CashReward = cash; this.GoldReward = gold; this.ProCardReward = pro; }
}
class Career{
static get Count(){ return Career.Rivals.length; }
static RivalPR(r){
            let c = VehicleCatalog.Get(r.CarId);
            return RND(c.StockPR + (c.MaxPR - c.StockPR) * r.Progress);
        }
static DailyReward(streakDay){
            let d = streakDay < 1 ? 1 : (streakDay > 7 ? 7 : streakDay);
            return 5000 * d + (d == 7 ? 25000 : 0);
        }
static DailyGold(streakDay){ return streakDay >= 7 ? 10 : (streakDay % 3 == 0 ? 3 : 0); }
}
Career.Rivals=[
            new Rival("Çırak Emre",        "Kadıköy",    "kivilcim_88", 0.00, 0.25,  20000,  0, -1),
            new Rival("Simitçi Kaan",      "Moda",       "yildirim_hb", 0.05, 0.31,  30000,  5, -1),
            new Rival("Marco Rossi",  "Bostancı",   "doruk_20t", 0.10, 0.37,  42000,  5, -1),
            new Rival("Viktor Hayalet",    "Caddebostan","zumrut_r", 0.20, 0.43,  55000, 10, -1),
            new Rival("Üsküdar Gölgesi",   "Üsküdar",    "yanki_q", 0.35, 0.49,  70000, 15,  4),
            new Rival("Beykoz Kurdu",      "Beykoz",     "bozkurt_x", 0.45, 0.55,  90000, 15, -1),
            new Rival("Demir Murat",         "Kartal",     "koray_v8", 0.20, 0.58, 120000, 20, -1),
            new Rival("Tufan Selim",       "Bakırköy",   "tufan_k8", 0.35, 0.62, 150000, 20, -1),
            new Rival("Luca Moretti",   "Ortaköy",    "ayaz_gt", 0.40, 0.67, 180000, 25, -1),
            new Rival("Julian Ashford",      "Bebek",      "pars_400", 0.60, 0.70, 220000, 30,  0),
            new Rival("Carla Reyes",      "Kuruçeşme",  "ruzgar_s", 0.60, 0.73, 260000, 30, -1),
            new Rival("Galata Efsanesi",   "Karaköy",    "safak_v10", 0.75, 0.76, 320000, 40, -1),
            new Rival("Konstantin Volkov",    "Levent",     "simsek_r", 0.21, 0.79, 400000, 50,  2),
            new Rival("Kaptan Nikos",   "Sarıyer",    "kuzgun_s9", 0.55, 0.82, 500000, 60, -1),
            new Rival("Boğaz Hükümdarı",   "Beşiktaş",   "poyraz_zr", 0.40, 0.85, 750000,100,  1),
        ];
Career.EventCarId="alaz_x1";
class CarTuning{
static P(id,mass,tq,red,vmax,d,gears,cyl,shape,turbo,mu,cda,cla,rear,label){
            CarTuning.Profiles[id] = ({
                Id: id, MassKg: mass, PeakTorqueNm: tq, RedlineRpm: red, TopSpeedKmh: vmax, Drive: d, Gears: gears, Cylinders: cyl,
                CurveShape: shape, TurboBoost: turbo, Friction: mu, CdA: cda, ClA: cla, RearShare: rear, EngineLabel: label
            });
        }
static Profile(id){
            return CarTuning.Profiles[id]||CarTuning.Profiles["kivilcim_88"];
        }
static BaseSpec(p){
            let s = new DragCarSpec();
            s.MassKg = p.MassKg;
            s.RedlineRpm = p.RedlineRpm;
            s.Drive = p.Drive;
            s.RearWeightShare = p.RearShare;
            s.CdA = p.CdA; s.ClA = p.ClA;
            s.TireFriction = p.Friction;
            s.TurboBoostMax = p.TurboBoost;
            s.Cylinders = p.Cylinders;
            s.IdleRpm = 950;
            let shape = p.CurveShape == 0 ? CarTuning.ShapeNA : (p.CurveShape == 1 ? CarTuning.ShapeTurbo : CarTuning.ShapeMuscle);
            s.RpmPoints = new Array(7).fill(0);
            s.TorqueNm = new Array(7).fill(0);
            for (let i = 0; i < 7; i++)
            {
                s.RpmPoints[i] = 1000 + (p.RedlineRpm - 1000) * i / 6;
                s.TorqueNm[i] = p.PeakTorqueNm * shape[i];
            }
            
            let n = p.Gears;
            let g1 = n >= 8 ? 4.70 : (n == 7 ? 3.90 : (n == 6 ? 3.30 : 3.10));
            let gn = n >= 7 ? 0.66 : 0.82;
            s.GearRatios = new Array(n).fill(0);
            for (let i = 0; i < n; i++)
            {
                let k = n == 1 ? 0 : i / (n - 1);
                s.GearRatios[i] = (g1 * Math.pow(gn / g1, Math.pow(k, 0.88)));
            }
            let wOmega = p.RedlineRpm * 6.2831855 / 60;
            s.FinalDrive = wOmega * s.WheelRadiusM / (p.TopSpeedKmh / 3.6 * s.GearRatios[n - 1]);
            s.NitroForceN = p.MassKg * 2.6;                 
            s.NitroChargePerPerfect = 1.25 / n;            
            if (p.Drive == DriveType.FWD) s.RearWeightShare = 0.38;   
            return s;
        }
static TargetTime(car,progress01){
            progress01 = progress01 < 0 ? 0 : (progress01 > 1 ? 1 : progress01);
            return car.StockSec + (car.MaxSec - car.StockSec) * progress01;
        }
static Build(carId,levels,pro){
            let car = VehicleCatalog.Get(carId) ?? VehicleCatalog.Get("kivilcim_88");
            let prog = UpgradeMath.Progress(levels, pro);
            let tq, grip, nitro, drag;
            [tq,grip,nitro,drag]=UpgradeMath.PhysicsMultipliers(levels,pro);
            let s = CarTuning.BuildForProgress(car, prog, nitro, drag).Clone();
            CarTuning.PartEffects(s, levels, pro);
            return s;
        }
static PartEffects(s,levels,pro){
            let tire = UpgradeMath.PartLevel01(levels, pro, Part.Lastik);
            let susp = UpgradeMath.PartLevel01(levels, pro, Part.Suspansiyon);
            let brake = UpgradeMath.PartLevel01(levels, pro, Part.Fren);
            s.TrackGripInfluence *= 1 - 0.6 * tire;
            let w = 0.03 * susp;
            s.LaunchPerfectMin -= w; s.LaunchPerfectMax += w;
            s.LaunchGoodMin -= w; s.LaunchGoodMax += w;
            s.LaunchWheelSpinMult += 0.10 * brake;
            s.LaunchBogMult += 0.07 * brake;
            s.BrakeDecelMs2 += 4 * brake;          
        }
static BuildForProgress(car,prog,nitroMult = 1,dragMult = 1){
            let bucket = RND(prog * 200);
            let key = car.Id + ":" + bucket + ":" + RND(nitroMult, 2) + ":" + RND(dragMult, 2);
            let cached;
            cached=CarTuning.Cache[key];if(cached) return cached;

            let p = CarTuning.Profile(car.Id);
            let s = CarTuning.BaseSpec(p);
            s.NitroForceN *= nitroMult;
            s.CdA *= dragMult;
            let baseMu = s.TireFriction;
            let muCap = 1.45 + 0.30 * (bucket / 200);   
            let target = CarTuning.TargetTime(car, bucket / 200);
            let lo = 0.15, hi = 2.4;
            for (let it = 0; it < 36; it++)
            {
                let mid = (lo + hi) * 0.5;
                CarTuning.Apply(s, mid, baseMu, muCap);
                let t = ReferenceDriver.PerfectRunTime(s, 1);
                if (t > target) lo = mid; else hi = mid;
            }
            
            let best = hi, bestErr = 1e38;
            for (let k = 0; k <= 40; k++)
            {
                let x = hi * (0.85 + 0.30 * k / 40);
                CarTuning.Apply(s, x, baseMu, muCap);
                let err = Math.abs(ReferenceDriver.PerfectRunTime(s, 1) - target);
                if (err < bestErr) { bestErr = err; best = x; }
            }
            CarTuning.Apply(s, best, baseMu, muCap);
            CarTuning.Cache[key] = s;
            return s;
        }
static Apply(s,power,baseMu,muCap){
            s.TorqueScale = power;
            
            let mu = baseMu * (0.82 + 0.12 * Math.min(power, 1.5));
            s.TireFriction = mu > muCap ? muCap : mu;
        }
}
CarTuning.Profiles={};
CarTuning.Cache={};
{
            
            CarTuning.P("ada_rs", 1180, 350, 7450, 252, DriveType.FWD, 6, 4, 1, 0.17, 1.71, 0.65, 0.16, 0.41, "1.6 I4 Turbo");
            CarTuning.P("sarnic_16", 1120, 295, 7600, 248, DriveType.RWD, 5, 4, 1, 0.19, 1.63, 0.69, 0.1, 0.49, "1.8 I4 Turbo");
            CarTuning.P("kordon_6", 1690, 670, 7280, 293, DriveType.AWD, 7, 6, 1, 0.23, 1.78, 0.71, 0.22, 0.53, "3.0 V6 Turbo");
            CarTuning.P("volkan_8", 1560, 785, 6950, 320, DriveType.RWD, 6, 8, 2, 0.0, 1.86, 0.65, 0.33, 0.55, "5.7 V8");
            CarTuning.P("simsek_r", 1390, 782, 9100, 358, DriveType.AWD, 7, 10, 0, 0.0, 1.94, 0.6, 0.66, 0.59, "5.0 V10");
            CarTuning.P("yakamoz_gt", 1520, 810, 8050, 340, DriveType.AWD, 8, 8, 1, 0.19, 1.89, 0.61, 0.42, 0.54, "4.0 V8 Turbo");
            CarTuning.P("alaz_x1",     1520, 820, 8200, 345, DriveType.AWD, 6, 8, 2, 0.20, 1.95, 0.66, 0.55, 0.58, "4.0 V8 Çift Turbo");
            CarTuning.P("kuzgun_s9",   1480, 760, 8900, 350, DriveType.AWD, 7, 10, 0, 0.00, 1.90, 0.62, 0.45, 0.57, "5.2 V10 Atmosferik");
            CarTuning.P("poyraz_zr",   1450, 800, 8500, 355, DriveType.AWD, 7, 8, 1, 0.25, 1.95, 0.58, 0.70, 0.58, "4.0 V8 Hibrit Turbo");
            CarTuning.P("safak_v10",   1500, 600, 8700, 325, DriveType.AWD, 7, 10, 0, 0.00, 1.85, 0.64, 0.50, 0.58, "5.2 V10 Atmosferik");
            CarTuning.P("tufan_k8",    1680, 830, 6800, 310, DriveType.RWD, 6, 8, 2, 0.00, 1.75, 0.72, 0.20, 0.53, "6.2 V8 Kompresör");
            CarTuning.P("pars_400",    1850, 850, 6900, 305, DriveType.AWD, 8, 8, 1, 0.22, 1.80, 0.68, 0.15, 0.52, "4.4 V8 Çift Turbo");
            CarTuning.P("ayaz_gt",     1550, 620, 7200, 300, DriveType.RWD, 6, 6, 1, 0.25, 1.80, 0.64, 0.25, 0.54, "3.0 Sıralı 6 Turbo");
            CarTuning.P("kivilcim_88", 1250, 380, 7200, 250, DriveType.RWD, 5, 4, 1, 0.30, 1.60, 0.66, 0.05, 0.52, "2.0 Sıralı 4 Turbo");
            CarTuning.P("yildirim_hb", 1320, 420, 6800, 255, DriveType.FWD, 6, 4, 1, 0.30, 1.65, 0.68, 0.10, 0.40, "2.0 Sıralı 4 Turbo");
            CarTuning.P("doruk_20t",   1380, 440, 6800, 260, DriveType.FWD, 6, 4, 1, 0.28, 1.65, 0.64, 0.10, 0.41, "2.0 Sıralı 4 Turbo");
            CarTuning.P("zumrut_r",    1500, 480, 7000, 265, DriveType.AWD, 6, 5, 1, 0.28, 1.70, 0.66, 0.15, 0.48, "2.5 Sıralı 5 Turbo");
            CarTuning.P("koray_v8",    1720, 760, 7200, 300, DriveType.RWD, 6, 8, 2, 0.00, 1.75, 0.74, 0.15, 0.52, "6.4 V8 Atmosferik");
            CarTuning.P("yanki_q",     1450, 470, 6900, 260, DriveType.AWD, 7, 4, 1, 0.28, 1.70, 0.64, 0.10, 0.47, "2.0 Sıralı 4 Turbo");
            CarTuning.P("ruzgar_s",    1350, 600, 7600, 305, DriveType.RWD, 6, 8, 0, 0.00, 1.80, 0.70, 0.20, 0.55, "5.0 V8 Atmosferik");
            CarTuning.P("bozkurt_x",   2050, 780, 6600, 280, DriveType.AWD, 8, 6, 1, 0.25, 1.80, 0.85, 0.05, 0.50, "3.0 V6 Çift Turbo");
        }
CarTuning.ShapeNA=[ 0.55, 0.70, 0.82, 0.93, 1.00, 0.97, 0.82 ];
CarTuning.ShapeTurbo=[ 0.45, 0.80, 1.00, 1.00, 0.97, 0.88, 0.72 ];
CarTuning.ShapeMuscle=[ 0.70, 0.90, 1.00, 0.98, 0.92, 0.83, 0.70 ];
class SelfTests{
static Run(){
            let fails = new LS();
            let okCount = 0;
            let check = (ok, msg) => { if (ok) okCount++; else fails.Add(msg); };

            
            let ids = new HS();
            for (let c of VehicleCatalog.All) check(ids.Add(c.Id), "Tekrarlanan arac kimligi: " + c.Id);
            check(VehicleCatalog.All.length == 21, "Katalogda 21 arac olmali");

            
            for (let c of VehicleCatalog.All)
            {
                let s0 = CarTuning.BuildForProgress(c, 0);
                let t0 = ReferenceDriver.PerfectRunTime(s0, 1);
                check(Math.abs(t0 - c.StockSec) < 0.08, c.Id + " stok sure " + t0 + " hedef " + c.StockSec);
                let s1 = CarTuning.BuildForProgress(c, 1);
                let t1 = ReferenceDriver.PerfectRunTime(s1, 1);
                check(Math.abs(t1 - c.MaxSec) < 0.08, c.Id + " maks sure " + t1 + " hedef " + c.MaxSec);
            }

            let spec = CarTuning.BuildForProgress(VehicleCatalog.Get("kivilcim_88"), 0);

            const Rate = DragSimulation.TickRate;
            
            {
                let sim = new DragSimulation(); sim.Reset(spec, 1);
                for (let i = 0; i < Rate * 2; i++) sim.Step(({ Throttle: true, LeftPressed: i == Rate, LeftHeld: i >= Rate }));
                check(sim.Phase == RacePhase.Staging && sim.Armed && sim.DistanceM <= 0, "Kilitli arac yesilden once kalkmamali");
                sim.SignalGo();
                sim.Step(({ Throttle: true, LeftHeld: true }));
                check(sim.Phase == RacePhase.Racing && sim.ReactionSec <= 0 && !sim.FalseStart, "Kilitli arac yesil adiminda kalkmali");
                for (let i = 0; i < Rate * 3; i++) sim.Step(({ Throttle: true }));
                check(sim.CrossedLine && sim.ReactionSec <= 0, "Cizgi gecisi tepki suresini degistirmemeli");
            }
            
            {
                let sim = new DragSimulation(); sim.Reset(spec, 1);
                for (let i = 0; i < Rate * 4; i++) sim.Step(({ Throttle: true, LeftPressed: i == Rate / 2, LeftHeld: i >= Rate / 2 && i < Rate }));
                check(sim.EarlyReleaseCount == 1 && sim.FalseStart, "Yesilden once cizgiyi gecen elenmeli");
            }
            
            {
                let sim = new DragSimulation(); sim.Reset(spec, 1);
                let brake = false;
                for (let i = 0; i < Rate * 4; i++)
                {
                    if (sim.DistanceM > 0.8) brake = true;
                    sim.Step(({ Throttle: true, LeftPressed: i == Rate / 2, LeftHeld: (i >= Rate / 2 && i < Rate) || brake }));
                }
                check(!sim.FalseStart && sim.DistanceM < spec.StageGapM, "Frenle bekleyen arac elenmemeli");
            }
            
            {
                let sim = new DragSimulation(); sim.Reset(spec, 1);
                for (let i = 0; i < Rate; i++) sim.Step(({ Throttle: true, LeftPressed: i == 10, LeftHeld: i >= 10 }));
                sim.Disarm();
                for (let i = 0; i < Rate; i++) sim.Step(({ Throttle: true }));
                check(sim.Phase == RacePhase.Staging && !sim.FalseStart, "Odak kaybi araci yurutmemeli");
                sim.SignalGo();
                for (let i = 0; i < 10; i++) sim.Step(({ Throttle: true }));
                sim.Step(({ Throttle: true, LeftPressed: true }));
                check(sim.Phase == RacePhase.Racing && Math.abs(sim.ReactionSec - 0.1) < 0.006, "Yesilden sonraki dokunus aninda kaldirmali");
            }
            
            for (let c of VehicleCatalog.All)
            {
                let full = [ 1, 1, 1, 1, 10, 10, 10, 1 ];
                let none = new Array(8).fill(0);
                let sp = CarTuning.Build(c.Id, full, none);
                let want = CarTuning.TargetTime(c, UpgradeMath.Progress(full, none));
                check(Math.abs(ReferenceDriver.PerfectRunTime(sp, 1) - want) < 0.10, c.Id + " parca etkisi kuru sureyi bozdu");
                let raw = CarTuning.BuildForProgress(c, UpgradeMath.Progress(full, none));
                check(ReferenceDriver.PerfectRunTime(sp, 0.72) <= ReferenceDriver.PerfectRunTime(raw, 0.72) + 0.03, c.Id + " lastik islakta ise yaramali");
            }
            
            {
                let sim = new DragSimulation(); sim.Reset(spec, 1);
                sim.SignalGo();
                for (let i = 0; i < DragSimulation.TickRate; i++) sim.Step(({}));
                check(sim.Phase == RacePhase.Racing && sim.LaunchResult == LaunchQuality.Bog, "Zorunlu kalkis zayif olmali");
            }
            
            {
                let sim = new DragSimulation(); sim.Reset(spec, 1);
                sim.Step(({ LeftPressed: true }));
                for (let i = 0; i < 10; i++) sim.Step(({ LeftPressed: true }));
                check(!sim.NitroActive, "Nitro CIK'tan once calismamali");
            }
            
            let lv1 = [ 1, 1, 1, 1, 1, 1, 1, 1 ]; let lv10 = [ 10, 10, 10, 10, 10, 10, 10, 10 ];
            let p0 = new Array(8).fill(0); let p3 = [ 3, 3, 3, 3, 3, 3, 3, 3 ];
            for (let c of VehicleCatalog.All)
            {
                check(UpgradeMath.PR(c, lv1, p0) == c.StockPR, c.Id + " stok PR");
                check(UpgradeMath.PR(c, lv10, p3) == c.MaxPR, c.Id + " maks PR");
            }
            check(UpgradeMath.LevelCost(CarClass.B, 2) == 6000, "B sinifi Lv2 maliyeti 6000 olmali");
            
            for (let r of Career.Rivals) check(VehicleCatalog.Get(r.CarId) != null, "Kariyer araci yok: " + r.CarId);
            SelfTests.passed=okCount;
            return fails;
        }
}

const err=SelfTests.Run();console.log("SelfTests gecti",SelfTests.passed,"hata",err.length);for(const e of err)console.log("  ",e);
let n=0;for(const car of VehicleCatalog.All)for(const g of[.84,1,.72])for(const d of[400,800]){let s=CarTuning.BuildForProgress(car,0);s.TrackLengthM=d;const a=ReferenceDriver.PerfectRunTime(s,g);s=CarTuning.BuildForProgress(car,1);s.TrackLengthM=d;const b=ReferenceDriver.PerfectRunTime(s,g);if(!(0<b&&b<a&&a<40))console.log("HATA",car.Id,g,d,a,b);n++}
console.log("DragChecks",n);
function run(car,grip,fps,early){const s=new DragSimulation();s.Reset(car,grip);let tick=0,acc=0;for(let fr=0;fr<fps*46;fr++){acc+=100;while(acc>=fps){acc-=fps;if(tick==300)s.SignalGo();s.Step({Throttle:s.Phase!=RacePhase.Staging||s.RpmNormalized<(car.LaunchPerfectMin+car.LaunchPerfectMax)*.5,LeftPressed:tick==(early?100:300)||(s.GoSignaled&&s.NitroCharge>=1&&!s.NitroActive),ShiftPressed:s.Phase==RacePhase.Racing&&!s.Shifting&&s.Gear<s.GearCount&&s.RpmNormalized>=(car.ShiftPerfectMin+car.ShiftPerfectMax)*.5});if(!isFinite(s.SpeedMs+s.Rpm+s.DistanceM))throw "Nonfinite";if(early&&s.FalseStart&&tick<300)return 0;if(s.FalseStart||(early&&tick>=300))throw "Launch classification "+early;if(s.Phase==RacePhase.Finished&&!early&&s.FinishTimeSec>0)return s.FinishTimeSec+"|"+tick;tick++}}throw "No finish"}
let c2=0,bad=0;for(const m of VehicleCatalog.All)for(const g of[.72,.84,1])for(const d of[400,800])for(const t of[0,.5,1]){const car=CarTuning.BuildForProgress(m,t);car.TrackLengthM=d;try{const e=run(car,g,30,false);for(const f of[60,90,120])if(run(car,g,f,false)!=e)throw "timing drift";run(car,g,60,true)}catch(e){if(bad++<8)console.log("HATA",m.Id,g,d,t,e)}c2++}
console.log("FrameChecks",c2,"hata",bad);
