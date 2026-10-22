using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ZoneClicker : MonoBehaviour
{
    public static ZoneClicker Instance { get; private set; }
    public ZoneData SelectedZone { get; private set; }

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

        if (SelectedZone != null)
        {
            var oldVisual = SelectedZone.GetComponent<ZoneVisual>();
            if (oldVisual != null) oldVisual.SetSelected(false);
        }

        SelectedZone = zone;

        if (zone != null)
        {
            var visual = zone.GetComponent<ZoneVisual>();
            if (visual != null) visual.SetSelected(true);
        }
    }
}
