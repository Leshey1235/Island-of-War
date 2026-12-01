using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace IslandOfWar.UI
{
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
}
