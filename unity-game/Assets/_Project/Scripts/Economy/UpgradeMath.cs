using System;

namespace LR.Economy
{
    public enum Part : byte { Motor, Aktarma, Turbo, Nitro, Lastik, Suspansiyon, Fren, Aerodinamik }

    /// <summary>
    /// PR ve yukseltme hesaplari. Sartnamedeki 0.32/0.34/0.18/0.16 agirliklari, parcalarin
    /// hiz/ivme/kontrol/nitro katkisini dagitmak icin kullanilir; PR stok ile maks arasinda
    /// bu agirlikli ilerlemeyle hesaplanir (boylece PR her zaman katalogdaki aralikta kalir).
    /// </summary>
    public static class UpgradeMath
    {
        public const int PartCount = 8;
        public const int MaxLevel = 10;
        public const int ProTiers = 3;           // Pro Ayar A/B/C
        public const int SubCount = 3, SubStages = 3;   // parca basina 3 alt parca x 3 asama = 9 yukseltme (Lv 1..10)
        public const float ProShare = 0.15f;     // ilerlemenin %15'i Pro ayarlardan
        public const double CostGrowth = 1.20;   // denge: 1.38 -> 1.20 (B araci tam yukseltme 4.3 M -> ~0.8 M)

        // Parca -> (hiz, ivme, kontrol, nitro) katkisi
        static readonly float[,] Contrib =
        {
            {0.55f,0.45f,0f,0f},   // Motor
            {0.30f,0.60f,0.10f,0f},// Aktarma
            {0.45f,0.55f,0f,0f},   // Turbo
            {0f,0f,0f,1f},         // Nitro
            {0f,0.50f,0.50f,0f},   // Lastik
            {0f,0.20f,0.80f,0f},   // Suspansiyon
            {0f,0f,1f,0f},         // Fren
            {0.60f,0f,0.40f,0f},   // Aerodinamik
        };
        static readonly float[] StatWeight = { 0.32f, 0.34f, 0.18f, 0.16f };

        public static long BasePartCost(CarClass c)
        {
            switch (c) { case CarClass.S: return 40000; case CarClass.A: return 16000; default: return 5000; }
        }

        /// <summary>level -> level+1 maliyeti (level 1..9). Base * CostGrowth^(Lv-1).</summary>
        public static long LevelCost(CarClass c, int currentLevel)
        {
            if (currentLevel < 1 || currentLevel >= MaxLevel) throw new ArgumentOutOfRangeException(nameof(currentLevel));
            return (long)Math.Round(BasePartCost(c) * Math.Pow(CostGrowth, currentLevel - 1) / 100.0) * 100;
        }

        /// <summary>En geride kalan alt parca (esitlikte ilki); hepsi son asamadaysa -1.</summary>
        public static int LowestSub(int[] subs, int part)
        {
            int best = -1, v = SubStages;
            for (int s = 0; s < SubCount; s++)
            {
                int x = subs[part * SubCount + s];
                if (x < v) { v = x; best = s; }
            }
            return best;
        }

        /// <summary>Alt parca asamalarini parca seviyesiyle esitler (eski kayit, odul araci). Tutarliysa dokunmaz.</summary>
        public static void FitSubs(int[] levels, int[] subs)
        {
            for (int p = 0; p < PartCount; p++)
            {
                int sum = 0; bool ok = true;
                for (int s = 0; s < SubCount; s++) { int v = subs[p * SubCount + s]; sum += v; if (v < 0 || v > SubStages) ok = false; }
                int need = Clamp(levels[p], 1, MaxLevel) - 1;
                if (ok && sum == need) continue;
                for (int s = 0; s < SubCount; s++) subs[p * SubCount + s] = need / SubCount + (s < need % SubCount ? 1 : 0);
            }
        }

        static float PartWeight(int part)
        {
            float w = 0f;
            for (int s = 0; s < 4; s++) w += Contrib[part, s] * StatWeight[s];
            return w;
        }

        /// <summary>0..1 yukseltme ilerlemesi. levels: 1..10, pro: 0..3</summary>
        public static float Progress(int[] levels, int[] pro)
        {
            float total = 0f, got = 0f;
            for (int p = 0; p < PartCount; p++)
            {
                float w = PartWeight(p);
                total += w;
                float lv = (Clamp(levels[p], 1, MaxLevel) - 1) / (float)(MaxLevel - 1);
                float pr = Clamp(pro[p], 0, ProTiers) / (float)ProTiers;
                got += w * (lv * (1f - ProShare) + pr * ProShare);
            }
            return total > 0f ? got / total : 0f;
        }

        /// <summary>Tek parcanin 0..1 ilerlemesi (seviye + Pro).</summary>
        public static float PartLevel01(int[] levels, int[] pro, Part part)
        {
            int i = (int)part;
            return (Clamp(levels[i], 1, MaxLevel) - 1) / (float)(MaxLevel - 1) * (1f - ProShare) + Clamp(pro[i], 0, ProTiers) / (float)ProTiers * ProShare;
        }

        public static int PR(CarInfo car, int[] levels, int[] pro)
        {
            return (int)Math.Round(car.StockPR + (car.MaxPR - car.StockPR) * Progress(levels, pro));
        }

        /// <summary>Fizikte kullanilacak carpanlar: tork, kutle azalmasi, tutus, nitro gucu.</summary>
        public static void PhysicsMultipliers(int[] levels, int[] pro, out float torque, out float grip, out float nitro, out float drag)
        {
            float[] s = new float[4];
            float[] w = new float[4];
            for (int p = 0; p < PartCount; p++)
            {
                float lv = (Clamp(levels[p], 1, MaxLevel) - 1) / (float)(MaxLevel - 1) * (1f - ProShare) + Clamp(pro[p], 0, ProTiers) / (float)ProTiers * ProShare;
                for (int k = 0; k < 4; k++) { s[k] += Contrib[p, k] * lv; w[k] += Contrib[p, k]; }
            }
            float speed = s[0] / w[0], accel = s[1] / w[1], ctrl = s[2] / w[2], nit = s[3] / w[3];
            torque = 1f + 0.22f * accel + 0.08f * speed;
            grip = 1f + 0.18f * ctrl;
            nitro = 1f + 0.40f * nit;
            drag = 1f - 0.10f * speed;
        }

        static int Clamp(int v, int a, int b) { return v < a ? a : (v > b ? b : v); }
        static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
    }
}
