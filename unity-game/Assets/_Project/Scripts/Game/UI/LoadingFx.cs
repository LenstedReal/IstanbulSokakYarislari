// LR / Istanbul Sokak Yarislari - Yukleme ekrani susleri: cubugun ucundaki isik ve kivilcimlar, yagmurlu yarista yagmur,
// yuzde 100'de far patlamasi. Nesneler bir kez kurulur, her karede yalnizca yerleri ve renkleri degisir.
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class LoadingFx
    {
        const int Sparks = 14, Drops = 44;
        static Sprite _soft;
        readonly Image[] _spark = new Image[Sparks];
        readonly Vector2[] _pos = new Vector2[Sparks], _vel = new Vector2[Sparks];
        readonly float[] _life = new float[Sparks];
        readonly RectTransform[] _drop = new RectTransform[Drops];
        readonly float[] _speed = new float[Drops];
        readonly GameObject _rain;
        readonly RectTransform _rainRt;
        readonly Image _tip, _flash;
        float _flashT = -1f;
        int _next;

        /// <summary>Kenari yumusak yuvarlak isik lekesi (calisirken bir kez uretilir).</summary>
        static Sprite Soft()
        {
            if (_soft != null) return _soft;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * a * a * a));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _soft = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return _soft;
        }

        static Image Dot(Transform p, string name, float w, float h, Color c)
        {
            var rt = UI.Rect(p, name);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = Soft();
            im.color = c;
            im.raycastTarget = false;
            return im;
        }

        public LoadingFx(RectTransform rainHost, RectTransform bar, RectTransform flashHost)
        {
            _rainRt = UI.Stretch(UI.Rect(rainHost, "Rain"));
            _rain = _rainRt.gameObject;
            for (int i = 0; i < Drops; i++)
            {
                var d = UI.Box(_rainRt, "D", Anc.BL, 0, 0, 2f, Random.Range(46f, 88f), new Color(0.75f, 0.82f, 0.95f, Random.Range(0.10f, 0.22f)), 10f);
                d.raycastTarget = false;
                _drop[i] = d.rectTransform;
                _speed[i] = Random.Range(1500f, 2400f);
                _drop[i].anchoredPosition = new Vector2(Random.Range(0f, 2600f), Random.Range(0f, 1200f));
            }
            _tip = Dot(bar, "TipGlow", 230f, 230f, new Color(1f, 0.52f, 0.16f, 0.85f));
            for (int i = 0; i < Sparks; i++) _spark[i] = Dot(bar, "Spark", 14f, 14f, Color.clear);
            _flash = Dot(flashHost, "Flash", 2300f, 1500f, Color.clear);
            _flash.rectTransform.anchorMin = _flash.rectTransform.anchorMax = new Vector2(0.35f, 0.50f);   // karanlikta bekleyen aracin farlari
        }

        public void Begin(bool rain)
        {
            _rain.SetActive(rain);
            _flashT = -1f;
            _flash.color = Color.clear;
            for (int i = 0; i < Sparks; i++) { _life[i] = 0f; _spark[i].color = Color.clear; }
        }

        public void Flash() { if (_flashT < 0f) _flashT = 0f; }
        public bool FlashDone { get { return _flashT > 0.42f; } }

        /// <summary>x: cubugun dolan ucu (cubuk icinde px), h: o dilimin yuksekligi.</summary>
        public void Tick(float dt, float x, float h, bool moving)
        {
            _tip.rectTransform.anchoredPosition = new Vector2(x, h * 0.5f);
            _tip.color = new Color(1f, 0.52f, 0.16f, 0.70f + 0.18f * Mathf.Sin(Time.unscaledTime * 17f));
            if (moving && Random.value < dt * 40f)
            {
                int i = _next;
                _next = (_next + 1) % Sparks;
                _life[i] = 1f;
                _pos[i] = new Vector2(x, h * 0.6f);
                _vel[i] = new Vector2(Random.Range(-260f, 90f), Random.Range(140f, 420f));
            }
            for (int i = 0; i < Sparks; i++)
            {
                if (_life[i] <= 0f) continue;
                _life[i] -= dt * 2.4f;
                _vel[i].y -= 900f * dt;
                _pos[i] += _vel[i] * dt;
                _spark[i].rectTransform.anchoredPosition = _pos[i];
                _spark[i].color = new Color(1f, 0.78f, 0.42f, Mathf.Clamp01(_life[i]));
            }
            if (_rain.activeSelf)
            {
                float w = Mathf.Max(1920f, _rainRt.rect.width) + 200f, top = Mathf.Max(1080f, _rainRt.rect.height) + 100f;
                for (int i = 0; i < Drops; i++)
                {
                    var p = _drop[i].anchoredPosition;
                    p.y -= _speed[i] * dt; p.x -= _speed[i] * dt * 0.14f;
                    if (p.y < -100f || p.x < -100f) p = new Vector2(Random.Range(0f, w), top);
                    _drop[i].anchoredPosition = p;
                }
            }
            if (_flashT >= 0f)
            {
                _flashT += dt;
                float a = _flashT < 0.10f ? _flashT / 0.10f : Mathf.Clamp01(1f - (_flashT - 0.10f) / 0.38f);
                _flash.color = new Color(0.90f, 0.95f, 1f, a * 0.95f);
            }
        }
    }
}
