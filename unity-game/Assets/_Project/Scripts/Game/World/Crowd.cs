// LR / Istanbul Sokak Yarislari - Maskeli seyirciler. Parcalar (9 maske, 3 kiyafet, kol, telefon, bayrak, bariyer)
// Resources/Crowd/Kalabalik.bytes icinden okunur, her grup tek aga dizilir; hareketi LR/Crowd shader'i hesaplar.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class Crowd : MonoBehaviour
    {
        sealed class Part { public Vector3[] V, N; public byte[] C; public ushort[] T; }

        const int Body = 0, Legs = 1, UpArm = 2, LowArm = 3, Head = 4, Phone = 5, Flag = 6, Fence = 7;
        const float FenceX = -6.42f, FirstRow = -6.95f, RowStep = 0.65f;

        static List<Part>[] _parts;                 // ture gore; bir kez okunur

        static readonly Color32[] Wear = {
            new Color32(208, 88, 30, 0), new Color32(44, 45, 50, 0), new Color32(206, 208, 214, 0), new Color32(50, 88, 156, 0), new Color32(166, 46, 58, 0),
            new Color32(42, 122, 110, 0), new Color32(124, 80, 164, 0), new Color32(178, 146, 88, 0), new Color32(90, 96, 104, 0) };
        static readonly Color32[] Masks = {
            new Color32(214, 217, 222, 0), new Color32(214, 217, 222, 0), new Color32(68, 70, 76, 0), new Color32(243, 138, 52, 0), new Color32(205, 62, 65, 0),
            new Color32(90, 148, 205, 0), new Color32(217, 190, 97, 0), new Color32(172, 176, 183, 0), new Color32(90, 172, 160, 0) };
        static readonly Color32[] Leds = {
            new Color32(255, 172, 71, 255), new Color32(237, 249, 255, 255), new Color32(90, 237, 255, 255), new Color32(255, 90, 111, 255),
            new Color32(158, 255, 148, 255), new Color32(255, 136, 237, 255), new Color32(255, 237, 136, 255) };
        static readonly Color32 Dark = new Color32(45, 46, 51, 0), Glass = new Color32(20, 22, 27, 0), Steel = new Color32(186, 188, 191, 0),
            Jean = new Color32(43, 49, 65, 0), Black = new Color32(41, 41, 43, 0), Screen = new Color32(178, 202, 230, 255), Amber = new Color32(255, 168, 65, 255),
            FlagOrange = new Color32(255, 130, 40, 0), FlagDark = new Color32(30, 30, 34, 0);

        MeshRenderer _mr;
        MaterialPropertyBlock _pb;
        Mesh _mesh;
        Material _mat;
        float _cheer = 0.2f;
        bool _finish, _line;
        readonly List<MeshRenderer> _more = new List<MeshRenderer>();
        static readonly int IdCheer = Shader.PropertyToID("_Cheer"), IdPass = Shader.PropertyToID("_Pass"), IdCar = Shader.PropertyToID("_LRCrowdCar"), IdLight = Shader.PropertyToID("_LRCrowdLight");

        /// <summary>Kaldirima (x eksi taraf) bir seyirci grubu kurar. gapA..gapB arasinda ilk sira bos kalir (start kulesi).</summary>
        public static Crowd Build(Transform parent, string name, float z, float from, float to, float gapA, float gapB, int seed, bool finish)
        {
            if (!Read()) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            var c = go.AddComponent<Crowd>();
            c._finish = finish;
            c.Fill(from, to, gapA, gapB, seed);
            return c;
        }

        /// <summary>Yaris boyunca kesintisiz seyirci: tek sira, ayni mesh pesi sira dizilir (kadraj disi parcalar cizilmez).</summary>
        public static Crowd BuildLine(Transform parent, string name, float from, float to, int seed)
        {
            const float Part = 24f;
            int n = Mathf.FloorToInt((to - from) / Part);
            if (n < 1 || !Read()) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, from);
            var c = go.AddComponent<Crowd>();
            c._line = true;
            float span = (to - from) / n;
            c.Fill(0.3f, span - 0.3f, 0f, 0f, seed);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            for (int i = 1; i < n; i++)
            {
                var k = new GameObject(name + i);
                k.transform.SetParent(go.transform, false);
                k.transform.localPosition = new Vector3(0f, 0f, i * span);
                k.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = k.AddComponent<MeshRenderer>();
                r.sharedMaterial = c._mr.sharedMaterial;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.Off;
                c._more.Add(r);
            }
            return c;
        }

        static bool Read()
        {
            if (_parts != null) return true;
            var ta = Resources.Load<TextAsset>("Crowd/Kalabalik");
            if (ta == null) { Debug.LogError("Missing crowd parts: Kalabalik"); return false; }
            byte[] b = ta.bytes;
            Resources.UnloadAsset(ta);
            if (b.Length < 8 || b[0] != 'K' || b[1] != 'L' || b[2] != 'B' || b[3] != '1') { Debug.LogError("Bad crowd file"); return false; }
            int o = 4, n = BitConverter.ToInt32(b, o); o += 4;
            var all = new List<Part>[8];
            for (int i = 0; i < all.Length; i++) all[i] = new List<Part>();
            for (int i = 0; i < n; i++)
            {
                int kind = BitConverter.ToInt32(b, o), nv = BitConverter.ToInt32(b, o + 4), nt = BitConverter.ToInt32(b, o + 8); o += 12;
                var p = new Part { V = new Vector3[nv], N = new Vector3[nv], C = new byte[nv], T = new ushort[nt] };
                var f = new float[nv * 6];
                Buffer.BlockCopy(b, o, f, 0, nv * 24); o += nv * 24;
                for (int k = 0; k < nv; k++)
                {
                    p.V[k] = new Vector3(f[k * 6], f[k * 6 + 1], f[k * 6 + 2]);
                    p.N[k] = new Vector3(f[k * 6 + 3], f[k * 6 + 4], f[k * 6 + 5]);
                }
                Buffer.BlockCopy(b, o, p.C, 0, nv); o += (nv + 3) / 4 * 4;
                Buffer.BlockCopy(b, o, p.T, 0, nt * 2); o += (nt * 2 + 3) / 4 * 4;
                all[kind].Add(p);
            }
            _parts = all;
            return true;
        }

        readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
        readonly List<Color32> _c = new List<Color32>();
        readonly List<Vector4> _a = new List<Vector4>(), _b = new List<Vector4>();
        readonly List<int> _t = new List<int>();

        void Add(Part p, float part, float side, float phase, float style, Vector4 who, Color32[] pal)
        {
            int o = _v.Count;
            bool mirror = side < 0f;
            var a = new Vector4(part, side, phase, style);
            for (int i = 0; i < p.V.Length; i++)
            {
                var v = p.V[i]; var n = p.N[i];
                if (mirror) { v.x = -v.x; n.x = -n.x; }
                _v.Add(v); _n.Add(n); _c.Add(pal[p.C[i]]); _a.Add(a); _b.Add(who);
            }
            for (int i = 0; i < p.T.Length; i += 3)
            {
                _t.Add(o + p.T[i]);
                _t.Add(o + p.T[mirror ? i + 2 : i + 1]);
                _t.Add(o + p.T[mirror ? i + 1 : i + 2]);
            }
        }

        void Fill(float from, float to, float gapA, float gapB, int seed)
        {
            var r = new System.Random(seed);
            Func<float, float, float> rnd = (x, y) => x + (y - x) * (float)r.NextDouble();
            int q = GameSettings.QualityLevel;
            int rows = q == 0 || _line ? 1 : 2;      // boylar ve sira sayisi: arkadaki binalari kapatmasin
            float step = _line ? (q == 0 ? 1.3f : 0.84f) : (q == 0 ? 0.85f : 0.66f);
            int heads = _parts[Head].Count, bodies = _parts[Body].Count;
            int[] styles = { 0, 0, 0, 1, 1, 2, 2, 3, 3, 4 };
            for (int row = 0; row < rows; row++)
            {
                int last = -1;
                float x0 = FirstRow - row * RowStep;
                for (float z = from + (row & 1) * step * 0.5f; z <= to; z += step)
                {
                    if (r.NextDouble() < 0.07) continue;
                    if (row == 0 && z > gapA && z < gapB) continue;
                    int m = r.Next(heads);
                    if (m == last) m = (m + 1 + r.Next(heads - 1)) % heads;      // yan yana ayni maske olmaz
                    last = m;
                    int w = r.Next(Wear.Length), w2 = (w + 1 + r.Next(Wear.Length - 1)) % Wear.Length;
                    int st = styles[r.Next(styles.Length)];
                    float ph = (float)r.NextDouble();
                    var led = Leds[r.Next(Leds.Length)];
                    var pal = new[] { Wear[w], Wear[w2], Dark, Masks[r.Next(Masks.Length)], Glass, led, Steel, r.NextDouble() < 0.6 ? Jean : Black };
                    var who = new Vector4(x0 + rnd(-0.08f, 0.08f), z + rnd(-0.10f, 0.10f), Mathf.PI * 0.5f, rnd(0.78f, 0.86f));
                    Add(_parts[Body][r.Next(bodies)], 0f, 1f, ph, st, who, pal);
                    Add(_parts[Legs][0], 1f, 1f, ph, st, who, pal);
                    Add(_parts[Head][m], 4f, 1f, ph, st, who, pal);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Add(_parts[UpArm][0], 2f, s, ph, st, who, pal);
                        Add(_parts[LowArm][0], 3f, s, ph, st, who, pal);
                    }
                    if (st == 2)
                    {
                        pal[5] = Screen;
                        Add(_parts[Phone][0], 3f, 1f, ph, st, who, pal);
                    }
                    else if (st == 4)
                    {
                        // bayrak hep LR renklerinde (turuncu-siyah elmas): hicbir ulke bayragina benzemez
                        bool dark = (m & 1) == 0;
                        pal[1] = dark ? FlagDark : FlagOrange; pal[5] = dark ? FlagOrange : FlagDark;
                        Add(_parts[Flag][0], 3f, 1f, ph, st, who, pal);
                    }
                }
            }
            // bariyer: parcanin onu +z, yola (+x) cevrilir
            var fp = new[] { Wear[0], Wear[0], new Color32(36, 36, 40, 0), Dark, Dark, Amber, Steel, Dark };
            var src = _parts[Fence][0];
            for (float z = from; z <= to + 0.5f && !_line; z += 2f)     // yaris boyunca onlerinde LED serit var
            {
                int o = _v.Count;
                for (int i = 0; i < src.V.Length; i++)
                {
                    var v = src.V[i]; var n = src.N[i];
                    _v.Add(new Vector3(FenceX + v.z, 0.15f + v.y, z - v.x));
                    _n.Add(new Vector3(n.z, n.y, -n.x));
                    _c.Add(fp[src.C[i]]); _a.Add(new Vector4(5f, 1f, 0f, 0f)); _b.Add(Vector4.zero);
                }
                foreach (var i in src.T) _t.Add(o + i);
            }

            var mesh = new Mesh { name = "Kalabalik", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetColors(_c); mesh.SetUVs(0, _a); mesh.SetUVs(1, _b);
            mesh.SetTriangles(_t, 0, false);
            // kisiler shader'da yerlerine tasinir: sinir kutusu elle verilir
            mesh.bounds = new Bounds(new Vector3(-7.6f, 1.6f, (from + to) * 0.5f), new Vector3(4f, 4.4f, to - from + 4f));
            mesh.UploadMeshData(true);
            _v.Clear(); _n.Clear(); _c.Clear(); _a.Clear(); _b.Clear(); _t.Clear();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            _mr = gameObject.AddComponent<MeshRenderer>();
            _mesh = mesh;
            _mat = new Material(LRMaterials.Find("LR/Crowd")) { name = "Kalabalik" };
            _mr.sharedMaterial = _mat;
            _mr.shadowCastingMode = ShadowCastingMode.Off;
            _mr.lightProbeUsage = LightProbeUsage.Off;
            _pb = new MaterialPropertyBlock();
            Shader.SetGlobalVector(IdLight, DayLight(StageLight));
        }

        /// <summary>Seyirciyi aydinlatan isik gunun saatine uyar: gunduz gunes zaten yeter, projektor kisilir. w: parlaklik tavani.</summary>
        public static Vector4 DayLight(Vector4 v)
        {
            if (Weather.Part == DayPart.Night) return v;
            return Weather.Part == DayPart.Evening ? Vector4.Lerp(v, new Vector4(0.56f, 0.44f, 0.38f, 0.84f), 0.75f) : Vector4.Lerp(v, new Vector4(0.24f, 0.23f, 0.21f, 0.82f), 0.85f);
        }

        public static readonly Vector4 StageLight = new Vector4(0.95f, 0.90f, 0.84f, 0.88f), GoLight = new Vector4(0.66f, 1.10f, 0.74f, 0.88f);

        // her yarista yeniden kurulur: ag ve malzeme bellekte kalmasin
        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_mat != null) Destroy(_mat);
        }

        void Update()
        {
            if (_mr == null) return;
            var rc = RaceController.I;
            float want = 0.18f, speed = 1.2f, pass = 0f;      // pass: onunden araba gecen kisim ayrica costurulur (yalniz yaris surerken)
            Vector4 car = Vector4.zero;
            if (rc != null && rc.S != null && rc.S.PlayerEntry != null && rc.S.PlayerEntry.Rig != null)
            {
                Vector3 cp = rc.S.PlayerEntry.Rig.transform.position;
                car = new Vector4(cp.x, cp.y, cp.z, 1f);
                float since = rc.Clock - RaceController.GoAt;
                switch (rc.StageNow)
                {
                    case RaceStage.Intro: want = 0.58f; break;          // sahne acilirken seyirci coktan ayakta
                    case RaceStage.Countdown: want = 0.58f + 0.09f * (4 - Mathf.Clamp(rc.CountNumber, 0, 4)); break;   // her sayida biraz daha kizisir
                    case RaceStage.Racing:
                    case RaceStage.Finishing:
                        pass = 1f;
                        if (_line) { want = rc.StageNow == RaceStage.Finishing ? 1f : 0.85f; speed = 2f; }      // cizgi gecilince butun sokak ayaga kalkar
                        else if (_finish) want = Mathf.Abs(cp.z - transform.position.z) < 70f ? 1f : 0.35f;                  // arabalar yaklasinca ayaga kalkar
                        else { want = since < 4f ? 1f : 0.85f; speed = 6f; }                                              // GO: patlama
                        break;
                    case RaceStage.Done: want = _finish || _line ? 1f : 0.3f; break;      // arac durdugunda yanindaki seyirci de sevinir
                }
                if (_finish) speed = 2.5f;
            }
            _cheer = Mathf.MoveTowards(_cheer, want, speed * Time.deltaTime);
            Shader.SetGlobalVector(IdCar, car);
            _mr.GetPropertyBlock(_pb);
            _pb.SetFloat(IdCheer, _cheer);
            _pb.SetFloat(IdPass, pass);
            _mr.SetPropertyBlock(_pb);
            for (int i = 0; i < _more.Count; i++) _more[i].SetPropertyBlock(_pb);
        }
    }
}
