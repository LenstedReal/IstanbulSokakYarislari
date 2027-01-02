// LR / Istanbul Sokak Yarislari - Seyircinin havaya attigi konfeti: GO'da, araclar onlerinden gecerken ve bitiste.
// Tek parcacik sistemi; kagitlar seyirci sirasindan cikar, agirlikla suzulup doner. Dusuk kalitede sayisi azalir.
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class Confetti : MonoBehaviour
    {
        static readonly Color[] Paper = { new Color(1f, 0.38f, 0.06f), new Color(0.96f, 0.94f, 0.88f), new Color(0.12f, 0.58f, 0.95f), new Color(1f, 0.80f, 0.20f), new Color(0.10f, 0.10f, 0.12f) };
        static Material _mat;
        ParticleSystem _ps;
        float _acc, _finish;
        bool _go, _end;

        public static void Build(Transform parent, float finishZ)
        {
            var go = new GameObject("Konfeti");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Confetti>();
            c._finish = finishZ;
            c.Make();
        }

        void Make()
        {
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.startLifetime = 2.4f; main.startSpeed = 0f; main.startSize = 0.07f;
            main.maxParticles = GameSettings.QualityLevel == 0 ? 90 : 320;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.28f;
            var sh = _ps.shape; sh.enabled = false;
            var em = _ps.emission; em.rateOverTime = 0f;
            var ro = _ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            if (_mat == null)
            {
                _mat = new Material(LRMaterials.Find("LR/Smoke")) { name = "Konfeti" };
                _mat.SetTexture("_MainTex", Texture2D.whiteTexture);
            }
            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            _ps.Play();
        }

        void Throw(int n, float z, float half)
        {
            if (GameSettings.QualityLevel == 0) n = (n + 2) / 3;
            for (int i = 0; i < n; i++)
            {
                var p = new ParticleSystem.EmitParams();
                p.position = new Vector3(Random.Range(-7.3f, -6.5f), 1.5f, z + Random.Range(-half, half));
                p.velocity = new Vector3(Random.Range(0.2f, 1.8f), Random.Range(2.6f, 5.0f), Random.Range(-0.7f, 0.7f));
                p.startSize = Random.Range(0.045f, 0.10f);
                p.startLifetime = Random.Range(1.6f, 2.8f);
                p.rotation = Random.Range(0f, 360f);
                p.startColor = Paper[Random.Range(0, Paper.Length)];
                _ps.Emit(p, 1);
            }
        }

        void Update()
        {
            var rc = RaceController.I;
            if (_ps == null || rc == null || rc.S == null || rc.S.PlayerEntry == null || rc.S.PlayerEntry.Rig == null) return;
            bool run = rc.StageNow == RaceStage.Racing || rc.StageNow == RaceStage.Finishing;
            if (!run) { if (rc.StageNow == RaceStage.Countdown) { _go = false; _end = false; } return; }
            float z = rc.S.PlayerEntry.Rig.transform.position.z;
            if (!_go) { _go = true; Throw(90, 3f, 13f); }                                   // GO patlamasi
            if (!_end && rc.StageNow == RaceStage.Finishing) { _end = true; Throw(130, _finish + 6f, 16f); }
            _acc += Time.deltaTime * 26f;                                                   // onlerinden gecen arabaya
            while (_acc >= 1f) { _acc -= 1f; Throw(1, z + 7f, 7f); }
        }
    }
}
