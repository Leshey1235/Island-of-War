using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace IslandOfWar.UI
{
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
}
