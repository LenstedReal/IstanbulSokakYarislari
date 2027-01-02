// LR / Istanbul Sokak Yarislari - Takilma bekcisi: yarista kare suresini olcer, butceyi sik asan cihazda yuku kademeli hafifletir.
// Ortalamaya degil takilan karelere bakar. Yaris icinde yalnizca ucuz ve gorunmez adimlar; cozunurluk yarislar arasinda duser.
using UnityEngine;

namespace LR.Game
{
    public sealed class FrameGuard : MonoBehaviour
    {
        public static int Level { get; private set; }   // 0 tam .. 3 en hafif
        const int Window = 90;
        int _n, _slow, _quality = -1;
        float _rest;

        void Update()
        {
            if (_quality != GameSettings.QualityLevel)
            {
                // oyuncu grafik seviyesini degistirdi: olcum bastan baslar
                bool first = _quality < 0;
                _quality = GameSettings.QualityLevel;
                if (!first && Level != 0) { Level = 0; GameSettings.SetAutoCap(0); if (Stage.I != null) Stage.I.ApplyTrim(); }
            }
            var rc = RaceController.I;
            bool racing = rc != null && (rc.StageNow == RaceStage.Countdown || rc.StageNow == RaceStage.Racing);
            if (!racing)
            {
                _n = 0; _slow = 0; _rest = 1f;
                if (rc == null || rc.StageNow != RaceStage.Intro) GameSettings.SetAutoCap(Level >= 3 ? (GameSettings.Preset == 0 ? 720 : 900) : 0);      // goruntu belirgin bozulmaz
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (_rest > 0f) { _rest -= dt; return; }
            if (dt > 0.25f) return;                                  // arka plandan donus
            float budget = 1f / Mathf.Clamp(Mathf.Min(GameSettings.Fps, GameSettings.ScreenHz), 60, 120);
            _n++;
            if (dt > budget * 1.35f) _slow++;
            if (_n < Window) return;
            if (_slow > Window / 6 && Level < 3)
            {
                Level++;
                _rest = 2f;
                if (Stage.I != null) Stage.I.ApplyTrim();
            }
            _n = 0; _slow = 0;
        }
    }
}
