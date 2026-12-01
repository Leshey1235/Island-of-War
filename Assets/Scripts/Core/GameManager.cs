using System.Collections;
using Mirror;
using UnityEngine;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Cycle Settings")]
    [SerializeField] private float tickInterval = 15f;

    [Header("Resource Yield Multipliers")]
    [SerializeField] private int foodYieldPerWorker = 3; 
    [SerializeField] private int woodYieldPerWorker = 1;
    [SerializeField] private int ironYieldPerWorker = 1;

    [SyncVar] public int MapSeed;
    [SyncVar] public float TimeToNextTick;
    [SyncVar] public int TickCount;   // номер текущего тика: приказы и экономика привязаны к нему

    private Coroutine gameLoopCoroutine;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        MapSeed = Random.Range(1000, 99999);

        if (MapManager.Instance != null)
        {
            MapManager.Instance.SetupMapResources(MapSeed);
        }

        gameLoopCoroutine = StartCoroutine(ServerGameLoop());
    }

    [Server]
    public void RegisterPlayerOnServer(GamePlayer player)
    {
        int index = GamePlayer.Players.IndexOf(player);
        if (index < 0 || index >= 4) return;

        player.InitPlayer($"Player {index + 1}", index, GetPlayerColor(index));

        int[][] baseCoords = new int[][]
        {
            new int[] { 0, 0 },
            new int[] { 0, 4 },
            new int[] { 4, 0 },
            new int[] { 4, 4 }
        };

        if (MapManager.Instance != null && index < baseCoords.Length)
        {
            ZoneData baseZone = MapManager.Instance.GetZone(baseCoords[index][0], baseCoords[index][1]);

            if (baseZone != null)
            {
                baseZone.OwnerPlayerIndex = player.PlayerIndex;

                baseZone.BaseFoodWorkers = Mathf.Min(player.TotalWorkers, baseZone.BaseFoodMax);
                int remaining = player.TotalWorkers - baseZone.BaseFoodWorkers;
                if (remaining > 0)
                {
                    baseZone.BaseWoodWorkers = Mathf.Min(remaining, baseZone.BaseWoodMax);
                }
            }

            player.RecalcIdle();
        }
    }

    private Color GetPlayerColor(int index)
    {
        switch (index)
        {
            case 0: return Color.red;
            case 1: return Color.blue;
            case 2: return Color.green;
            case 3: return Color.yellow;
            default: return Color.white;
        }
    }

    [Server]
    private IEnumerator ServerGameLoop()
    {
        while (true)
        {
            TimeToNextTick = tickInterval;

            while (TimeToNextTick > 0)
            {
                yield return new WaitForSeconds(1f);
                TimeToNextTick -= 1f;
            }

            // всё происходит строго на тике: сначала прибытие рабочих/воинов, обучение, затем добыча и голод
            TickCount++;
            ProcessPlayerOrders();
            ProcessResourceHarvesting();
            ProcessHungerAndStarvation();
        }
    }

    // завершение переездов рабочих, обучения воинов и переездов армии (приказы выполняются на ближайшем тике)
    [Server]
    private void ProcessPlayerOrders()
    {
        // порядок игроков смещается каждый тик, чтобы никто не получал постоянное преимущество в боях
        int n = GamePlayer.Players.Count;
        for (int k = 0; k < n; k++)
        {
            GamePlayer player = GamePlayer.Players[(k + TickCount) % n];
            if (player != null && !player.IsDefeated)
            {
                player.ProcessOrders(TickCount);
            }
        }
    }

    [Server]
    private void ProcessResourceHarvesting()
    {
        if (MapManager.Instance == null) return;

        foreach (var player in GamePlayer.Players)
        {
            if (player.PlayerIndex < 0 || player.IsDefeated) continue;

            int gainedWood = 0;
            int gainedFood = 0;
            int gainedIron = 0;

            foreach (var zone in MapManager.Instance.zones)
            {
                if (zone == null || zone.OwnerPlayerIndex != player.PlayerIndex) continue;

                if (zone.Type == ZoneType.Base)
                {
                    gainedWood += zone.BaseWoodWorkers * woodYieldPerWorker;
                    gainedFood += zone.BaseFoodWorkers * foodYieldPerWorker;
                    gainedIron += zone.BaseIronWorkers * ironYieldPerWorker;
                }
                else if (zone.CurrentWorkers > 0)
                {
                    switch (zone.Resource)
                    {
                        case ResourceType.Wood: gainedWood += zone.CurrentWorkers * woodYieldPerWorker; break;
                        case ResourceType.Food: gainedFood += zone.CurrentWorkers * foodYieldPerWorker; break;
                        case ResourceType.Iron: gainedIron += zone.CurrentWorkers * ironYieldPerWorker; break;
                    }
                }
            }

            player.AddResources(gainedWood, gainedFood, gainedIron);
        }
    }

    [Server]
    private void ProcessHungerAndStarvation()
    {
        foreach (var player in GamePlayer.Players)
        {
            if (!player.IsDefeated)
            {
                player.ProcessHungerTick();
            }
        }
    }
}