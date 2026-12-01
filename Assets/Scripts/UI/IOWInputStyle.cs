using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace IslandOfWar.UI
{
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
}
