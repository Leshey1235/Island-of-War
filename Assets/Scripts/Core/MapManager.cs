using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class MapManager : NetworkBehaviour
{
    public static MapManager Instance { get; private set; }

    [Header("Grid Setup (25 Zones)")]
    public List<ZoneData> zones = new List<ZoneData>();

    private void Awake()
    {
        Instance = this;
    }

    public ZoneData GetZone(int row, int col)
    {
        int index = row * 5 + col;
        if (index >= 0 && index < zones.Count)
            return zones[index];
        return null;
    }

    [Server]
    public void SetupMapResources(int seed)
    {
        Random.InitState(seed);

        foreach (var zone in zones)
        {
            if (zone == null) continue;

            // 1. СТАРТОВАЯ БАЗА: рандомим 15 мест между 3 внутренними слотами
            if (zone.Type == ZoneType.Base)
            {
                int cap1, cap2, cap3;
                do
                {
                    cap1 = Random.Range(3, 8); // 3..7
                    cap2 = Random.Range(3, 8); // 3..7
                    cap3 = 15 - cap1 - cap2;   // Остаток
                } 
                while (cap3 < 2 || cap3 > 8);

                List<int> caps = new List<int> { cap1, cap2, cap3 };
                ShuffleList(caps);

                zone.BaseWoodMax = caps[0];
                zone.BaseFoodMax = caps[1];
                zone.BaseIronMax = caps[2];
            }
            // 2. ОБЫЧНЫЕ ЗЕЛЕНЫЕ ЗОНЫ: строго по 8 мест
            else if (zone.Type == ZoneType.Resource)
            {
                zone.MaxWorkers = 8;
            }
            // 3. ЖЕЛТЫЙ ЦЕНТР: 15 для Еды, по 6 для Леса и Железа
            else if (zone.Type == ZoneType.Center)
            {
                switch (zone.Resource)
                {
                    case ResourceType.Food:
                        zone.MaxWorkers = 15;
                        break;
                    case ResourceType.Wood:
                    case ResourceType.Iron:
                        zone.MaxWorkers = 6;
                        break;
                    default:
                        zone.MaxWorkers = 6;
                        break;
                }
            }
        }
    }

    private void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int rnd = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[rnd];
            list[rnd] = temp;
        }
    }
}