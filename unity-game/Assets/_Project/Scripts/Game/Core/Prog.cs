// LR / Istanbul Sokak Yarislari - Ilerleme mantigi: XP/seviye, gunluk giris odulu, gunluk gorevler,
// basarilar, kutular, sezon kartı (pass), bonus odul, gelen kutusu, ligler. Tamamen cevrimdisi.
using System;
using System.Collections.Generic;
using LR.Economy;
using UnityEngine;

namespace LR.Game
{
    public enum Stat { Race, Win, BetWin, PerfectLaunch, PerfectShift, NitroUse, WetWin, Upgrade, CrateOpen, PinkWin, Win800 }

    public sealed class TaskDef
    {
        public string Key; public Stat Stat; public int Target; public long Cash; public int Gold; public int Crate = -1;
        public TaskDef(string key, Stat s, int target, long cash, int gold, int crate = -1) { Key = key; Stat = s; Target = target; Cash = cash; Gold = gold; Crate = crate; }
    }

    public sealed class AchDef
    {
        public string Id, Key; public Func<PlayerProfile, int> Value; public int Target; public long Cash; public int Gold;
        public AchDef(string id, string key, Func<PlayerProfile, int> v, int target, long cash, int gold) { Id = id; Key = key; Value = v; Target = target; Cash = cash; Gold = gold; }
    }

    public sealed class Reward
    {
        public long Cash; public int Gold; public int Crate = -1; public int ProCard = -1; public int Xp;
        public string Describe()
        {
            var parts = new List<string>();
            if (Cash > 0) parts.Add(Loc.T("cur.cash.n", Loc.Money(Cash)));
            if (Gold > 0) parts.Add(Loc.T("cur.gold.n", Gold));
            if (Crate >= 0) parts.Add(Loc.T("crate." + Crate));
            if (ProCard >= 0) parts.Add(Loc.T("procard.n", Loc.T("part." + ProCard)));
            if (Xp > 0) parts.Add("+" + Xp + " XP");
            return string.Join(" · ", parts.ToArray());
        }
    }

    public static class Prog
    {
        public static event Action Changed;
        public static void Notify() { SaveSystem.MarkDirty(); if (Changed != null) Changed(); }
        static PlayerProfile P { get { return SaveSystem.P; } }

        // ---------- XP / seviye
        public static long XpForLevel(int level) { return 1000 + 350L * (level - 1); }
        public static int MaxLevel = 60;

        public static void AddXp(int xp)
        {
            P.Xp += xp;
            while (P.Level < MaxLevel && P.Xp >= XpForLevel(P.Level))
            {
                P.Xp -= XpForLevel(P.Level);
                P.Level++;
                long cash = 15000L + 5000L * P.Level;
                P.Cash += cash; P.Gold += 10;
                UIRoot.I.ToastAchievement(Loc.T("level.up", P.Level) + "  +" + Loc.T("cur.cash.n", Loc.Money(cash)) + " · +" + Loc.T("cur.gold.n", 10));
            }
            if (P.Level >= MaxLevel && P.Xp > XpForLevel(P.Level))
            {
                // son seviyede XP cubugu dolu kalir; artan XP sezon kartina yazilmaya devam eder
                P.SeasonXpBase -= P.Xp - XpForLevel(P.Level);
                P.Xp = XpForLevel(P.Level);
            }
        }

        public static long TotalXp(PlayerProfile p)
        {
            long t = p.Xp;
            for (int l = 1; l < p.Level; l++) t += XpForLevel(l);
            return t;
        }

        public static int VipLevel(PlayerProfile p) { return Mathf.Clamp(p.Races / 25, 0, 10); }

        public static void Grant(Reward r)
        {
            if (r == null) return;
            P.Cash += r.Cash; P.TotalEarned += Math.Max(0, r.Cash);
            P.Gold += r.Gold;
            if (r.Crate >= 0 && r.Crate < 3) P.Crates[r.Crate]++;
            if (r.ProCard >= 0 && r.ProCard < 8) P.ProCards[r.ProCard]++;
            if (r.Xp > 0) AddXp(r.Xp);
            Notify();
        }

        // ---------- gunluk giris odulu (7 gunluk seri)
        public static bool DailyAvailable() { return P != null && P.LastDailyDay != SaveSystem.Today; }

        public static int NextStreakDay()
        {
            long today = SaveSystem.Today;
            if (P.LastDailyDay == today - 1) return P.DailyStreak % 7 + 1;
            return 1;
        }

        public static Reward DailyRewardFor(int day)
        {
            return new Reward { Cash = Career.DailyReward(day), Gold = Career.DailyGold(day), Crate = day == 7 ? 1 : -1 };
        }

        public static Reward ClaimDaily()
        {
            if (!DailyAvailable()) return null;
            int day = NextStreakDay();
            var r = DailyRewardFor(day);
            P.DailyStreak = day;
            P.LastDailyDay = SaveSystem.Today;
            Grant(r);
            return r;
        }

        // ---------- gunluk gorevler
        static readonly TaskDef[] TaskPool =
        {
            new TaskDef("task.races3", Stat.Race, 3, 8000, 0),
            new TaskDef("task.win2", Stat.Win, 2, 12000, 2),
            new TaskDef("task.bet2", Stat.BetWin, 2, 15000, 3),
            new TaskDef("task.launch3", Stat.PerfectLaunch, 3, 10000, 0),
            new TaskDef("task.shift10", Stat.PerfectShift, 10, 10000, 2),
            new TaskDef("task.nitro5", Stat.NitroUse, 5, 6000, 0),
            new TaskDef("task.wet1", Stat.WetWin, 1, 8000, 0, 0),
            new TaskDef("task.upgrade2", Stat.Upgrade, 2, 9000, 0),
            new TaskDef("task.win5", Stat.Win, 5, 25000, 5),
            new TaskDef("task.win800", Stat.Win800, 1, 14000, 2),
        };

        static TaskDef[] _tasks;
        static long _tasksDay = long.MinValue;

        public static TaskDef[] TodayTasks()
        {
            EnsureTaskDay();
            if (_tasks != null && _tasksDay == SaveSystem.Today) return _tasks;   // gun boyunca ayni liste
            var res = new TaskDef[5];
            var rng = new System.Random((int)(SaveSystem.Today % 100000) * 7919 + 13);
            var idx = new List<int>();
            for (int i = 0; i < TaskPool.Length; i++) idx.Add(i);
            for (int i = 0; i < 5; i++)
            {
                int k = rng.Next(idx.Count);
                res[i] = TaskPool[idx[k]];
                idx.RemoveAt(k);
            }
            _tasks = res; _tasksDay = SaveSystem.Today;
            return res;
        }

        static void EnsureTaskDay()
        {
            if (P.DailyTaskDay == SaveSystem.Today) return;
            P.DailyTaskDay = SaveSystem.Today;
            P.DailyProgress = new int[5];
            P.DailyClaimed = new bool[5];
            SaveSystem.MarkDirty();
        }

        public static void Report(Stat s, int amount = 1)
        {
            if (amount <= 0) return;
            var tasks = TodayTasks();
            for (int i = 0; i < 5; i++)
                if (tasks[i].Stat == s && !P.DailyClaimed[i])
                    P.DailyProgress[i] = Math.Min(tasks[i].Target, P.DailyProgress[i] + amount);
            SaveSystem.MarkDirty();
        }

        public static bool ClaimTask(int i)
        {
            var tasks = TodayTasks();
            if (i < 0 || i >= 5 || P.DailyClaimed[i] || P.DailyProgress[i] < tasks[i].Target) return false;
            P.DailyClaimed[i] = true;
            Grant(new Reward { Cash = tasks[i].Cash, Gold = tasks[i].Gold, Crate = tasks[i].Crate });
            return true;
        }

        public static int TasksDone()
        {
            var t = TodayTasks(); int n = 0;
            for (int i = 0; i < 5; i++) if (P.DailyProgress[i] >= t[i].Target) n++;
            return n;
        }

        // ---------- basarilar
        public static readonly AchDef[] Achievements =
        {
            new AchDef("first_win", "ach.first_win", p => p.Wins, 1, 10000, 5),
            new AchDef("wins10", "ach.wins10", p => p.Wins, 10, 30000, 10),
            new AchDef("wins50", "ach.wins50", p => p.Wins, 50, 120000, 30),
            new AchDef("wins150", "ach.wins150", p => p.Wins, 150, 400000, 80),
            new AchDef("races100", "ach.races100", p => p.Races, 100, 80000, 20),
            new AchDef("launch25", "ach.launch25", p => p.PerfectLaunches, 25, 40000, 10),
            new AchDef("shift100", "ach.shift100", p => p.PerfectShifts, 100, 60000, 15),
            new AchDef("cars5", "ach.cars5", p => p.Cars.Count, 5, 100000, 20),
            new AchDef("cars15", "ach.cars15", p => p.Cars.Count, VehicleCatalog.All.Length, 1000000, 200),
            new AchDef("career", "ach.career", p => p.CareerIndex, Career.Count, 500000, 100),
            new AchDef("bet10", "ach.bet10", p => p.BetWins, 10, 60000, 15),
            new AchDef("pink1", "ach.pink1", p => p.PinkWins, 1, 50000, 20),
            new AchDef("crates10", "ach.crates10", p => p.Crates_Opened, 10, 40000, 10),
            new AchDef("level20", "ach.level20", p => p.Level, 20, 150000, 40),
        };

        public static bool AchClaimable(AchDef a) { return !P.AchClaimed.Contains(a.Id) && a.Value(P) >= a.Target; }

        public static bool ClaimAch(AchDef a)
        {
            if (!AchClaimable(a)) return false;
            P.AchClaimed.Add(a.Id);
            Grant(new Reward { Cash = a.Cash, Gold = a.Gold });
            return true;
        }

        /// <summary>Yeni tamamlanan basarilar icin bildirim (bir kez).</summary>
        static readonly HashSet<string> _announced = new HashSet<string>();
        /// <summary>Acilista: daha once ulasilmis (alinmamis) basarilar yeniden "acildi" diye duyurulmaz; yalnizca bu oturumda yeni ulasilanlar.</summary>
        public static void PrimeAnnouncements()
        {
            if (P == null) return;
            foreach (var a in Achievements) if (AchClaimable(a)) _announced.Add(a.Id);
        }

        public static void AnnounceAchievements()
        {
            foreach (var a in Achievements)
                if (AchClaimable(a) && _announced.Add(a.Id))
                    UIRoot.I.ToastAchievement(Loc.T("ach.unlocked") + " " + Loc.T(a.Key));
        }

        // ---------- kutular
        public static readonly long[] CrateCash = { 25000, 90000, 0 };
        public static readonly int[] CrateGold = { 0, 0, 40 };

        public static TxResult BuyCrate(int type)
        {
            if (type < 0 || type > 2) return TxResult.NotForSale;
            if (P.Cash < CrateCash[type]) return TxResult.NotEnoughCash;
            if (P.Gold < CrateGold[type]) return TxResult.NotEnoughGold;
            P.Cash -= CrateCash[type]; P.Gold -= CrateGold[type];
            P.Crates[type]++;
            Notify();
            return TxResult.Ok;
        }

        static readonly System.Random _crateRng = new System.Random();

        /// <summary>Ise yarayan bir Pro Kart parcasi secer: araclardaki bos Pro yuvasi eldeki karttan fazla olan parcalar. Hepsi doluysa -1.</summary>
        static int RollProCard()
        {
            var need = new List<int>();
            for (int i = 0; i < UpgradeMath.PartCount; i++)
            {
                int free = 0;
                foreach (var c in P.Cars) free += UpgradeMath.ProTiers - c.Pro[i];
                if (free > P.ProCards[i]) need.Add(i);
            }
            return need.Count == 0 ? -1 : need[_crateRng.Next(need.Count)];
        }

        /// <summary>Pro Kart yazar; yeri yoksa karsiligi kadar nakit ekler.</summary>
        static void AddCard(Reward r, long cashInstead)
        {
            r.ProCard = RollProCard();
            if (r.ProCard < 0) r.Cash += cashInstead;
        }

        // Denge: kutunun nakit + altin degeri fiyatinin belirgin altinda kalir (al-ac dongusuyle para basilamaz); farki Pro Kart kapatir.
        public static Reward OpenCrate(int type)
        {
            if (type < 0 || type > 2 || P.Crates[type] <= 0) return null;
            P.Crates[type]--;
            P.Crates_Opened++;
            var rng = _crateRng;
            var r = new Reward();
            switch (type)
            {
                case 0: r.Cash = 10000 + rng.Next(0, 3) * 5000; if (rng.NextDouble() < 0.25) AddCard(r, 5000); else r.Gold = 1 + rng.Next(3); break;
                case 1: r.Cash = 35000 + rng.Next(0, 4) * 10000; if (rng.NextDouble() < 0.60) AddCard(r, 15000); else r.Gold = 5; break;
                default: r.Cash = 60000 + rng.Next(0, 5) * 10000; r.Gold = 5 + rng.Next(6); AddCard(r, 20000); break;
            }
            Report(Stat.CrateOpen);
            Grant(r);
            return r;
        }

        // ---------- ozel teklifler (altin -> nakit)
        public static readonly int[] OfferGold = { 10, 50, 120 };
        public static readonly long[] OfferCash = { 25000, 140000, 380000 };

        public static TxResult BuyOffer(int i)
        {
            if (i < 0 || i >= OfferGold.Length) return TxResult.NotForSale;
            if (P.Gold < OfferGold[i]) return TxResult.NotEnoughGold;
            P.Gold -= OfferGold[i];
            P.Cash += OfferCash[i];
            Notify();
            return TxResult.Ok;
        }

        // ---------- 4 saatlik bonus (reklamsiz)
        public const long BonusPeriodMs = 4L * 3600L * 1000L;
        public static long BonusRemainingMs() { return Math.Max(0, P.BonusLastUnixMs + BonusPeriodMs - SaveSystem.Now); }
        public static long BonusAmount() { return 5000L + 1500L * P.Level; }
        public static bool ClaimBonus()
        {
            if (BonusRemainingMs() > 0) return false;
            P.BonusLastUnixMs = SaveSystem.Now;
            Grant(new Reward { Cash = BonusAmount() });
            return true;
        }

        // ---------- sezon karti (30 kademe, ucretsiz)
        public const int PassTiers = 30;
        public static long PassXpPerTier = 1800;
        public const int SeasonDays = 30;
        public static long SeasonXp() { return Math.Max(0L, TotalXp(P) - P.SeasonXpBase); }
        public static int PassTierReached() { return (int)Math.Min(PassTiers, SeasonXp() / PassXpPerTier); }
        public static int SeasonDaysLeft() { return (int)Math.Max(0L, Math.Min(SeasonDays, P.SeasonStartDay + SeasonDays - SaveSystem.Today)); }

        /// <summary>30 gunde bir yeni sezon. Acilmis ama alinmamis kademeler once otomatik verilir: odul kaybolmaz.</summary>
        public static bool RollSeason()
        {
            if (P == null) return false;
            long today = SaveSystem.Today;
            if (P.SeasonNo <= 0)
            {
                P.SeasonNo = 1; P.SeasonStartDay = today; P.SeasonXpBase = 0;   // eski kayit: mevcut kademeler korunur
                SaveSystem.MarkDirty();
                return false;
            }
            if (P.SeasonStartDay > today) { P.SeasonStartDay = today; SaveSystem.MarkDirty(); }   // cihaz saati geri alinmis
            long passed = (today - P.SeasonStartDay) / SeasonDays;
            if (passed <= 0) return false;
            int reached = PassTierReached();
            while (P.PassClaimed < reached) { P.PassClaimed++; Grant(PassReward(P.PassClaimed)); }
            P.PassClaimed = 0;
            P.SeasonXpBase = TotalXp(P);
            P.SeasonNo++;
            P.SeasonStartDay += passed * SeasonDays;
            Notify();
            return true;
        }
        public static Reward PassReward(int tier)
        {
            var r = new Reward();
            if (tier % 10 == 0) { r.Crate = 2; r.Gold = 30; }
            else if (tier % 5 == 0) { r.Crate = 1; r.Gold = 10; }
            else if (tier % 3 == 0) { r.ProCard = tier % 8; }
            else if (tier % 2 == 0) { r.Gold = 5; }
            else r.Cash = 10000L * (1 + tier / 3);
            return r;
        }
        public static bool ClaimPass(int tier)
        {
            if (tier != P.PassClaimed + 1 || tier > PassTierReached()) return false;
            P.PassClaimed = tier;
            Grant(PassReward(tier));
            return true;
        }

        // ---------- gelen kutusu
        public static readonly string[] Inbox = { "mail.welcome", "mail.ai", "mail.season" };
        public static Reward InboxReward(int i)
        {
            switch (i) { case 0: return new Reward { Gold = 20, Cash = 25000 }; case 1: return new Reward { Crate = 0 }; default: return new Reward { Gold = 10 }; }
        }
        public static int UnreadInbox()
        {
            if (P == null) return 0;
            int n = 0;
            foreach (var m in Inbox) if (!P.InboxRead.Contains(m)) n++;
            return n;
        }
        public static void ClaimInbox(int i)
        {
            if (i < 0 || i >= Inbox.Length || P.InboxRead.Contains(Inbox[i])) return;
            P.InboxRead.Add(Inbox[i]);
            Grant(InboxReward(i));
        }

        // ---------- lig
        public static readonly int[] LeagueWins = { 0, 10, 30, 60, 100, 160 };
        public static int League(PlayerProfile p)
        {
            int l = 0;
            for (int i = 0; i < LeagueWins.Length; i++) if (p.Wins >= LeagueWins[i]) l = i;
            return l;
        }

        // ---------- yaris gecmisi
        public static void AddHistory(RaceRecord r)
        {
            P.History.Insert(0, r);
            while (P.History.Count > 25) P.History.RemoveAt(P.History.Count - 1);
        }
    }
}
