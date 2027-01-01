// LR / Istanbul Sokak Yarislari - Start kulesi: geri sayimla yanan lambalar + LED pano (3, 2, 1, GO!).
// Yaris disinda panoda LR yazar. Yalnizca durum degisince cizilir.
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class StartTower : MonoBehaviour
    {
        const int W = 26, H = 15, Dot = 4;                    // LED sayisi ve LED basina piksel
        static readonly Color Amber = new Color(1f, 0.38f, 0.04f), Green = new Color(0.10f, 1f, 0.25f), White = new Color(1f, 0.95f, 0.85f);

        Texture2D _tex;
        Color32[] _px;
        readonly Material[] _lamps = new Material[4];         // ustten: sari, sari, sari, yesil
        Light _light;
        int _shown = -99;
        bool _blink;

        static readonly string[] Three = { "11111", "00001", "00001", "01111", "00001", "00001", "11111" };
        static readonly string[] Two = { "11111", "00001", "00001", "11111", "10000", "10000", "11111" };
        static readonly string[] One = { "00100", "01100", "00100", "00100", "00100", "00100", "01110" };
        static readonly string[] G = { "01111", "10000", "10000", "10011", "10001", "10001", "01111" };
        static readonly string[] O = { "01110", "10001", "10001", "10001", "10001", "10001", "01110" };
        static readonly string[] Bang = { "1", "1", "1", "1", "1", "0", "1" };
        static readonly string[] L = { "10000", "10000", "10000", "10000", "10000", "10000", "11111" };
        static readonly string[] R = { "11110", "10001", "10001", "11110", "10100", "10010", "10001" };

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

        void Make()
        {
            var t = transform;
            var dark = Mat(new Color(0.05f, 0.05f, 0.055f), Color.black);
            var trim = Mat(new Color(0.8f, 0.3f, 0.05f), new Color(1.5f, 0.42f, 0.05f));
            // iki ayak, pano kasasi, ince turuncu cizgiler
            WorldManager.Box(t, new Vector3(0f, 1.9f, -1.25f), new Vector3(0.14f, 3.6f, 0.14f), dark);
            WorldManager.Box(t, new Vector3(0f, 1.9f, 1.25f), new Vector3(0.14f, 3.6f, 0.14f), dark);
            WorldManager.Box(t, new Vector3(0f, 3.75f, 0f), new Vector3(0.30f, 1.72f, 2.86f), dark);
            WorldManager.Box(t, new Vector3(0.01f, 4.65f, 0f), new Vector3(0.34f, 0.07f, 2.9f), trim);
            WorldManager.Box(t, new Vector3(0.01f, 2.86f, 0f), new Vector3(0.34f, 0.05f, 2.9f), trim);
            // lamba kolonu
            WorldManager.Box(t, new Vector3(0f, 1.2f, -1.85f), new Vector3(0.12f, 2.4f, 0.12f), dark);
            for (int i = 0; i < 4; i++)
            {
                float y = 3.55f - i * 0.42f;
                WorldManager.Box(t, new Vector3(0.02f, y, -1.85f), new Vector3(0.26f, 0.40f, 0.42f), dark);
                _lamps[i] = Mat(new Color(0.06f, 0.06f, 0.06f), Color.black);
                WorldManager.Box(t, new Vector3(0.17f, y, -1.85f), new Vector3(0.05f, 0.27f, 0.27f), _lamps[i]);
                WorldManager.Box(t, new Vector3(0.02f, y, -2.08f), new Vector3(0.18f, 0.27f, 0.05f), _lamps[i]);   // kalkis cizgisine bakan yuz
            }
            // LED pano: yola (+x) bakar
            _tex = new Texture2D(W * Dot, H * Dot, TextureFormat.RGBA32, true) { name = "StartPano", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            _px = new Color32[W * Dot * H * Dot];
            var q = new GameObject("Pano");
            q.transform.SetParent(t, false);
            q.transform.localPosition = new Vector3(0.165f, 3.77f, 0f);
            q.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            q.transform.localScale = new Vector3(2.6f, 1.5f, 1f);
            q.AddComponent<MeshFilter>().sharedMesh = WorldManager.SharedQuad;
            var mr = q.AddComponent<MeshRenderer>();
            var m = Mat(Color.black, new Color(2.2f, 2.2f, 2.2f));
            m.SetTexture("_EmissionMap", _tex);
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var lg = new GameObject("PanoIsik");
            lg.transform.SetParent(t, false);
            lg.transform.localPosition = new Vector3(1.4f, 3.4f, 0f);
            _light = lg.AddComponent<Light>();
            _light.type = LightType.Point; _light.range = 9f; _light.shadows = LightShadows.None;
            Show(4);
        }

        void Update()
        {
            var rc = RaceController.I;
            int n = 4;                                        // 4: bekleme (LR), 3-2-1, 0: GO, -1: yaris sonrasi
            bool blink = false;
            if (rc != null && (rc.StageNow == RaceStage.Countdown || rc.StageNow == RaceStage.Racing || rc.StageNow == RaceStage.Finishing))
            {
                n = rc.CountNumber;
                float since = rc.Clock - RaceController.GoAt;
                if (n == 0) { blink = since > 0.5f && since < 3f && ((int)(since * 6f) & 1) == 1; if (since > 6f) n = 4; }
            }
            if (n != _shown || blink != _blink) { _blink = blink; Show(n); }
        }

        void Show(int n)
        {
            _shown = n;
            bool go = n == 0;
            for (int i = 0; i < 4; i++)
            {
                bool on = i == 3 ? go : (n >= 1 && n <= 3 && i <= 3 - n);
                Color c = i == 3 ? Green : Amber;
                _lamps[i].SetColor("_Color", on ? c : new Color(0.06f, 0.06f, 0.06f));
                _lamps[i].SetColor("_EmissionColor", on ? c * 3.2f : Color.black);
            }
            Color ink = go ? Green : (n == 4 ? White : Amber);
            Color back = go ? (_blink ? Green * 0.42f : Green * 0.10f) : Color.black;
            for (int i = 0; i < _px.Length; i++) _px[i] = new Color32(0, 0, 0, 255);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) Led(x, y, back + new Color(0.012f, 0.012f, 0.014f));
            if (go) { Glyph(G, 2, 2, 2, 1, ink); Glyph(O, 11, 2, 2, 1, ink); Glyph(Bang, 20, 2, 2, 2, ink); }
            else if (n == 4) { Glyph(L, 4, 4, 1, 1, ink); Glyph(R, 13, 4, 1, 1, ink); }
            else Glyph(n == 3 ? Three : (n == 2 ? Two : One), 8, 1, 2, 2, ink);
            _tex.SetPixels32(_px);
            _tex.Apply(true);
            _light.color = go ? new Color(0.35f, 1f, 0.45f) : new Color(1f, 0.55f, 0.2f);
            _light.intensity = go ? 3f : (n == 4 ? 0.8f : 1.8f);
            Shader.SetGlobalVector("_LRCrowdLight", go ? Crowd.GoLight : Crowd.StageLight);
        }

        // k: nokta kalinligi (yatay), kh: dusey
        void Glyph(string[] g, int x0, int y0, int k, int kh, Color c)
        {
            int hh = Mathf.Min(kh, (H - y0) / g.Length);
            if (hh < 1) hh = 1;
            for (int r = 0; r < g.Length; r++)
                for (int x = 0; x < g[r].Length; x++)
                    if (g[r][x] == '1')
                        for (int a = 0; a < k; a++) for (int b = 0; b < hh; b++) Led(x0 + x * k + a, H - 1 - (y0 + r * hh + b), c);
        }

        void Led(int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            var q = (Color32)c; q.a = 255;
            for (int j = 0; j < Dot - 1; j++) for (int i = 0; i < Dot - 1; i++) _px[(y * Dot + j) * W * Dot + x * Dot + i] = q;
        }
    }
}
