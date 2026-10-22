using System;
using Mirror;
using UnityEngine;

public enum ZoneType
{
    Base,       // Коричневая (Стартовая база с 3 внутренними слотами)
    Resource,   // Зеленая (Обычная зона)
    Tactical,   // Серая (Тактическая)
    Center      // Желтая (Главный центр)
}

public enum ResourceType
{
    None,
    Wood,
    Food,
    Iron
}

public class ZoneData : NetworkBehaviour
{
    [Header("Zone Configuration")]
    [SyncVar] public ZoneType Type = ZoneType.Tactical;
    [SyncVar] public ResourceType Resource = ResourceType.None;

    [Header("Standard / Center Zone Capacity")]
    [SyncVar(hook = nameof(OnZoneStateChanged))] public int MaxWorkers = 0;
    [SyncVar(hook = nameof(OnZoneStateChanged))] public int CurrentWorkers = 0;

    [Header("Base Internal Slots (Only for Base Zone)")]
    [SyncVar(hook = nameof(OnZoneStateChanged))] public int BaseWoodMax = 0;
    [SyncVar(hook = nameof(OnZoneStateChanged))] public int BaseFoodMax = 0;
    [SyncVar(hook = nameof(OnZoneStateChanged))] public int BaseIronMax = 0;

    [SyncVar(hook = nameof(OnZoneStateChanged))] public int BaseWoodWorkers = 0;
    [SyncVar(hook = nameof(OnZoneStateChanged))] public int BaseFoodWorkers = 0;
    [SyncVar(hook = nameof(OnZoneStateChanged))] public int BaseIronWorkers = 0;

    [Header("Ownership & Army")]
    [SyncVar(hook = nameof(OnZoneStateChanged))] public int OwnerPlayerIndex = -1;
    [SyncVar(hook = nameof(OnZoneStateChanged))] public int CurrentWarriors = 0;

    public static event Action OnAnyZoneUpdated;

    private void OnZoneStateChanged(int oldVal, int newVal)
    {
        OnAnyZoneUpdated?.Invoke();
    }
}