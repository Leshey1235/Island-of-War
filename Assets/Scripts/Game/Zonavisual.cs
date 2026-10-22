using UnityEngine;

/// <summary>
/// Визуал зоны: цветное кольцо владельца и рамка выделения.
/// Кольцо/рамку создаёт Tools > Island of War > Build Island Map.
/// </summary>
[RequireComponent(typeof(ZoneData))]
public class ZoneVisual : MonoBehaviour
{
    public Renderer ownerMarker;
    public GameObject selectionRing;

    static readonly Color[] Palette = { Color.red, Color.blue, Color.green, Color.yellow };
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    ZoneData zone;
    MaterialPropertyBlock block;

    void Awake()
    {
        zone = GetComponent<ZoneData>();
        block = new MaterialPropertyBlock();
        if (selectionRing != null) selectionRing.SetActive(false);
    }

    void OnEnable()
    {
        ZoneData.OnAnyZoneUpdated += Refresh;
        GamePlayer.OnPlayersUpdated += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        ZoneData.OnAnyZoneUpdated -= Refresh;
        GamePlayer.OnPlayersUpdated -= Refresh;
    }

    public void Refresh()
    {
        if (zone == null) zone = GetComponent<ZoneData>();
        UpdateVisual(zone != null ? zone.OwnerPlayerIndex : -1);
    }

    /// <summary>Покрасить зону по владельцу (-1 = ничья).</summary>
    public void UpdateVisual(int ownerIndex)
    {
        if (ownerMarker == null) return;

        bool owned = ownerIndex >= 0;
        ownerMarker.gameObject.SetActive(owned);
        if (!owned) return;

        Color c = ownerIndex < Palette.Length ? Palette[ownerIndex] : Color.white;
        foreach (var p in GamePlayer.Players)
        {
            if (p != null && p.PlayerIndex == ownerIndex) { c = p.PlayerColor; break; }
        }

        if (block == null) block = new MaterialPropertyBlock();
        ownerMarker.GetPropertyBlock(block);
        block.SetColor(BaseColorId, c);
        block.SetColor(ColorId, c);
        ownerMarker.SetPropertyBlock(block);
    }

    public void SetSelected(bool selected)
    {
        if (selectionRing != null) selectionRing.SetActive(selected);
    }
}
