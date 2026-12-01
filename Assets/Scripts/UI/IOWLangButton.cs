using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace IslandOfWar.UI
{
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
}
