// LR / Istanbul Sokak Yarislari - Parmakla kaydirma: sekme, secim ve bahis tutari dugmesiz de degisir.
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LR.Game
{
    /// <summary>Ekranin her yerinden yatay kaydirma. Suruklenen dugme basilmis sayilmaz; kaydiricilar ve listeler kendi hareketini korur.</summary>
    public sealed class Swipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        Action<int> _go;
        Action<float> _move;       // tutar seridi: parmakla birlikte kayma miktari
        float _step;               // 0: birakinca tek adim; degilse her bu kadar yolda bir adim (1920 olcusu)
        Vector2 _from;
        float _acc, _last;
        bool _on;

        /// <summary>go: +1 sola kaydirma (sonraki), -1 saga kaydirma (onceki).</summary>
        public static Swipe On(RectTransform root, Action<int> go, float step = 0f, Action<float> move = null)
        {
            var bg = UI.Stretch(UI.Rect(root, "SwipeArea")).gameObject.AddComponent<Shape>();
            bg.SetFill(new Color(0f, 0f, 0f, 0.001f));
            bg.raycastTarget = true;
            bg.transform.SetAsFirstSibling();
            var s = root.gameObject.AddComponent<Swipe>();
            s._go = go; s._step = step; s._move = move;
            return s;
        }

        float Unit { get { return ((RectTransform)transform).rect.width / Mathf.Max(1f, Screen.width); } }

        public void OnBeginDrag(PointerEventData e) { _from = e.pressPosition; _last = e.pressPosition.x; _acc = 0f; _on = true; }

        public void OnDrag(PointerEventData e)
        {
            if (!_on || _step <= 0f) return;
            _acc += (e.position.x - _last) * Unit;
            _last = e.position.x;
            while (_acc <= -_step * 0.6f) { _acc += _step; _go(1); }
            while (_acc >= _step * 0.6f) { _acc -= _step; _go(-1); }
            if (_move != null) _move(_acc);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_on) return;
            _on = false;
            if (_step > 0f) { if (_move != null) _move(0f); return; }
            Vector2 d = (e.position - _from) * Unit;
            if (Mathf.Abs(d.x) > 130f && Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.4f) _go(d.x < 0f ? 1 : -1);
        }

        void OnDisable() { if (_on && _move != null) _move(0f); _on = false; }
    }

    /// <summary>3B sahnenin ustunde hizli cekme: yavas surukleme araci cevirir, hizli cekme sonrakine gecer.</summary>
    public sealed class Flick : MonoBehaviour
    {
        Action<int> _go;
        Vector2 _from;
        float _t;
        bool _on;

        public static void On(RectTransform root, Action<int> go) { root.gameObject.AddComponent<Flick>()._go = go; }

        void OnDisable() { _on = false; }

        void Update()
        {
            bool touch = Input.touchCount > 0;
            bool down = touch || Input.GetMouseButton(0);
            Vector2 pos = touch ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            if (down && !_on)
            {
                if (_t < 0f) return;       // arayuzun ustunde baslayan dokunus bitene kadar beklenir
                var es = EventSystem.current;
                bool ui = es != null && (es.IsPointerOverGameObject() || (touch && es.IsPointerOverGameObject(Input.GetTouch(0).fingerId)));
                if (ui || Input.touchCount > 1 || UIRoot.I.PopupOpen) { _t = -1f; return; }
                _on = true; _from = pos; _last = pos; _t = 0f;
            }
            else if (down) { _t += Time.unscaledDeltaTime; _last = pos; }
            else
            {
                if (_on)
                {
                    Vector2 d = (_last - _from) / Mathf.Max(1f, Screen.width);
                    if (_t < 0.32f && Mathf.Abs(d.x) > 0.11f && Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.8f) _go(d.x < 0f ? 1 : -1);
                }
                _on = false; _t = 0f;
            }
        }
        Vector2 _last;
    }
}
