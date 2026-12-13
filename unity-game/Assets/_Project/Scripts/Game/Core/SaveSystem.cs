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
                if (c.PaintHex == null) c.PaintHex = "";
                if (c.RimHex == null) c.RimHex = "";
                if (c.CaliperHex == null) c.CaliperHex = "";
                if (c.AeroHex == null) c.AeroHex = "";
            }
            if (p.Cars.Count == 0) p.Cars.Add(new OwnedCar { Id = "kivilcim_88" });
            if (p.Find(p.SelectedCarId) == null) p.SelectedCarId = p.Cars[0].Id;
            if (p.Cash < 0) p.Cash = 0;
            if (p.Gold < 0) p.Gold = 0;
            if (p.Level < 1) p.Level = 1;
            p.CareerIndex = Mathf.Clamp(p.CareerIndex, 0, Career.Count);
            if (string.IsNullOrEmpty(p.PlayerName)) p.PlayerName = "lenstedreal";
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
            var json = JsonUtility.ToJson(P);
            return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json));
        }

        public static bool ImportCode(string code)
        {
            try
            {
                var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(code.Trim()));
                var p = JsonUtility.FromJson<PlayerProfile>(json);
                if (p == null || p.Cars == null || p.Cars.Count == 0) return false;
                Sanitize(p);
                P = p;
                SaveNow();
                return true;
            }
            catch { return false; }
        }

        public static long Now { get { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } }
        public static long Today { get { return (long)Math.Floor(DateTimeOffset.Now.ToUnixTimeSeconds() / 86400.0 + DateTimeOffset.Now.Offset.TotalDays); } }
    }
}
