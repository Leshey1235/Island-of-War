using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace IslandOfWar.UI
{
    /// <summary>Наведение/нажатие/disabled для кнопок: меняет фон, рамку и цвет текста.</summary>
    [DisallowMultipleComponent]
    public class IOWHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Graphic background;
        public Color bgNormal, bgHover, bgPressed, bgDisabled;
        public Graphic[] lines;
        public Color lineNormal, lineHover, lineDisabled;
        public Graphic[] foreground;
        public Color fgNormal, fgHover, fgDisabled;

        Selectable _sel;
        bool _hover, _down;
        int _state = -1;

        public void Configure(Graphic bg, Color bgN, Color bgH, Color bgP, Color bgD,
            Graphic[] ln, Color lnN, Color lnH, Color lnD,
            Graphic[] fg, Color fgN, Color fgH, Color fgD)
        {
            background = bg; bgNormal = bgN; bgHover = bgH; bgPressed = bgP; bgDisabled = bgD;
            lines = ln; lineNormal = lnN; lineHover = lnH; lineDisabled = lnD;
            foreground = fg; fgNormal = fgN; fgHover = fgH; fgDisabled = fgD;
        }

        void Awake() { _sel = GetComponent<Selectable>(); }
        void OnEnable() { _hover = false; _down = false; Apply(true); }
        void Update() { Apply(false); }

        public void OnPointerEnter(PointerEventData e) { _hover = true; }
        public void OnPointerExit(PointerEventData e) { _hover = false; _down = false; }
        public void OnPointerDown(PointerEventData e) { _down = true; }
        public void OnPointerUp(PointerEventData e) { _down = false; }

        void Apply(bool force)
        {
            if (_sel == null) _sel = GetComponent<Selectable>();
            int s = (_sel != null && !_sel.interactable) ? 3 : _down ? 2 : _hover ? 1 : 0;
            if (!force && s == _state) return;
            _state = s;

            if (background != null)
                background.color = s == 3 ? bgDisabled : s == 2 ? bgPressed : s == 1 ? bgHover : bgNormal;
            Paint(lines, s == 3 ? lineDisabled : s >= 1 ? lineHover : lineNormal);
            Paint(foreground, s == 3 ? fgDisabled : s >= 1 ? fgHover : fgNormal);
        }

        static void Paint(Graphic[] g, Color c)
        {
            if (g == null) return;
            for (int i = 0; i < g.Length; i++)
                if (g[i] != null) g[i].color = c;
        }
    }
}
