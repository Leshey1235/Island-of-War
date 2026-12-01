using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace IslandOfWar.UI
{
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
