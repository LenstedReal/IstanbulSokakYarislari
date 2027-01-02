// LR / Istanbul Sokak Yarislari - Cevrimdisi profil kaydi (JSON, atomik yazma + yedek).
using System;
using System.IO;
using LR.Economy;
using UnityEngine;

namespace LR.Game
{
    public static class SaveSystem
    {
        public static PlayerProfile P { get; private set; }
        static string PathMain { get { return Path.Combine(Application.persistentDataPath, "profil.json"); } }
        static string PathBak { get { return Path.Combine(Application.persistentDataPath, "profil.bak.json"); } }
        static bool _dirty;

        public static void Load()
        {
            P = TryRead(PathMain) ?? TryRead(PathMain + ".tmp") ?? TryRead(PathBak);   // silme ile tasima arasinda kesilen yazma
            if (P == null) P = PlayerProfile.NewPlayer();
            Sanitize(P);
            FixClock();
        }

        /// <summary>
        /// Cihaz saati geri alinmissa: gelecekte kalan gun/saat damgalari bugune cekilir. Boylece saati geri almak yeni odul
        /// vermez, yanlislikla ileri kalmis bir saat de odulleri gunlerce kilitlemez.
        /// </summary>
        public static void FixClock()
        {
            if (P == null) return;
            long d = Today, n = Now;
            if (P.LastDailyDay > d) { P.LastDailyDay = d; _dirty = true; }
            if (P.DailyTaskDay > d) { P.DailyTaskDay = d; _dirty = true; }
            if (P.DailyTrialDay > d) { P.DailyTrialDay = d; _dirty = true; }
            if (P.BuyBackDay > d) { P.BuyBackDay = d; _dirty = true; }
            if (P.BonusLastUnixMs > n) { P.BonusLastUnixMs = n; _dirty = true; }
        }

        static PlayerProfile TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var txt = File.ReadAllText(path);
                if (string.IsNullOrEmpty(txt)) return null;
                var p = JsonUtility.FromJson<PlayerProfile>(txt);
                return p != null && p.Cars != null && p.Cars.Count > 0 ? p : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] okunamadi: " + path + " " + e.Message);
                return null;
            }
        }

        /// <summary>Eski kayitlardaki eksik alanlari tamamlar; gecersiz degerleri duzeltir.</summary>
        static void Sanitize(PlayerProfile p)
        {
            if (p.ProCards == null || p.ProCards.Length != 8) p.ProCards = new int[8];
            if (p.Crates == null || p.Crates.Length != 3) p.Crates = new int[3];
            if (p.DailyProgress == null || p.DailyProgress.Length != 5) p.DailyProgress = new int[5];
            if (p.DailyClaimed == null || p.DailyClaimed.Length != 5) p.DailyClaimed = new bool[5];
            if (p.AchClaimed == null) p.AchClaimed = new System.Collections.Generic.List<string>();
            if (p.History == null) p.History = new System.Collections.Generic.List<RaceRecord>();
            if (p.InboxRead == null) p.InboxRead = new System.Collections.Generic.List<string>();
            if (p.Cars == null) p.Cars = new System.Collections.Generic.List<OwnedCar>();
            for (int i = p.Cars.Count - 1; i >= 0; i--)
            {
                var c = p.Cars[i];
                if (c == null || VehicleCatalog.Get(c.Id) == null) { p.Cars.RemoveAt(i); continue; }
                if (c.Levels == null || c.Levels.Length != 8) c.Levels = new[] { 1, 1, 1, 1, 1, 1, 1, 1 };
                if (c.Pro == null || c.Pro.Length != 8) c.Pro = new int[8];
                for (int k = 0; k < 8; k++)
                {
                    c.Levels[k] = Mathf.Clamp(c.Levels[k], 1, UpgradeMath.MaxLevel);
                    c.Pro[k] = Mathf.Clamp(c.Pro[k], 0, UpgradeMath.ProTiers);
                }
                if (c.ProSel == null || c.ProSel.Length != 8) c.ProSel = new int[8];
                if (c.Subs == null || c.Subs.Length != 24) c.Subs = new int[24];
                UpgradeMath.FitSubs(c.Levels, c.Subs);
                bool anySel = false;
                for (int k = 0; k < 8; k++) if (c.ProSel[k] > 0 || (c.ProOpen != null && k < c.ProOpen.Length && c.ProOpen[k] != 0)) anySel = true;   // ProOpen doluysa kayit yenidir: oyuncunun cikardigi ayar geri takilmaz
                // 2.0 kaydi: acilmis pro ayarlar takili gelsin, guc kaybi olmasin
                if (!anySel) for (int k = 0; k < 8; k++) c.ProSel[k] = c.Pro[k];
                for (int k = 0; k < 8; k++) { c.ProSel[k] = Mathf.Clamp(c.ProSel[k], 0, UpgradeMath.ProTiers); if (c.ProSel[k] > 0 && !Ledger.HasPro(c, k, c.ProSel[k])) c.ProSel[k] = 0; }
                c.Wear = Mathf.Clamp(c.Wear, 0, 100);
                if (c.PaintHex == null) c.PaintHex = "";
                if (c.RimHex == null) c.RimHex = "";
                if (c.CaliperHex == null) c.CaliperHex = "";
                if (c.AeroHex == null) c.AeroHex = "";
                c.Finish = Mathf.Clamp(c.Finish, 0, CarRig.FinishCount - 1);
                c.RideLevel = Mathf.Clamp(c.RideLevel, 0, CarRig.RideLevels - 1);
                c.Sticker = Mathf.Clamp(c.Sticker, 0, CarRig.StickerCount);
                c.Tint = Mathf.Clamp(c.Tint, 0, CarRig.TintLevels - 1);
                if (c.SeatHex == null) c.SeatHex = "";
                if (c.NeonHex == null) c.NeonHex = "";
                if (c.LightHex == null) c.LightHex = "";
                if (c.StripeHex == null) c.StripeHex = "";
                if (c.SmokeHex == null) c.SmokeHex = "";
                c.PlateText = string.IsNullOrEmpty(c.PlateText) ? "" : (PlateRules.Clean(c.PlateText, true) ?? "");
                if (c.Unlocked == null) c.Unlocked = new System.Collections.Generic.List<string>();
            }
            if (p.Cars.Count == 0) p.Cars.Add(new OwnedCar { Id = "kivilcim_88" });
            if (p.Find(p.SelectedCarId) == null) p.SelectedCarId = p.Cars[0].Id;
            if (string.IsNullOrEmpty(p.LastCarId) || p.LastCarId == p.SelectedCarId || p.Find(p.LastCarId) == null) p.LastCarId = "";
            if (p.Cash < 0) p.Cash = 0;
            if (p.Gold < 0) p.Gold = 0;
            p.Level = Mathf.Clamp(p.Level, 1, Prog.MaxLevel);
            if (p.Xp < 0) p.Xp = 0;
            p.PassClaimed = Mathf.Clamp(p.PassClaimed, 0, Prog.PassTiers);
            for (int i = 0; i < p.Crates.Length; i++) if (p.Crates[i] < 0) p.Crates[i] = 0;
            for (int i = 0; i < p.ProCards.Length; i++) if (p.ProCards[i] < 0) p.ProCards[i] = 0;
            if (p.Best400 == null || p.Best400.Length != Tracks.All.Length) p.Best400 = new float[Tracks.All.Length];
            if (p.Wins < 0) p.Wins = 0;
            if (p.Races < p.Wins) p.Races = p.Wins;
            p.CareerIndex = Mathf.Clamp(p.CareerIndex, 0, Career.Count);
            p.CareerStep = p.CareerIndex >= Career.Count ? 0 : Mathf.Clamp(p.CareerStep, 0, Career.Steps - 1);
            p.SeriesStep = Mathf.Clamp(p.SeriesStep, 0, Career.SeriesRaces);
            p.CupClaimed = Mathf.Clamp(p.CupClaimed, 0, Career.CupGoals.Length);
            if (p.LostCars == null) p.LostCars = new System.Collections.Generic.List<OwnedCar>();
            if (string.IsNullOrEmpty(p.PlayerName)) p.PlayerName = PlayerProfile.DefaultName;
        }

        public static void MarkDirty() { _dirty = true; }

        public static void SaveNow()
        {
            if (P == null) return;
            try
            {
                P.UpdatedUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                string json = JsonUtility.ToJson(P);
                string tmp = PathMain + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(PathMain)) File.Copy(PathMain, PathBak, true);
                if (File.Exists(PathMain)) File.Delete(PathMain);
                File.Move(tmp, PathMain);
                _dirty = false;
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] yazilamadi: " + e.Message);
            }
        }

        public static void Tick()
        {
            if (_dirty) SaveNow();
        }

        public static void ResetProgress()
        {
            P = PlayerProfile.NewPlayer();
            SaveNow();
        }

        public static string ExportCode()
        {
            string body = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(P)));
            return CodePrefix + body + "." + Sign(body);
        }

        const string CodePrefix = "ISR1.";

        /// <summary>Yedek kodunun imzasi: elle degistirilen kod yuklenmez (cevrimdisi oldugu icin caydirici duzeyde).</summary>
        static string Sign(string body)
        {
            using (var h = new System.Security.Cryptography.HMACSHA256(System.Text.Encoding.UTF8.GetBytes("isr.yedek.v1|" + ProfileSalt)))
            {
                var b = h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(body));
                var sb = new System.Text.StringBuilder(32);
                for (int i = 0; i < 16; i++) sb.Append(b[i].ToString("x2"));
                return sb.ToString();
            }
        }
        const string ProfileSalt = "bogaz-galata-28f1-lr";

        static string PathImportBak { get { return Path.Combine(Application.persistentDataPath, "profil.onceki.json"); } }
        /// <summary>Kod yuklemeden onceki ilerleme duruyor mu?</summary>
        public static bool CanUndoImport { get { return File.Exists(PathImportBak); } }
        public static bool UndoImport()
        {
            var p = TryRead(PathImportBak);
            if (p == null) return false;
            Sanitize(p);
            P = p;
            FixClock();
            SaveNow();
            try { File.Delete(PathImportBak); } catch (Exception) { }
            return true;
        }

        public static bool ImportCode(string code)
        {
            try
            {
                code = code.Trim();
                int dot = code.LastIndexOf('.');
                if (!code.StartsWith(CodePrefix, StringComparison.Ordinal) || dot <= CodePrefix.Length) return false;
                string body = code.Substring(CodePrefix.Length, dot - CodePrefix.Length);
                if (!string.Equals(Sign(body), code.Substring(dot + 1), StringComparison.Ordinal)) return false;
                var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(body));
                var p = JsonUtility.FromJson<PlayerProfile>(json);
                if (p == null || p.Cars == null || p.Cars.Count == 0) return false;
                Sanitize(p);
                File.WriteAllText(PathImportBak, JsonUtility.ToJson(P));   // geri donus icin
                P = p;
                FixClock();
                SaveNow();
                return true;
            }
            catch { return false; }
        }

        public static long Now { get { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } }
        public static long Today { get { return (long)Math.Floor(DateTimeOffset.Now.ToUnixTimeSeconds() / 86400.0 + DateTimeOffset.Now.Offset.TotalDays); } }
    }
}
