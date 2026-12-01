using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ZoneClicker : MonoBehaviour
{
    public static ZoneClicker Instance { get; private set; }
    public ZoneData SelectedZone { get; private set; }

    // зоны, у которых сейчас включена рамка выделения (для центра - все пять)
    private readonly List<ZoneData> highlighted = new List<ZoneData>();

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (Mouse.current == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            // клики по UI не трогают карту
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector2 mousePos = Mouse.current.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(mousePos);

            ZoneData zone = null;
            if (Physics.Raycast(ray, out RaycastHit hit))
                zone = hit.collider.GetComponentInParent<ZoneData>();

            // клик мимо зоны снимает выделение
            Select(zone);
        }
    }

    public void ClearSelection()
    {
        Select(null);
    }

    private void Select(ZoneData zone)
    {
        if (zone == SelectedZone) return;

        for (int i = 0; i < highlighted.Count; i++)
        {
            if (highlighted[i] == null) continue;
            var v = highlighted[i].GetComponent<ZoneVisual>();
            if (v != null) v.SetSelected(false);
        }
        highlighted.Clear();

        SelectedZone = zone;
        if (zone == null) return;

        // центр - это одна территория из пяти зон: выделяем её целиком
        if (zone.Type == ZoneType.Center && MapManager.Instance != null)
        {
            var zones = MapManager.Instance.zones;
            for (int i = 0; i < zones.Count; i++)
                if (zones[i] != null && zones[i].Type == ZoneType.Center) highlighted.Add(zones[i]);
        }
        else
        {
            highlighted.Add(zone);
        }

        for (int i = 0; i < highlighted.Count; i++)
        {
            var v = highlighted[i].GetComponent<ZoneVisual>();
            if (v != null) v.SetSelected(true);
        }
    }
}
