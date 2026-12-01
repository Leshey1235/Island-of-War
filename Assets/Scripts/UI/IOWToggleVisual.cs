using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace IslandOfWar.UI
{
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
}
