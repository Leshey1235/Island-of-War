using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IslandOfWar.UI
{
    [System.Serializable]
    public struct PlayerInfo
    {
        public string name;
        public bool isHost;
        public bool isMe;
        public PlayerInfo(string name, bool isHost, bool isMe = false)
        { this.name = name; this.isHost = isHost; this.isMe = isMe; }
    }

    [System.Serializable]
    public struct MatchInfo
    {
        public string map;
        public bool win;
        public string duration;
        public string date;
        public MatchInfo(string map, bool win, string duration, string date)
        {
            this.map = map; this.win = win; this.duration = duration; this.date = date;
        }
    }

    public sealed class ModalParts
    {
        public Image overlay;
        public RectTransform box;
        public RectTransform body;
        public Button closeButton;
        public TextMeshProUGUI title;
        public TextMeshProUGUI subtitle;
    }

    public sealed class ButtonParts
    {
        public Button button;
        public Image background;
        public TextMeshProUGUI label;
    }

    public sealed class FieldParts
    {
        public RectTransform root;
        public TMP_InputField input;
    }

    public sealed class SliderParts
    {
        public Slider slider;
        public TextMeshProUGUI value;
    }

    /// <summary>
    /// Все размеры в API задаются в "CSS px" из макета Figma Make и умножаются на S,
    /// чтобы на Canvas 1920x1080 экран выглядел так же, как на скриншотах.
    /// </summary>
    public static class IOWUIKit
    {
        // ---------------------------------------------------------------- scale
        public const float S = 1.5f;
        public static float P(float css) { return css * S; }
        public static float R(float css) { return Mathf.Round(css * S); }

        // -------------------------------------------------------------- palette
        public static Color Hex(string hex, float a = 1f)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            c.a = a;
            return c;
        }

        public static Color A(this Color c, float a) { c.a = a; return c; }

        public static readonly Color cBg = Hex("#080a0d");
        public static readonly Color cCard = Hex("#0f1318");
        public static readonly Color cLine = Hex("#1e2a38");
        public static readonly Color cGold = Hex("#c8a84b");
        public static readonly Color cGoldHover = Hex("#d4b85e");
        public static readonly Color cGoldDown = Hex("#b89438");
        public static readonly Color cText = Hex("#e8eaed");
        public static readonly Color cMuted = Hex("#6b7a8d");
        public static readonly Color cDim = Hex("#2a3548");
        public static readonly Color cGreen = Hex("#4fc38a");
        public static readonly Color cRed = Hex("#e05555");
        public static readonly Color cOff = Hex("#1a2030");

        // ---------------------------------------------------------------- fonts
        public static TMP_FontAsset Display;   // Russo One
        public static TMP_FontAsset Mono;      // JetBrains Mono Regular
        public static TMP_FontAsset MonoBold;  // JetBrains Mono SemiBold/Bold (может быть null)

        static Sprite _circle;
        public static Sprite Circle
        {
            get
            {
                if (_circle == null) _circle = Resources.Load<Sprite>("IOW/circle");
                return _circle;
            }
        }

        // --------------------------------------------------------- basic objects
        public static RectTransform MakeRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static Image MakeImage(Transform parent, string name, Color color, bool raycast = false)
        {
            var rt = MakeRect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static TextMeshProUGUI MakeText(Transform parent, string name, string text, float css, Color color, TMP_FontAsset font = null)
        {
            var rt = MakeRect(parent, name);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var f = font != null ? font : Mono;
            if (f != null) t.font = f;
            t.text = text;
            t.fontSize = Mathf.Round(P(css)); // целые размеры шрифта = чётче
            t.color = color;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            if (Loc.Has(text)) Localize(t, text, "");
            return t;
        }

        /// <summary>Привязывает текст к ключу перевода (английская строка). suffix добавляется после перевода.</summary>
        public static IOWLocalizedText Localize(TextMeshProUGUI t, string key, string suffix)
        {
            IOWLocalizedText lt = t.GetComponent<IOWLocalizedText>();
            if (lt == null) lt = t.gameObject.AddComponent<IOWLocalizedText>();
            lt.key = key;
            lt.suffix = suffix;
            t.text = Loc.T(key) + suffix;
            return lt;
        }

        /// <summary>Текст, который задаёт код (счётчики, статусы): автоперевод по ключу отключаем.</summary>
        public static TextMeshProUGUI NoLoc(this TextMeshProUGUI t)
        {
            IOWLocalizedText lt = t.GetComponent<IOWLocalizedText>();
            if (lt != null)
            {
                if (Application.isPlaying) Object.Destroy(lt);
                else Object.DestroyImmediate(lt);
            }
            return t;
        }

        // fluent-настройки текста
        public static TextMeshProUGUI Track(this TextMeshProUGUI t, float em) { t.characterSpacing = em * 100f; return t; }
        public static TextMeshProUGUI Upper(this TextMeshProUGUI t) { t.fontStyle |= FontStyles.UpperCase; return t; }
        public static TextMeshProUGUI Align(this TextMeshProUGUI t, TextAlignmentOptions a) { t.alignment = a; return t; }
        public static TextMeshProUGUI Wrap(this TextMeshProUGUI t, float lineSpacing = 0f)
        {
            t.textWrappingMode = TextWrappingModes.Normal;
            t.lineSpacing = lineSpacing;
            return t;
        }
        public static TextMeshProUGUI Bold(this TextMeshProUGUI t)
        {
            if (t.font == Mono && MonoBold != null) t.font = MonoBold;
            else t.fontStyle |= FontStyles.Bold;
            return t;
        }

        // ---------------------------------------------------------- rect helpers
        /// <summary>Растянуть на родителя. Отступы в CSS px (left, top, right, bottom).</summary>
        public static void Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(P(l), P(b));
            rt.offsetMax = new Vector2(-P(r), -P(t));
        }

        public static void Center(RectTransform rt, float wCss, float hCss, float px = 0f, float py = 0f, float angle = 0f)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(P(wCss), P(hCss));
            rt.anchoredPosition = new Vector2(P(px), P(py));
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>Прижать полосу к верху или низу на всю ширину.</summary>
        public static void Dock(RectTransform rt, bool top, float hCss)
        {
            float y = top ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.sizeDelta = new Vector2(0f, R(hCss));
            rt.anchoredPosition = Vector2.zero;
        }

        static void Edge(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 sizePx)
        {
            rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot;
            rt.sizeDelta = sizePx; rt.anchoredPosition = Vector2.zero;
        }

        public static void IgnoreLayout(GameObject go)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
        }

        // -------------------------------------------------------------- layout
        public static RectOffset Pad(float l, float t, float r, float b)
        {
            return new RectOffset((int)R(l), (int)R(r), (int)R(t), (int)R(b));
        }
        public static RectOffset Pad(float all) { return Pad(all, all, all, all); }
        public static RectOffset PadXY(float x, float y) { return Pad(x, y, x, y); }

        public static VerticalLayoutGroup VBox(Component c, float spacing = 0f, RectOffset pad = null,
            TextAnchor align = TextAnchor.UpperLeft, bool expandW = true)
        {
            var v = c.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = R(spacing);
            v.padding = pad ?? new RectOffset();
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = expandW;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HBox(Component c, float spacing = 0f, RectOffset pad = null,
            TextAnchor align = TextAnchor.MiddleLeft, bool expandH = false)
        {
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = R(spacing);
            h.padding = pad ?? new RectOffset();
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = expandH;
            return h;
        }

        public static LayoutElement Sz(Component c, float w = -1f, float h = -1f, float flexW = -1f, float flexH = -1f)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0f) { le.minWidth = R(w); le.preferredWidth = R(w); }
            if (h >= 0f) { le.minHeight = R(h); le.preferredHeight = R(h); }
            if (flexW >= 0f) le.flexibleWidth = flexW;
            if (flexH >= 0f) le.flexibleHeight = flexH;
            return le;
        }

        public static RectTransform Spacer(Transform parent, float hCss)
        {
            var rt = MakeRect(parent, "Spacer");
            Sz(rt, h: hCss);
            return rt;
        }

        public static Image MakeDivider(Transform parent)
        {
            var d = MakeImage(parent, "Divider", cLine);
            Sz(d, h: 1f);
            return d;
        }

        // -------------------------------------------------------------- borders
        /// <summary>Рамка 1px внутри прямоугольника (как border-box в CSS). Возвращает 4 линии.</summary>
        public static Graphic[] AddBorder(RectTransform target, Color c, float css = 1f)
        {
            var holder = MakeRect(target, "Border");
            IgnoreLayout(holder.gameObject);
            Stretch(holder);
            float t = Mathf.Max(1f, Mathf.Round(css * S));

            var top = MakeImage(holder, "Top", c);
            Edge(top.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, t));
            var bottom = MakeImage(holder, "Bottom", c);
            Edge(bottom.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, t));
            var left = MakeImage(holder, "Left", c);
            Edge(left.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(t, 0));
            var right = MakeImage(holder, "Right", c);
            Edge(right.rectTransform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(t, 0));
            return new Graphic[] { top, bottom, left, right };
        }

        public static Image Bar(Transform parent, string name, float lenCss, float thickCss, float angle, Color c,
            float px = 0f, float py = 0f)
        {
            var img = MakeImage(parent, name, c);
            Center(img.rectTransform, lenCss, thickCss, px, py, angle);
            return img;
        }

        public static void MakeCorner(RectTransform box, bool topLeft)
        {
            var h = MakeImage(box, topLeft ? "CornerTL_H" : "CornerBR_H", cGold);
            var v = MakeImage(box, topLeft ? "CornerTL_V" : "CornerBR_V", cGold);
            IgnoreLayout(h.gameObject);
            IgnoreLayout(v.gameObject);
            Vector2 a = topLeft ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
            h.rectTransform.anchorMin = h.rectTransform.anchorMax = h.rectTransform.pivot = a;
            v.rectTransform.anchorMin = v.rectTransform.anchorMax = v.rectTransform.pivot = a;
            h.rectTransform.sizeDelta = new Vector2(R(12), R(2));
            v.rectTransform.sizeDelta = new Vector2(R(2), R(12));
            Vector2 pos = topLeft ? new Vector2(-1f, 1f) : new Vector2(1f, -1f);
            h.rectTransform.anchoredPosition = pos;
            v.rectTransform.anchoredPosition = pos;
        }

        static Button NoNav(Button b)
        {
            b.transition = Selectable.Transition.None;
            var n = new Navigation();
            n.mode = Navigation.Mode.None;
            b.navigation = n;
            return b;
        }

        // --------------------------------------------------------- decorations
        public static Image MakeDot(Transform parent, string name, float sizeCss, Color c)
        {
            var img = MakeImage(parent, name, c);
            img.sprite = Circle;
            Sz(img, sizeCss, sizeCss);
            return img;
        }

        /// <summary>Символ ◈ из макета (в шрифте его нет), рисуется тремя квадратами.</summary>
        public static RectTransform MakeDiamond(Transform parent, Color c)
        {
            var holder = MakeRect(parent, "Diamond");
            Sz(holder, 10f, 10f);
            var outer = MakeImage(holder, "Outer", c);
            Center(outer.rectTransform, 6f, 6f, 0f, 0f, 45f);
            var inner = MakeImage(holder, "Inner", cBg);
            Center(inner.rectTransform, 3.6f, 3.6f, 0f, 0f, 45f);
            var dot = MakeImage(holder, "Dot", c);
            Center(dot.rectTransform, 1.6f, 1.6f, 0f, 0f, 45f);
            return holder;
        }

        public static RectTransform MakeDiamondRow(Transform parent, string name, string text, float css, Color color,
            float trackEm, TextAnchor align)
        {
            var row = MakeRect(parent, name);
            HBox(row, 10f, null, align);
            MakeDiamond(row, color);
            MakeText(row, "Text", text, css, color).Track(trackEm).Upper();
            MakeDiamond(row, color);
            return row;
        }

        public static TextMeshProUGUI SectionLabel(Transform parent, string text)
        {
            return MakeText(parent, "Section_" + text, text, 10f, cGold.A(0.7f)).Track(0.4f).Upper();
        }

        public static RectTransform MakeBadge(Transform parent, string text, Color fg, Color borderColor, Color fill,
            float sizeCss = 10f, float padX = 8f, float padY = 2f, float trackEm = 0.1f)
        {
            var bg = MakeImage(parent, "Badge_" + text, fill);
            HBox(bg, 0f, PadXY(padX, padY), TextAnchor.MiddleCenter);
            AddBorder(bg.rectTransform, borderColor);
            MakeText(bg.transform, "Label", text, sizeCss, fg).Track(trackEm);
            return bg.rectTransform;
        }

        public static string StatText(string value, string unit, Color c)
        {
            if (string.IsNullOrEmpty(unit)) return value;
            unit = Loc.T(unit);
            return value + " <size=" + Mathf.RoundToInt(P(12f)) + "><color=#" +
                   ColorUtility.ToHtmlStringRGBA(c.A(0.6f)) + ">" + unit + "</color></size>";
        }

        // -------------------------------------------------------------- buttons
        public static ButtonParts MakePrimaryButton(Transform parent, string name, string label)
        {
            var bg = MakeImage(parent, name, cGold, true);
            Sz(bg, h: 45f);
            var lines = AddBorder(bg.rectTransform, cGold);
            var t = MakeText(bg.transform, "Label", label, 14f, cBg).Bold().Track(0.1f).Upper()
                .Align(TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
            var b = NoNav(bg.gameObject.AddComponent<Button>());
            b.targetGraphic = bg;
            var h = bg.gameObject.AddComponent<IOWHover>();
            h.Configure(bg, cGold, cGoldHover, cGoldDown, cOff,
                lines, cGold, cGoldHover, cLine,
                new Graphic[] { t }, cBg, cBg, cDim);
            return new ButtonParts { button = b, background = bg, label = t };
        }

        public static ButtonParts MakeSecondaryButton(Transform parent, string name, string label,
            float sizeCss = 12f, float padX = 12f, float padY = 6f)
        {
            var bg = MakeImage(parent, name, Color.clear, true);
            HBox(bg, 0f, PadXY(padX, padY), TextAnchor.MiddleCenter);
            var lines = AddBorder(bg.rectTransform, cLine);
            var t = MakeText(bg.transform, "Label", label, sizeCss, cMuted).Track(0.1f).Upper();
            var b = NoNav(bg.gameObject.AddComponent<Button>());
            b.targetGraphic = bg;
            var h = bg.gameObject.AddComponent<IOWHover>();
            h.Configure(bg, Color.clear, Color.clear, Color.clear, Color.clear,
                lines, cLine, cGold, cLine,
                new Graphic[] { t }, cMuted, cGold, cMuted);
            return new ButtonParts { button = b, background = bg, label = t };
        }

        /// <summary>Выбор языка: две кнопки English / Русский (для окна настроек).</summary>
        public static void MakeLangSelector(Transform parent)
        {
            var row = MakeRect(parent, "LanguageRow");
            HBox(row, 8f, null, TextAnchor.MiddleLeft, true);
            MakeLangOption(row, "English", false);
            MakeLangOption(row, "Русский", true);
        }

        static void MakeLangOption(Transform parent, string text, bool russian)
        {
            var bg = MakeImage(parent, "Lang_" + (russian ? "RU" : "EN"), Color.clear, true);
            Sz(bg, w: 0f, h: 40f, flexW: 1f);
            var lines = AddBorder(bg.rectTransform, cLine);
            var t = MakeText(bg.transform, "Label", text, 13f, cMuted).Track(0.1f).Align(TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
            var b = NoNav(bg.gameObject.AddComponent<Button>());
            b.targetGraphic = bg;
            var o = bg.gameObject.AddComponent<IOWLangOption>();
            o.russian = russian;
            o.label = t;
            o.background = bg;
            o.lines = lines;
        }

        /// <summary>Кнопка переключения языка EN / RU.</summary>
        public static Button MakeLangButton(Transform parent, float wCss, float hCss)
        {
            var bg = MakeImage(parent, "LanguageButton", Color.clear, true);
            Sz(bg, wCss, hCss);
            var lines = AddBorder(bg.rectTransform, cLine);
            var t = MakeText(bg.transform, "Label", "EN / RU", 11f, cMuted).Track(0.1f).Align(TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
            var b = NoNav(bg.gameObject.AddComponent<Button>());
            b.targetGraphic = bg;
            var h = bg.gameObject.AddComponent<IOWHover>();
            h.Configure(bg, Color.clear, Color.clear, Color.clear, Color.clear,
                lines, cLine, cGold, cLine,
                new Graphic[] { t }, cMuted, cMuted, cMuted);
            var lb = bg.gameObject.AddComponent<IOWLangButton>();
            lb.label = t;
            return b;
        }

        public static Button MakeCloseButton(Transform parent)
        {
            var bg = MakeImage(parent, "CloseButton", Color.clear, true);
            Sz(bg, 32f, 32f);
            var lines = AddBorder(bg.rectTransform, cLine);
            var x1 = Bar(bg.transform, "X1", 13f, 1.5f, 45f, cMuted);
            var x2 = Bar(bg.transform, "X2", 13f, 1.5f, -45f, cMuted);
            var b = NoNav(bg.gameObject.AddComponent<Button>());
            b.targetGraphic = bg;
            var h = bg.gameObject.AddComponent<IOWHover>();
            h.Configure(bg, Color.clear, Color.clear, Color.clear, Color.clear,
                lines, cLine, cGold, cLine,
                new Graphic[] { x1, x2 }, cMuted, cGold, cMuted);
            return b;
        }

        public static ButtonParts MakeMenuButton(Transform parent, string name, string label, bool accent)
        {
            var bg = MakeImage(parent, name, accent ? cGold.A(0.05f) : Color.clear, true);
            Sz(bg, h: 54f);
            var lines = AddBorder(bg.rectTransform, accent ? cGold : cLine);
            var t = MakeText(bg.transform, "Label", label, 14f, accent ? cGold : cMuted).Track(0.1f).Upper()
                .Align(TextAlignmentOptions.Left);
            Stretch(t.rectTransform, 20f, 0f, 20f, 0f);
            var b = NoNav(bg.gameObject.AddComponent<Button>());
            b.targetGraphic = bg;
            var h = bg.gameObject.AddComponent<IOWHover>();
            if (accent)
                h.Configure(bg, cGold.A(0.05f), cGold, cGoldDown, cGold.A(0.05f),
                    lines, cGold, cGold, cGold,
                    new Graphic[] { t }, cGold, cBg, cGold);
            else
                h.Configure(bg, Color.clear, Color.clear, Color.clear, Color.clear,
                    lines, cLine, cGold.A(0.5f), cLine,
                    new Graphic[] { t }, cMuted, cText, cMuted);
            return new ButtonParts { button = b, background = bg, label = t };
        }

        public static Button MakeOperationCard(Transform parent, string name, string tag, string title, string desc)
        {
            var bg = MakeImage(parent, name, cBg, true);
            var lines = AddBorder(bg.rectTransform, cLine);
            VBox(bg, 4f, Pad(24f), TextAnchor.UpperLeft);
            MakeText(bg.transform, "Tag", tag, 10f, cGold.A(0.6f)).Track(0.4f).Upper();
            var ti = MakeText(bg.transform, "Title", title, 18f, Color.white, Display).Track(0.1f).Upper();
            MakeText(bg.transform, "Description", desc, 12f, cMuted).Track(0.025f);
            var b = NoNav(bg.gameObject.AddComponent<Button>());
            b.targetGraphic = bg;
            var h = bg.gameObject.AddComponent<IOWHover>();
            h.Configure(bg, cBg, cGold.A(0.05f), cGold.A(0.08f), cBg,
                lines, cLine, cGold, cLine,
                new Graphic[] { ti }, Color.white, cGold, Color.white);
            return b;
        }

        // ---------------------------------------------------------------- modal
        public static ModalParts MakeModal(Transform parent, string panelName, string title, string subtitle,
            float widthCss, float bodySpacingCss = 0f)
        {
            var m = new ModalParts();

            // затемнение на весь экран (bg-black/70) - клик по нему закрывает окно
            var overlay = MakeImage(parent, panelName, Color.black.A(0.7f), true);
            Stretch(overlay.rectTransform);
            NoNav(overlay.gameObject.AddComponent<Button>());
            m.overlay = overlay;

            // само окно
            var box = MakeImage(overlay.transform, "Modal", cCard, true);
            var brt = box.rectTransform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(R(widthCss), 0f);
            brt.anchoredPosition = Vector2.zero;
            NoNav(box.gameObject.AddComponent<Button>()); // гасит клики, чтобы не закрывать окно кликом внутри
            VBox(box);
            var fit = box.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            m.box = brt;

            // шапка
            var header = MakeRect(box.transform, "Header");
            HBox(header, 0f, Pad(20f), TextAnchor.UpperLeft);
            var titles = MakeRect(header, "Titles");
            VBox(titles, 2f);
            Sz(titles, flexW: 1f);
            m.title = MakeText(titles, "Title", title, 18f, cGold, Display).Track(0.1f).Upper();
            m.subtitle = MakeText(titles, "Subtitle", subtitle, 12f, cMuted).Track(0.05f);
            m.closeButton = MakeCloseButton(header);

            MakeDivider(box.transform);

            // тело
            var body = MakeRect(box.transform, "Body");
            VBox(body, bodySpacingCss, Pad(20f));
            m.body = body;

            // рамка и золотые уголки поверх всего
            AddBorder(brt, cLine);
            MakeCorner(brt, true);
            MakeCorner(brt, false);
            return m;
        }

        // ---------------------------------------------------------------- input
        public static FieldParts MakeInput(Transform parent, string name, string label, string value,
            string placeholder, bool required = false, bool readOnly = false,
            TMP_InputField.ContentType type = TMP_InputField.ContentType.Standard, int maxChars = 0)
        {
            var root = MakeRect(parent, name);
            VBox(root, 6f);
            if (!string.IsNullOrEmpty(label))
            {
                TextMeshProUGUI lbl = MakeText(root, "Label", label, 12f, cMuted).Track(0.1f).Upper();
                if (required)
                {
                    if (lbl.GetComponent<IOWLocalizedText>() != null) Localize(lbl, label, " <color=#c8a84b>*</color>");
                    else lbl.text = label + " <color=#c8a84b>*</color>";
                }
            }

            var box = MakeImage(root, "Input", cBg, true);
            Sz(box, h: 40f);
            var lines = AddBorder(box.rectTransform, cLine);

            var area = MakeRect(box.transform, "Text Area");
            Stretch(area, 12f, 0f, 12f, 0f);
            area.gameObject.AddComponent<RectMask2D>();

            var ph = MakeText(area, "Placeholder", placeholder, 14f, cDim).Align(TextAlignmentOptions.Left);
            Stretch(ph.rectTransform);
            var tx = MakeText(area, "Text", value, 14f, readOnly ? cMuted : cText).Align(TextAlignmentOptions.Left);
            Stretch(tx.rectTransform);

            var input = box.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = box;
            input.transition = Selectable.Transition.None;
            input.textViewport = area;
            input.textComponent = tx;
            input.placeholder = ph;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = type;
            input.richText = false;
            if (maxChars > 0) input.characterLimit = maxChars;
            input.customCaretColor = true;
            input.caretColor = cGold;
            input.caretWidth = 2;
            input.selectionColor = cGold.A(0.35f);
            input.text = value;
            input.readOnly = readOnly;

            var style = box.gameObject.AddComponent<IOWInputStyle>();
            style.input = input;
            style.lines = lines;
            style.normal = cLine;
            style.focus = cGold;
            style.useFocus = !readOnly;

            return new FieldParts { root = root, input = input };
        }

        // --------------------------------------------------------------- slider
        public static SliderParts MakeSlider(Transform parent, string name, string label, int value)
        {
            var root = MakeRect(parent, name);
            VBox(root, 8f);

            var head = MakeRect(root, "Head");
            HBox(head, 0f, null, TextAnchor.MiddleLeft);
            var lbl = MakeText(head, "Label", label, 12f, cMuted).Track(0.1f).Upper();
            Sz(lbl, flexW: 1f);
            var val = MakeText(head, "Value", value + "%", 12f, cGold).Align(TextAlignmentOptions.Right);

            var srt = MakeRect(root, "Slider");
            Sz(srt, h: 16f);
            var hit = srt.gameObject.AddComponent<Image>(); // невидимая зона клика
            hit.color = Color.clear;

            var track = MakeImage(srt, "Track", cLine);
            var trt = track.rectTransform;
            trt.anchorMin = new Vector2(0f, 0.5f);
            trt.anchorMax = new Vector2(1f, 0.5f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = new Vector2(0f, R(4f));
            trt.anchoredPosition = Vector2.zero;

            var area = MakeRect(srt, "Handle Slide Area");
            Stretch(area, 8f, 0f, 8f, 0f);
            var handle = MakeImage(area, "Handle", cGold, true);
            var hrt = handle.rectTransform;
            hrt.anchorMin = new Vector2(0f, 0f);
            hrt.anchorMax = new Vector2(0f, 1f);
            hrt.pivot = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = new Vector2(R(16f), 0f);
            AddBorder(hrt, cBg, 2f);

            var s = srt.gameObject.AddComponent<Slider>();
            s.transition = Selectable.Transition.None;
            s.targetGraphic = handle;
            s.handleRect = hrt;
            s.fillRect = null;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 100f;
            s.wholeNumbers = true;
            s.value = value;

            return new SliderParts { slider = s, value = val };
        }

        // --------------------------------------------------------------- toggle
        public static Toggle MakeToggle(Transform parent, string name, bool on)
        {
            var box = MakeImage(parent, name, cCard, true);
            Sz(box, 18f, 18f);
            AddBorder(box.rectTransform, cLine, 2f);

            var check = MakeRect(box.transform, "Check");
            Stretch(check);
            var fill = MakeImage(check, "Fill", cGold);
            Stretch(fill.rectTransform);
            Bar(check, "Tick1", 5f, 2f, -45f, cBg, -2.25f, -1.25f);
            Bar(check, "Tick2", 8f, 2f, 45f, cBg, 2.25f, -0.25f);

            var t = box.gameObject.AddComponent<Toggle>();
            t.transition = Selectable.Transition.None;
            t.targetGraphic = box;
            t.isOn = on;

            var vis = box.gameObject.AddComponent<IOWToggleVisual>();
            vis.toggle = t;
            vis.checkRoot = check.gameObject;
            check.gameObject.SetActive(on);
            return t;
        }

        // ------------------------------------------------------------- dropdown
        public static TMP_Dropdown MakeDropdown(Transform parent, string name, string[] options)
        {
            var bg = MakeImage(parent, name, cBg, true);
            Sz(bg, h: 40f);
            AddBorder(bg.rectTransform, cLine);

            var caption = MakeText(bg.transform, "Label", "", 14f, cText).Align(TextAlignmentOptions.Left);
            Stretch(caption.rectTransform, 12f, 0f, 32f, 0f);

            var chev = MakeRect(bg.transform, "Chevron");
            chev.anchorMin = chev.anchorMax = chev.pivot = new Vector2(1f, 0.5f);
            chev.sizeDelta = new Vector2(R(12f), R(8f));
            chev.anchoredPosition = new Vector2(-R(12f), 0f);
            Bar(chev, "L", 7.5f, 1.5f, -45f, cGold, -2.6f, 0f);
            Bar(chev, "R", 7.5f, 1.5f, 45f, cGold, 2.6f, 0f);

            // --- шаблон выпадающего списка ---
            var tpl = MakeRect(bg.transform, "Template");
            var tplImg = tpl.gameObject.AddComponent<Image>();
            tplImg.color = cCard;
            tpl.anchorMin = new Vector2(0f, 0f);
            tpl.anchorMax = new Vector2(1f, 0f);
            tpl.pivot = new Vector2(0.5f, 1f);
            tpl.anchoredPosition = new Vector2(0f, -R(2f));
            tpl.sizeDelta = new Vector2(0f, R(170f));

            var vp = MakeRect(tpl, "Viewport");
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();

            var content = MakeRect(vp, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, R(36f));

            var item = MakeRect(content, "Item");
            item.anchorMin = new Vector2(0f, 0.5f);
            item.anchorMax = new Vector2(1f, 0.5f);
            item.sizeDelta = new Vector2(0f, R(36f));

            var itemBg = MakeImage(item, "Item Background", Color.white, true);
            Stretch(itemBg.rectTransform);
            var itemCheck = MakeImage(item, "Item Checkmark", cGold);
            var crt = itemCheck.rectTransform;
            crt.anchorMin = new Vector2(0f, 0f);
            crt.anchorMax = new Vector2(0f, 1f);
            crt.pivot = new Vector2(0f, 0.5f);
            crt.sizeDelta = new Vector2(R(2f), 0f);
            crt.anchoredPosition = Vector2.zero;
            var itemLabel = MakeText(item, "Item Label", "Option", 14f, cText).Align(TextAlignmentOptions.Left);
            Stretch(itemLabel.rectTransform, 12f, 0f, 12f, 0f);

            var tg = item.gameObject.AddComponent<Toggle>();
            tg.targetGraphic = itemBg;
            tg.graphic = itemCheck;
            tg.isOn = false;
            var cb = tg.colors;
            cb.normalColor = cCard;
            cb.highlightedColor = cOff;
            cb.pressedColor = cLine;
            cb.selectedColor = cCard;
            cb.disabledColor = cCard;
            cb.fadeDuration = 0.05f;
            tg.colors = cb;

            var sr = tpl.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30f;
            sr.viewport = vp;
            sr.content = content;

            AddBorder(tpl, cLine);

            var dd = bg.gameObject.AddComponent<TMP_Dropdown>();
            dd.targetGraphic = bg;
            dd.transition = Selectable.Transition.None;
            dd.template = tpl;
            dd.captionText = caption;
            dd.itemText = itemLabel;
            var list = new List<TMP_Dropdown.OptionData>();
            for (int i = 0; i < options.Length; i++) list.Add(new TMP_Dropdown.OptionData(options[i]));
            dd.options = list;
            dd.value = 0;
            dd.RefreshShownValue();
            tpl.gameObject.SetActive(false);
            return dd;
        }

        // ---------------------------------------------------------- stat / rules
        public static TextMeshProUGUI MakeStatCard(Transform parent, string name, string label)
        {
            var card = MakeImage(parent, name, cBg);
            VBox(card, 8f, Pad(16f));
            Sz(card, w: 0f, flexW: 1f);
            MakeText(card.transform, "Label", label, 10f, cMuted).Track(0.1f).Upper();
            var v = MakeText(card.transform, "Value", "", 30f, cGold, Display);
            AddBorder(card.rectTransform, cLine);
            return v;
        }

        public static void MakeRuleItem(Transform parent, string title, string body)
        {
            var row = MakeRect(parent, "Rule_" + title);
            HBox(row, 0f, null, TextAnchor.UpperLeft, true);
            var bar = MakeImage(row, "Bar", cGold.A(0.4f));
            Sz(bar, w: 2f);
            var col = MakeRect(row, "Text");
            VBox(col, 2f, Pad(12f, 0f, 0f, 0f));
            Sz(col, w: 0f, flexW: 1f);
            MakeText(col, "Title", title, 12f, cGold).Track(0.1f).Upper();
            MakeText(col, "Body", body, 12f, cMuted).Wrap(20f);
        }

        // ----------------------------------------------------------- dynamic lists
        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var go = t.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    go.SetActive(false);
                    Object.Destroy(go);
                }
                else Object.DestroyImmediate(go);
            }
        }

        public static void FillPlayers(Transform list, IList<PlayerInfo> players, int minRows = 4)
        {
            ClearChildren(list);
            int n = 0;
            for (int i = 0; i < players.Count; i++)
            {
                if (n > 0) MakeDivider(list);
                MakePlayerRow(list, i + 1, players[i]);
                n++;
            }
            for (int i = players.Count; i < minRows; i++)
            {
                if (n > 0) MakeDivider(list);
                MakeEmptyRow(list, i + 1);
                n++;
            }
        }

        static void MakePlayerRow(Transform list, int index, PlayerInfo p)
        {
            bool isMe = p.isMe;
            var row = MakeImage(list, "Player_" + index, isMe ? cGold.A(0.05f) : Color.clear);
            HBox(row, 0f, PadXY(12f, 12f), TextAnchor.MiddleLeft);
            Sz(row, h: 45f);

            var left = MakeRect(row.transform, "Left");
            HBox(left, 12f, null, TextAnchor.MiddleLeft);
            Sz(left, flexW: 1f);

            var idx = MakeText(left, "Index", index.ToString("00"), 12f, cDim).Align(TextAlignmentOptions.Right);
            Sz(idx, w: 20f);
            MakeDot(left, "Dot", 8f, index == 1 ? cGreen : cGold.A(0.6f));

            string label = p.name;
            if (isMe)
                label += " <size=" + Mathf.RoundToInt(P(12f)) + "><color=#" +
                         ColorUtility.ToHtmlStringRGB(cMuted) + ">" + Loc.T("(you)") + "</color></size>";
            MakeText(left, "Name", label, 14f, isMe ? cGold : cText);

            if (p.isHost) MakeBadge(row.transform, "HOST", cGold, cGold.A(0.4f), cGold.A(0.1f));
            else MakeBadge(row.transform, "PLAYER", cMuted, cLine, Color.clear);
        }

        static void MakeEmptyRow(Transform list, int index)
        {
            var row = MakeRect(list, "Empty_" + index);
            var cg = row.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0.25f;
            cg.blocksRaycasts = false;
            HBox(row, 12f, PadXY(12f, 12f), TextAnchor.MiddleLeft);
            Sz(row, h: 45f);
            var idx = MakeText(row, "Index", index.ToString("00"), 12f, cDim).Align(TextAlignmentOptions.Right);
            Sz(idx, w: 20f);
            MakeDot(row, "Dot", 8f, cLine);
            MakeText(row, "Text", "— Awaiting...", 12f, cDim);
        }

        public static void FillMatches(Transform list, IList<MatchInfo> matches)
        {
            ClearChildren(list);
            for (int i = 0; i < matches.Count; i++)
            {
                if (i > 0) MakeDivider(list);
                var m = matches[i];
                var row = MakeRect(list, "Match_" + i);
                HBox(row, 0f, PadXY(12f, 10f), TextAnchor.MiddleLeft);
                Sz(row, h: 42f);

                var left = MakeRect(row, "Left");
                HBox(left, 12f, null, TextAnchor.MiddleLeft);
                Sz(left, flexW: 1f);
                Color c = m.win ? cGreen : cRed;
                MakeBadge(left, m.win ? "WIN" : "LOSS", c, c.A(0.4f), c.A(0.1f), 10f, 6f, 2f, 0.05f);
                MakeText(left, "Map", (m.map != null && m.map.StartsWith("Island ")) ? Loc.T("Island") + m.map.Substring(6) : m.map, 12f, cText);

                var right = MakeRect(row, "Right");
                HBox(right, 12f, null, TextAnchor.MiddleLeft);
                MakeText(right, "Duration", m.duration, 12f, cMuted);
                MakeText(right, "Date", m.date, 12f, cDim);
            }
        }
    }
}
