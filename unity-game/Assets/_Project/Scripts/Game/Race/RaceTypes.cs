// LR / Istanbul Sokak Yarislari - Yaris oturumu, katilimcilar ve yapay zeka surucu.
using System;
using System.Collections.Generic;
using LR.Economy;
using LR.SharedPhysics;
using UnityEngine;

namespace LR.Game
{
    public enum RaceMode { Career, Bet, FourP, PinkSlip, Quick, Daily, Test, Series, Cup }

    /// <summary>Lastik secimi: sokak her havada orta, yagmur ve kis lastigi kendi havasinda daha iyi tutar.</summary>
    public enum Tyre : byte { Street, Rain, Winter }

    public sealed class RaceEntry
    {
        public string Name;
        public string CarId;
        public OwnedCar Look;
        public float Progress;       // rakip yukseltme ilerlemesi
        public float Skill = 0.6f;
        public bool Player;
        public float LaneX;
        public int PR;
        public DragCarSpec Spec;
        public DragSimulation Sim;
        public CarRig Rig;
        public AIDriver Ai;
        public int Place;
        public bool Dq;
        public float CoastV = -1f, CoastM, CoastZ, CoastT;   // bitisten sonra: yalniz gorsel hiz ve alinan yol (sonucu degistirmez)
        public float PrevDist;       // onceki fizik adimindaki mesafe (gorsel ara degerleme)
    }

    public sealed class RaceSession
    {
        public RaceMode Mode;
        public string TrackId = "bogaz";
        public float Distance = 400f;
        public long Bet;
        public WeatherKind Weather;
        public DayPart Part;            // gunun dilimi
        public bool Tutorial;           // egitim: kolay rakip, adim adim yonlendirme, vites aninda yavaslama
        public int CareerIndex = -1;
        public int CareerStep = -1;     // 0..3 (3 = patron)
        public RaceRule Rule;
        public Tyre Tyre;               // oyuncunun lastigi
        public string PlayerCarId;      // test/gunluk denemede odunc arac
        public readonly List<RaceEntry> Entries = new List<RaceEntry>();
        public RaceEntry PlayerEntry { get { foreach (var e in Entries) if (e.Player) return e; return null; } }
        public RaceEntry MainRival { get { foreach (var e in Entries) if (!e.Player) return e; return null; } }
        public bool HasBet { get { return Mode == RaceMode.Bet || Mode == RaceMode.FourP || Mode == RaceMode.PinkSlip; } }
        public bool Rewardless { get { return Mode == RaceMode.Test; } }
        public bool BetFled;            // rakip "korkup kacti"
        public bool PlayerFled;         // oyuncu "korkup kac"
    }

    public sealed class RaceResult
    {
        public bool Won, FalseStart, Fled;
        public int Place;
        public float Time, RivalTime, Reaction, RivalReaction, TopKmh, NitroSec;
        public int PerfectShifts, Shifts;
        public LaunchQuality Launch;
        public readonly List<KeyValuePair<string, long>> Lines = new List<KeyValuePair<string, long>>();
        public long TotalCash;
        public int Gold, Xp;
        public string WonCarId, LostCarId;
        public bool CareerAdvanced, CareerComplete;
        public RaceSession Session;
    }

    /// <summary>Yapay zeka: ReferenceDriver mantigi + beceriye bagli tepki, devir ve vites hatalari.</summary>
    public sealed class AIDriver
    {
        readonly float _skill;
        readonly System.Random _rng;
        float _reaction, _launchTarget, _shiftTarget, _nitroAt;
        bool _launched, _rightHeld;
        float _goTime = -1f, _t;

        public AIDriver(float skill, int seed)
        {
            _skill = Mathf.Clamp01(skill);
            _rng = new System.Random(seed);
            _reaction = Mathf.Lerp(0.12f, 0f, _skill) + (float)_rng.NextDouble() * Mathf.Lerp(0.08f, 0.01f, _skill);   // oyuncu kilitle 0 sn'de kalkar: iyi rakip de ona yakin
            NewShiftTarget();
            _nitroAt = 1.2f + (float)_rng.NextDouble() * Mathf.Lerp(3f, 0.6f, _skill);
        }

        void NewShiftTarget()
        {
            // yetenekli surucu %86-92 araliginin ortasina yakin
            float spread = Mathf.Lerp(0.09f, 0.015f, _skill);
            _shiftTarget = 0.89f + ((float)_rng.NextDouble() * 2f - 1f) * spread;
        }

        public DragInput Step(DragSimulation sim)
        {
            var s = sim.Spec;
            var inp = new DragInput();
            _t += DragSimulation.FixedDt;
            if (sim.GoSignaled && _goTime < 0f) _goTime = _t;
            if (sim.Phase == RacePhase.Staging)
            {
                if (_launchTarget <= 0f)
                {
                    float mid = (s.LaunchPerfectMin + s.LaunchPerfectMax) * 0.5f;
                    _launchTarget = mid + ((float)_rng.NextDouble() * 2f - 1f) * Mathf.Lerp(0.16f, 0.03f, _skill);
                }
                _rightHeld = sim.RpmNormalized < _launchTarget;
                inp.Throttle = _rightHeld;
                if (_goTime >= 0f && !_launched && _t - _goTime >= _reaction) { inp.LeftPressed = true; _launched = true; }
            }
            else
            {
                inp.Throttle = true;
                if (!sim.Shifting && sim.Gear < sim.GearCount && sim.RpmNormalized >= _shiftTarget) { inp.ShiftPressed = true; NewShiftTarget(); }
                if (sim.NitroCharge >= 1f && !sim.NitroActive && _goTime >= 0f && _t - _goTime > _nitroAt) inp.LeftPressed = true;
            }
            return inp;
        }
    }
}
