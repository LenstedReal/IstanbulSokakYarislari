// LR / Istanbul Sokak Yarislari - Acilis (LR logosu -> "by Lenstedreal / Made with Unity®" baslik karti)
// ve yukleme ekrani (kirmizi bar gercek yuzdeye gore dolar).
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class ScreenSplash : UIScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override bool ShowBack { get { return false; } }
        Image _logo, _card;
        Shape _bg;

        protected override void Build()
        {
            _bg = UI.Box(Root, "Bg", Anc.C, 0, 0, 4000, 4000, Color.black);
            _bg.raycastTarget = true;
            _logo = UI.Img(Root, "LR", Anc.C, 0, 0, 520, 520, "Brand/lr_logo");
            _card = UI.Img(Root, "Card", Anc.C, 0, 0, 1920, 1080, "Brand/title_card", false);
            UI.Stretch(_card.rectTransform);
            _card.preserveAspect = true;
            UI.Hit(_bg.rectTransform, () => _skip = true, Sfx.Click).GetComponent<PressFx>().Silent = true;
        }

        bool _skip;

        public override void OnShow(object arg)
        {
            _logo.canvasRenderer.SetAlpha(0f);
            _card.canvasRenderer.SetAlpha(0f);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return null;
            // 1) LR logosu: hafif buyume + parlama
            float t = 0f;
            while (t < 2.0f && !_skip)
            {
                t += Time.unscaledDeltaTime;
                float a = t < 0.6f ? t / 0.6f : (t > 1.6f ? 1f - (t - 1.6f) / 0.4f : 1f);
                _logo.canvasRenderer.SetAlpha(Mathf.Clamp01(a));
                _logo.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.03f, Mathf.Clamp01(t / 2f));
                yield return null;
            }
            _logo.canvasRenderer.SetAlpha(0f);
            if (t < 0.4f) AudioSynth.I.Play(Sfx.Whoosh, 0.5f);
            // 2) baslik karti
            t = 0f;
            bool skipped = _skip;
            _skip = false;
            while (t < 2.4f && !_skip && !skipped)
            {
                t += Time.unscaledDeltaTime;
                float a = t < 0.5f ? t / 0.5f : (t > 2.0f ? 1f - (t - 2.0f) / 0.4f : 1f);
                _card.canvasRenderer.SetAlpha(Mathf.Clamp01(a));
                yield return null;
            }
            _card.canvasRenderer.SetAlpha(0f);
            GameFlow.ReturnToGarage("garage", "first");
        }
    }

    public sealed class ScreenLoading : UIScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override bool ShowBack { get { return false; } }
        Image _fill;
        Text _pct, _status, _tip;
        float _shown, _target;
        float _tipT;
        int _tipI;
        static readonly string[] Tips = { "tip.1", "tip.2", "tip.3", "tip.4", "tip.5", "tip.6", "tip.7", "tip.8" };

        protected override void Build()
        {
            var bg = UI.Img(Root, "Bg", Anc.C, 0, 0, 1920, 1080, "Brand/loading_bg", false);
            UI.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1672f / 941f;
            var shade = UI.Box(Root, "Shade", Anc.C, 0, 0, 10, 10, Color.white);
            UI.Stretch(shade.rectTransform);
            shade.SetGradient(new Color(0, 0, 0, 0.15f), new Color(0, 0, 0, 0.85f));
            UI.Img(Root, "Logo", Anc.TC, 0, 70, 820, 410, "Brand/game_logo");
            UI.Img(Root, "BarFrame", Anc.BC, 0, 120, 1400, 88, "Brand/bar_frame", false);
            _fill = UI.Img(Root, "BarFill", Anc.BC, 0, 120, 1400, 88, "Brand/bar_fill", false);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.fillOrigin = 0;
            _pct = UI.Label(Root, "Pct", Anc.BC, 560, 212, 200, 50, UI.FBlack, 36, Color.white, TextAnchor.MiddleRight);
            _status = UI.Label(Root, "Status", Anc.BL, 260, 212, 900, 50, UI.FXB, 28, Pal.Grey);
            _tip = UI.Label(Root, "Tip", Anc.BC, 0, 40, 1500, 60, UI.FBold, 24, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter);
            var by = UI.Label(Root, "By", Anc.BR, 40, 30, 400, 40, UI.FBold, 20, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleRight);
            by.text = "by Lenstedreal";
        }

        public override void OnShow(object arg)
        {
            _shown = 0f; _target = 0f;
            UI.SetKey(_status, arg as string ?? "load.generic");
            _tipI = Random.Range(0, Tips.Length);
            UI.SetKey(_tip, Tips[_tipI]);
            _tipT = 0f;
            Apply();
        }

        public void SetProgress(float p) { _target = Mathf.Max(_target, Mathf.Clamp01(p)); }

        void Update()
        {
            if (!Visible) return;
            _shown = Mathf.MoveTowards(_shown, _target, Time.unscaledDeltaTime * 1.6f);
            Apply();
            _tipT += Time.unscaledDeltaTime;
            if (_tipT > 4f) { _tipT = 0f; _tipI = (_tipI + 1) % Tips.Length; UI.SetKey(_tip, Tips[_tipI]); }
        }

        void Apply()
        {
            if (_fill == null) return;
            // dolgu gorselinin dolu kismi 28..1573 px (1600 genislikte)
            _fill.fillAmount = (28f + _shown * 1545f) / 1600f;
            _pct.text = Loc.T("fmt.pct", Mathf.RoundToInt(_shown * 100f));
        }
    }
}
