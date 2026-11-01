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

    /// <summary>Золотая рамка у поля ввода в фокусе.</summary>
    public class IOWInputStyle : MonoBehaviour
    {
        public TMP_InputField input;
        public Graphic[] lines;
        public Color normal, focus;
        public bool useFocus = true;

        void Awake()
        {
            if (input == null) input = GetComponent<TMP_InputField>();
            if (useFocus)
            {
                input.onSelect.AddListener(_ => Set(focus));
                input.onDeselect.AddListener(_ => Set(normal));
            }
            Set(normal);
        }

        void Set(Color c)
        {
            if (lines == null) return;
            for (int i = 0; i < lines.Length; i++)
                if (lines[i] != null) lines[i].color = c;
        }
    }

    /// <summary>Показывает/скрывает галочку чекбокса.</summary>
    public class IOWToggleVisual : MonoBehaviour
    {
        public Toggle toggle;
        public GameObject checkRoot;

        void Awake()
        {
            if (toggle == null) toggle = GetComponent<Toggle>();
            toggle.onValueChanged.AddListener(v => { if (checkRoot != null) checkRoot.SetActive(v); });
        }

        void OnEnable() { Refresh(); }

        public void Refresh()
        {
            if (toggle != null && checkRoot != null) checkRoot.SetActive(toggle.isOn);
        }
    }

    /// <summary>Мигание индикатора "Online" (pulse-amber из макета).</summary>
    public class IOWPulse : MonoBehaviour
    {
        Graphic _g;

        void Awake() { _g = GetComponent<Graphic>(); }

        void Update()
        {
            if (_g == null) return;
            var c = _g.color;
            c.a = Mathf.Lerp(0.5f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI));
            _g.color = c;
        }
    }

    /// <summary>Подставляет перевод по ключу (английской строке) и обновляет текст при смене языка.</summary>
    public class IOWLocalizedText : MonoBehaviour
    {
        public string key;
        public string suffix;
        TMP_Text label;

        void Awake() { label = GetComponent<TMP_Text>(); }

        void OnEnable()
        {
            Loc.Changed += Apply;
            Apply();
        }

        void OnDisable() { Loc.Changed -= Apply; }

        void Apply()
        {
            if (string.IsNullOrEmpty(key)) return;
            if (label == null) label = GetComponent<TMP_Text>();
            if (label != null) label.text = Loc.T(key) + suffix;
        }
    }

    /// <summary>Кнопка переключения языка EN / RU (текущий язык подсвечен золотым).</summary>
    public class IOWLangButton : MonoBehaviour
    {
        public TMP_Text label;

        void Awake()
        {
            Button b = GetComponent<Button>();
            if (b != null) b.onClick.AddListener(Loc.Toggle);
        }

        void OnEnable()
        {
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable() { Loc.Changed -= Refresh; }

        void Refresh()
        {
            if (label == null) return;
            label.text = Loc.IsRussian
                ? "EN / <color=#c8a84b>RU</color>"
                : "<color=#c8a84b>EN</color> / RU";
        }
    }

    /// <summary>Одна из двух кнопок выбора языка в настройках; активный язык подсвечен.</summary>
    public class IOWLangOption : MonoBehaviour
    {
        public bool russian;
        public TMP_Text label;
        public Graphic background;
        public Graphic[] lines;

        void Awake()
        {
            Button b = GetComponent<Button>();
            if (b != null) b.onClick.AddListener(() => Loc.SetRussian(russian));
        }

        void OnEnable()
        {
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable() { Loc.Changed -= Refresh; }

        void Refresh()
        {
            bool active = Loc.IsRussian == russian;
            Color gold = new Color(0.784f, 0.659f, 0.294f, 1f);
            Color line = new Color(0.118f, 0.165f, 0.22f, 1f);
            Color muted = new Color(0.42f, 0.478f, 0.553f, 1f);

            if (label != null) label.color = active ? gold : muted;
            if (background != null) background.color = active ? new Color(gold.r, gold.g, gold.b, 0.1f) : Color.clear;
            if (lines != null)
                for (int i = 0; i < lines.Length; i++)
                    if (lines[i] != null) lines[i].color = active ? gold : line;
        }
    }
}
