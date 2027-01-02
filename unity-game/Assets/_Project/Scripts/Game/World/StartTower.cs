// LR / Istanbul Sokak Yarislari - Start tabelasi: solda elmas LR logosu, sagda 3, 2, 1, GO! Geri sayim yalniz burada gorunur.
// Yaninda sirayla yanan lambalar. Bekleme ve yaris sonunda damali bayrak. Yalnizca durum degisince guncellenir.
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class StartTower : MonoBehaviour
    {
        static readonly Color Amber = new Color(1f, 0.38f, 0.04f), Green = new Color(0.10f, 1f, 0.25f);
        static readonly string[] Names = { "World/start_go", "World/start_1", "World/start_2", "World/start_3", "World/start_bekle" };
        const float Mid = 2.48f, High = 1.35f, LogoW = 1.69f, NumW = 2.36f;      // m; ust kenar dukkan tabelalarinin altinda kalir

        readonly Texture2D[] _tex = new Texture2D[5];
        readonly Material[] _lamps = new Material[4];         // ustten: sari, sari, sari, yesil
        Material _num;
        Light _light;
        int _shown = -99;
        bool _blink;
        float _punch;

        public static StartTower Build(Transform parent, Vector3 pos)
        {
            var go = new GameObject("StartTree");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var s = go.AddComponent<StartTower>();
            s.Make();
            return s;
        }

        static Material Mat(Color c, Color e)
        {
            var m = new Material(LRMaterials.Lit);
            m.SetColor("_Color", c); m.SetFloat("_Metallic", 0.4f); m.SetFloat("_Glossiness", 0.5f); m.SetColor("_EmissionColor", e);
            return m;
        }

        Material Face(string name, float z, float w, Texture2D tex, float glow)
        {
            var q = new GameObject(name);
            q.transform.SetParent(transform, false);
            q.transform.localPosition = new Vector3(0.165f, Mid, z);
            q.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);       // yola (+x) bakar
            q.transform.localScale = new Vector3(w, High, 1f);
            q.AddComponent<MeshFilter>().sharedMesh = WorldManager.SharedQuad;
            var mr = q.AddComponent<MeshRenderer>();
            var m = Mat(Color.black, new Color(glow, glow, glow));
            if (tex != null) m.SetTexture("_EmissionMap", tex);
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return m;
        }

        void Make()
        {
            for (int i = 0; i < Names.Length; i++) _tex[i] = Resources.Load<Texture2D>(Names[i]);
            var t = transform;
            var dark = Mat(new Color(0.05f, 0.05f, 0.055f), Color.black);
            var trim = Mat(new Color(0.8f, 0.3f, 0.05f), new Color(0.85f, 0.25f, 0.03f));
            const float Wide = LogoW + NumW + 0.24f;
            float legs = Mid - High * 0.5f;
            WorldManager.Box(t, new Vector3(0f, legs * 0.5f, -1.9f), new Vector3(0.14f, legs, 0.14f), dark);
            WorldManager.Box(t, new Vector3(0f, legs * 0.5f, 1.9f), new Vector3(0.14f, legs, 0.14f), dark);
            WorldManager.Box(t, new Vector3(0f, Mid, 0f), new Vector3(0.30f, High + 0.16f, Wide), dark);
            WorldManager.Box(t, new Vector3(0.01f, Mid + High * 0.5f + 0.11f, 0f), new Vector3(0.34f, 0.07f, Wide + 0.04f), trim);
            WorldManager.Box(t, new Vector3(0.01f, Mid - High * 0.5f - 0.11f, 0f), new Vector3(0.34f, 0.05f, Wide + 0.04f), trim);
            // kadrajda +z sag taraftir: logo solda, sayi sagda
            Face("Logo", -Wide * 0.5f + 0.08f + LogoW * 0.5f, LogoW, Resources.Load<Texture2D>("World/start_logo"), 0.85f);
            _num = Face("Sayi", Wide * 0.5f - 0.08f - NumW * 0.5f, NumW, _tex[4], 0.75f);
            // lamba kolonu
            float lz = -Wide * 0.5f - 0.40f;
            WorldManager.Box(t, new Vector3(0f, 1.2f, lz), new Vector3(0.12f, 2.4f, 0.12f), dark);
            for (int i = 0; i < 4; i++)
            {
                float y = Mid + 0.62f - i * 0.42f;
                WorldManager.Box(t, new Vector3(0.02f, y, lz), new Vector3(0.26f, 0.40f, 0.42f), dark);
                _lamps[i] = Mat(new Color(0.06f, 0.06f, 0.06f), Color.black);
                WorldManager.Box(t, new Vector3(0.17f, y, lz), new Vector3(0.05f, 0.27f, 0.27f), _lamps[i]);
                WorldManager.Box(t, new Vector3(0.02f, y, lz - 0.23f), new Vector3(0.18f, 0.27f, 0.05f), _lamps[i]);   // kalkis cizgisine bakan yuz
            }
            var lg = new GameObject("PanoIsik");
            lg.transform.SetParent(t, false);
            lg.transform.localPosition = new Vector3(1.4f, Mid, 0f);
            _light = lg.AddComponent<Light>();
            _light.type = LightType.Point; _light.range = 9f; _light.shadows = LightShadows.None;
            Show(4);
        }

        void Update()
        {
            var rc = RaceController.I;
            int n = 4;                                        // 4: bekleme, 3-2-1, 0: GO
            bool blink = false;
            if (rc != null && (rc.StageNow == RaceStage.Countdown || rc.StageNow == RaceStage.Racing || rc.StageNow == RaceStage.Finishing))
            {
                n = rc.CountNumber;
                float since = rc.Clock - RaceController.GoAt;
                if (n == 0) { blink = since > 0.5f && since < 3f && ((int)(since * 6f) & 1) == 1; if (since > 6f) n = 4; }
            }
            if (n != _shown || blink != _blink) { if (n != _shown && n < 4) _punch = 1f; _blink = blink; Show(n); }
            if (_punch > 0f)                                  // her sayi parlayarak gelir, yerine oturur
            {
                _punch = Mathf.Max(0f, _punch - Time.deltaTime * 4f);
                float e = (_blink ? 0.4f : 0.8f) + 0.2f * _punch * _punch;      // 1 ustu beyaza patlar
                _num.SetColor("_EmissionColor", new Color(e, e, e));
            }
        }

        void Show(int n)
        {
            _shown = n;
            bool go = n == 0;
            for (int i = 0; i < 4; i++)
            {
                bool on = i == 3 ? go : (n >= 1 && n <= 3 && i <= 3 - n);
                Color c = i == 3 ? Green : Amber;
                _lamps[i].SetColor("_Color", on ? c * 0.3f : new Color(0.06f, 0.06f, 0.06f));
                _lamps[i].SetColor("_EmissionColor", on ? c * 0.95f : Color.black);
            }
            var tex = _tex[Mathf.Clamp(n, 0, 4)];
            if (tex != null) _num.SetTexture("_EmissionMap", tex);
            float e = n == 4 ? 0.7f : (_blink ? 0.4f : 0.8f);
            _num.SetColor("_EmissionColor", new Color(e, e, e));
            _light.color = go ? new Color(0.35f, 1f, 0.45f) : new Color(1f, 0.55f, 0.2f);
            _light.intensity = go ? 2f : (n == 4 ? 0.8f : 1.5f);
            Shader.SetGlobalVector("_LRCrowdLight", Crowd.DayLight(go ? Crowd.GoLight : Crowd.StageLight));
        }
    }
}
