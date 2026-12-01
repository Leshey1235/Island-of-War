using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class GamePlayer : NetworkBehaviour
{
    public static readonly List<GamePlayer> Players = new List<GamePlayer>();
    public static GamePlayer LocalPlayer { get; private set; }

    public static event Action OnPlayersUpdated;
    public static event Action<GamePlayer> OnLocalPlayerSpawned;

    // чат: ник, цвет, текст, моё ли сообщение
    public static event Action<string, Color, string, bool> OnChatMessage;

    // бой: зона, атакующий, защитник, число атакующих, число защитников, зона захвачена?
    public static event Action<int, int, int, int, int, bool> OnBattleReport;
    public static event Action<int> OnPlayerEliminated;

    // ---- правила экономики (из документа правил) ----
    public const int HireWoodCost = 8;
    public const int HireFoodCost = 8;
    public const int TrainIronCost = 5;
    public const int OrderTicks = 1;         // переезд рабочих/воинов и обучение выполняются на ближайшем тике

    // грид карты 5x5 (индекс зоны = row*5+col, как в MapManager.GetZone)
    private const int GridSize = 5;

    // углы карты (row, col) = базы игроков 0..3, как в GameManager
    private static readonly int[,] BaseCoords = { { 0, 0 }, { 0, 4 }, { 4, 0 }, { 4, 4 } };

    [Header("Player Info")]
    [SyncVar(hook = nameof(OnInfoChanged))] public string Nickname = "Player";
    [SyncVar(hook = nameof(OnInfoChanged))] public int PlayerIndex = -1; // 0..3 (угол карты)
    [SyncVar(hook = nameof(OnInfoChanged))] public Color PlayerColor = Color.white;
    [SyncVar(hook = nameof(OnDefeatedChanged))] public bool IsDefeated = false;

    [Header("Resources")]
    [SyncVar(hook = nameof(OnResourcesChanged))] public int Wood = 10;
    [SyncVar(hook = nameof(OnResourcesChanged))] public int Food = 10;
    [SyncVar(hook = nameof(OnResourcesChanged))] public int Iron = 0;

    [Header("Population")]
    [SyncVar(hook = nameof(OnResourcesChanged))] public int TotalWorkers = 5;   // все рабочие (включая свободных, в пути и в обучении)
    [SyncVar(hook = nameof(OnResourcesChanged))] public int TotalWarriors = 0;

    [Header("Workers state (считает сервер)")]
    [SyncVar(hook = nameof(OnResourcesChanged))] public int IdleWorkers = 0;      // свободные на базе
    [SyncVar(hook = nameof(OnResourcesChanged))] public int TransitWorkers = 0;   // в пути между зонами
    [SyncVar(hook = nameof(OnResourcesChanged))] public int TrainingWorkers = 0;  // превращаются в воинов

    /// <summary>Сколько рабочих сейчас едут в конкретную точку добычи. Ключ = zoneIndex * 4 + slot (slot 0..2 у базы, иначе 0).</summary>
    public readonly SyncDictionary<int, int> IncomingWorkers = new SyncDictionary<int, int>();

    // ---- серверные отложенные приказы ----
    private enum OrderType { Move, Train, Warrior }

    private class Order
    {
        public OrderType Type;
        public int Zone;
        public int Slot;
        public int Count = 1; // используется для Warrior (сколько воинов в приказе)
        public int CompleteTick;
    }

    private readonly List<Order> orders = new List<Order>();
    private float lastChatTime;

    public override void OnStartServer()
    {
        base.OnStartServer();

        if (!Players.Contains(this))
            Players.Add(this);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterPlayerOnServer(this);
        }
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        if (!Players.Contains(this))
            Players.Add(this);

        OnPlayersUpdated?.Invoke();

        if (isLocalPlayer)
        {
            LocalPlayer = this;
            OnLocalPlayerSpawned?.Invoke(this);
        }
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        // передаём серверу настоящий ник из сохранения
        string nick = "";
        if (SaveManager.Instance != null && SaveManager.Instance.HasNickname())
            nick = SaveManager.Instance.PlayerData.Nickname;
        if (!string.IsNullOrWhiteSpace(nick))
            CmdSetNickname(nick);
    }

    public override void OnStopClient()
    {
        Players.Remove(this);
        if (LocalPlayer == this) LocalPlayer = null;
        OnPlayersUpdated?.Invoke();
        base.OnStopClient();
    }

    #region Chat / Nickname

    [Command]
    private void CmdSetNickname(string nickname)
    {
        nickname = (nickname ?? "").Trim();
        if (nickname.Length == 0) return;
        if (nickname.Length > 24) nickname = nickname.Substring(0, 24);
        Nickname = nickname;
    }

    [Command]
    public void CmdSendChat(string message)
    {
        message = (message ?? "").Trim();
        if (message.Length == 0) return;
        if (message.Length > 200) message = message.Substring(0, 200);

        // защита от спама
        if (Time.time - lastChatTime < 0.3f) return;
        lastChatTime = Time.time;

        RpcChat(Nickname, PlayerColor, message);
    }

    [ClientRpc]
    private void RpcBattle(int zoneIndex, int attacker, int defender, int attackers, int defenders, bool captured)
    {
        OnBattleReport?.Invoke(zoneIndex, attacker, defender, attackers, defenders, captured);
    }

    [ClientRpc]
    private void RpcEliminated(int playerIndex)
    {
        OnPlayerEliminated?.Invoke(playerIndex);
    }

    [ClientRpc]
    private void RpcChat(string nick, Color color, string message)
    {
        // isLocalPlayer == true только на клиенте автора сообщения
        OnChatMessage?.Invoke(nick, color, message, isLocalPlayer);
    }

    #endregion

    #region Worker commands (Client -> Server)

    /// <summary>Нанять рабочего: 8 дерева + 8 еды. Новый человек появляется на базе (свободный).</summary>
    [Command]
    public void CmdBuyWorker()
    {
        if (IsDefeated) return;
        if (!ConsumeResources(HireWoodCost, HireFoodCost, 0)) return;

        TotalWorkers++;
        RecalcIdle();
    }

    /// <summary>
    /// Перенаправить одного рабочего. fromZone/toZone = индекс зоны в MapManager.zones, -1 = свободные на базе.
    /// slot: у базы 0 = дерево, 1 = еда, 2 = железо; у остальных зон всегда 0.
    /// Из зоны в резерв - мгновенно (правило не оговаривает время для освобождения), в зону - 15 секунд.
    /// </summary>
    [Command]
    public void CmdMoveWorker(int fromZone, int fromSlot, int toZone, int toSlot)
    {
        if (IsDefeated) return;
        if (fromZone == toZone && fromSlot == toSlot) return;

        // источник
        ZoneData src = null;
        if (fromZone >= 0)
        {
            src = GetOwnedZone(fromZone);
            if (src == null || !SlotValid(src, fromSlot) || GetSlotWorkers(src, fromSlot) < 1) return;
        }
        else if (IdleWorkers < 1) return;

        // назначение
        ZoneData dst = null;
        if (toZone >= 0)
        {
            dst = GetOwnedZone(toZone);
            if (dst == null || !SlotValid(dst, toSlot)) return;

            int free = GetSlotMax(dst, toSlot) - GetSlotWorkers(dst, toSlot) - InboundTo(toZone, toSlot);
            if (free < 1) return;
        }
        else if (fromZone < 0) return; // из резерва в резерв - бессмысленно

        if (src != null) AddSlotWorkers(src, fromSlot, -1);

        if (dst != null)
        {
            TransitWorkers++;
            orders.Add(new Order { Type = OrderType.Move, Zone = toZone, Slot = toSlot, CompleteTick = CurrentTick() + OrderTicks });
            AddIncoming(toZone, toSlot, 1);
        }

        RecalcIdle();
    }

    /// <summary>Превратить свободного рабочего в воина: 5 железа, 15 секунд. Воин попадает в тыл (на базу).</summary>
    [Command]
    public void CmdTrainWarrior()
    {
        if (IsDefeated) return;
        if (IdleWorkers < 1) return;
        if (TotalWorkers - TrainingWorkers < 2) return; // нельзя превратить последнего рабочего
        if (!ConsumeResources(0, 0, TrainIronCost)) return;

        TrainingWorkers++;
        orders.Add(new Order { Type = OrderType.Train, CompleteTick = CurrentTick() + OrderTicks });
        RecalcIdle();
    }

    #endregion

    #region Zone commands (Client -> Server)

    /// <summary>
    /// Открыть незанятую зону, граничащую с уже вашей территорией. Стоимость - по типу/ресурсу зоны (таблица 1.3).
    /// garrisonWarriors - сколько воинов из тыла (базы) сразу поставить гарнизоном; переносятся мгновенно.
    /// </summary>
    [Command]
    public void CmdOpenZone(int zoneIndex, int garrisonWarriors)
    {
        if (IsDefeated || MapManager.Instance == null) return;
        var zones = MapManager.Instance.zones;
        if (zoneIndex < 0 || zoneIndex >= zones.Count) return;

        ZoneData zone = zones[zoneIndex];
        if (zone == null || zone.OwnerPlayerIndex >= 0) return; // уже занята

        bool isCenter = zone.Type == ZoneType.Center;
        if (isCenter)
        {
            if (!CanOpenCenter()) return;                         // центр открывается целиком, одна оплата
        }
        else if (!IsAdjacentToOwned(zoneIndex)) return;           // должна граничить с открытой вашей зоной

        int wood, food, iron;
        GetOpenCost(zone, out wood, out food, out iron);
        if (!ConsumeResources(wood, food, iron)) return;

        zone.OwnerPlayerIndex = PlayerIndex;
        if (isCenter)
        {
            for (int i = 0; i < zones.Count; i++)
            {
                ZoneData cz = zones[i];
                if (cz != null && cz.Type == ZoneType.Center && cz.OwnerPlayerIndex < 0)
                    cz.OwnerPlayerIndex = PlayerIndex;
            }
        }

        if (garrisonWarriors > 0)
        {
            ZoneData baseZone = GetBaseZone();
            if (baseZone != null)
            {
                garrisonWarriors = Mathf.Min(garrisonWarriors, baseZone.CurrentWarriors);
                if (garrisonWarriors > 0)
                {
                    baseZone.CurrentWarriors -= garrisonWarriors;
                    zone.CurrentWarriors += garrisonWarriors;
                }
            }
        }
    }

    /// <summary>
    /// Отправить воинов в соседнюю зону (одно тик). Если зона ваша - они усиливают гарнизон;
    /// если открыта кем-то другим - начинается бой, а при победе вы захватываете зону.
    /// Неоткрытые зоны армией не занять - их нужно открыть за ресурсы.
    /// </summary>
    [Command]
    public void CmdMoveWarrior(int fromZone, int toZone, int count)
    {
        if (IsDefeated || count < 1) return;
        if (!IsAdjacent(fromZone, toZone)) return;

        ZoneData src = GetOwnedZone(fromZone);
        ZoneData dst = GetZoneAny(toZone);
        if (src == null || dst == null) return;
        if (dst.OwnerPlayerIndex < 0) return;
        if (src.CurrentWarriors < count) return;

        src.CurrentWarriors -= count;
        orders.Add(new Order { Type = OrderType.Warrior, Zone = toZone, Count = count, CompleteTick = CurrentTick() + OrderTicks });
    }

    #endregion

    #region Server Logic

    [Server]
    public void InitPlayer(string nickname, int index, Color color)
    {
        Nickname = nickname;
        PlayerIndex = index;
        PlayerColor = color;

        Wood = 10;
        Food = 10;
        Iron = 0;

        TotalWorkers = 5;
        TotalWarriors = 0;
        IdleWorkers = 0;
        TransitWorkers = 0;
        TrainingWorkers = 0;
        IsDefeated = false;
    }

    [Server]
    public void AddResources(int wood, int food, int iron)
    {
        if (IsDefeated) return;

        Wood = Mathf.Max(0, Wood + wood);
        Food = Mathf.Max(0, Food + food);
        Iron = Mathf.Max(0, Iron + iron);
    }

    [Server]
    public bool ConsumeResources(int wood, int food, int iron)
    {
        if (IsDefeated) return false;

        if (Wood >= wood && Food >= food && Iron >= iron)
        {
            Wood -= wood;
            Food -= food;
            Iron -= iron;
            return true;
        }
        return false;
    }

    /// <summary>Вызывается GameManager на каждом тике: завершает переезды рабочих, обучение и переезды воинов.</summary>
    [Server]
    public void ProcessOrders(int tick)
    {
        if (orders.Count == 0) return;

        for (int i = 0; i < orders.Count; i++)
        {
            Order o = orders[i];
            if (tick < o.CompleteTick) continue;

            orders.RemoveAt(i);
            i--;

            if (o.Type == OrderType.Move)
            {
                TransitWorkers = Mathf.Max(0, TransitWorkers - 1);
                AddIncoming(o.Zone, o.Slot, -1);

                // если зона потеряна или заполнена - рабочий просто остаётся свободным
                ZoneData dst = GetOwnedZone(o.Zone);
                if (dst != null && GetSlotWorkers(dst, o.Slot) < GetSlotMax(dst, o.Slot))
                    AddSlotWorkers(dst, o.Slot, 1);
            }
            else if (o.Type == OrderType.Train)
            {
                TrainingWorkers = Mathf.Max(0, TrainingWorkers - 1);
                if (TotalWorkers > 0)
                {
                    TotalWorkers--;
                    TotalWarriors++;
                    ZoneData baseZone = GetBaseZone();
                    if (baseZone != null) baseZone.CurrentWarriors++;
                }
            }
            else // Warrior: армия прибыла - усиливает свою зону или вступает в бой
            {
                ArriveWarriors(o.Zone, o.Count);
            }
        }

        RecalcIdle();
    }

    /// <summary>Свободные = все рабочие - в зонах - в пути - в обучении.</summary>
    [Server]
    public void RecalcIdle()
    {
        IdleWorkers = Mathf.Max(0, TotalWorkers - AssignedWorkers() - TransitWorkers - TrainingWorkers);
    }

    [Server]
    public void ProcessHungerTick()
    {
        if (IsDefeated) return;

        int requiredFood = TotalWorkers + TotalWarriors;

        if (Food >= requiredFood)
        {
            Food -= requiredFood;
        }
        else
        {
            int deficit = requiredFood - Food;
            Food = 0;

            ReducePopulationDueToStarvation(deficit);
        }

        // Условие поражения: нет рабочих
        if (TotalWorkers <= 0)
        {
            Debug.Log($"[Server] Игрок {Nickname} проиграл! Закончились рабочие.");
            Eliminate();
        }
    }

    // по правилам: при голоде первыми умирают воины, затем рабочие
    [Server]
    private void ReducePopulationDueToStarvation(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (TotalWarriors > 0)
            {
                TotalWarriors--;
                RemoveOneWarriorFromZones();
            }
            else if (TotalWorkers > 0)
            {
                TotalWorkers--;
            }
            else
            {
                break;
            }
        }

        TrimWorkersToTotal();
    }

    // после гибели рабочих убираем "лишних": сначала в пути, потом в обучении, потом из самых людных слотов
    [Server]
    private void TrimWorkersToTotal()
    {
        int guard = 200;
        while (AssignedWorkers() + TransitWorkers + TrainingWorkers > TotalWorkers && guard-- > 0)
        {
            if (TransitWorkers > 0)
            {
                TransitWorkers--;
                RemoveLastOrder(OrderType.Move);
            }
            else if (TrainingWorkers > 0)
            {
                TrainingWorkers--;
                RemoveLastOrder(OrderType.Train);
            }
            else if (!RemoveFromBiggestSlot())
            {
                break;
            }
        }
        RecalcIdle();
    }

    [Server]
    private void RemoveLastOrder(OrderType type)
    {
        for (int i = orders.Count - 1; i >= 0; i--)
        {
            if (orders[i].Type != type) continue;
            if (type == OrderType.Move) AddIncoming(orders[i].Zone, orders[i].Slot, -1);
            orders.RemoveAt(i);
            return;
        }
    }

    [Server]
    private bool RemoveFromBiggestSlot()
    {
        if (MapManager.Instance == null) return false;

        ZoneData bestZone = null;
        int bestSlot = 0, bestCount = 0;
        foreach (var z in MapManager.Instance.zones)
        {
            if (z == null || z.OwnerPlayerIndex != PlayerIndex) continue;
            int slots = z.Type == ZoneType.Base ? 3 : 1;
            for (int s = 0; s < slots; s++)
            {
                int c = GetSlotWorkers(z, s);
                if (c > bestCount) { bestCount = c; bestZone = z; bestSlot = s; }
            }
        }

        if (bestZone == null) return false;
        AddSlotWorkers(bestZone, bestSlot, -1);
        return true;
    }

    #endregion

    #region Combat (server)

    /// <summary>
    /// Армия прибыла в зону. Своя зона - просто усиление. Чужая - бой: каждый воин убивает одного защитника.
    /// Если нападающие уцелели (или защитников не было) - они захватывают зону, рабочие прежнего владельца
    /// уходят на базу. Потеря базы означает выбывание игрока.
    /// </summary>
    [Server]
    private void ArriveWarriors(int zoneIndex, int count)
    {
        ZoneData dst = GetZoneAny(zoneIndex);
        if (dst == null || dst.OwnerPlayerIndex < 0)
        {
            ReturnWarriorsHome(count); // зона больше никому не принадлежит - армия возвращается
            return;
        }

        if (dst.OwnerPlayerIndex == PlayerIndex)
        {
            dst.CurrentWarriors += count;
            return;
        }

        GamePlayer defender = FindPlayerByIndex(dst.OwnerPlayerIndex);
        int defenderIdx = dst.OwnerPlayerIndex;
        int defenders = dst.CurrentWarriors;
        int killed = Mathf.Min(count, defenders);
        int remaining = count - killed;

        if (killed > 0)
        {
            dst.CurrentWarriors = defenders - killed;
            if (defender != null) defender.TotalWarriors = Mathf.Max(0, defender.TotalWarriors - killed);
            TotalWarriors = Mathf.Max(0, TotalWarriors - killed);
        }

        bool captured = remaining > 0;
        RpcBattle(zoneIndex, PlayerIndex, defenderIdx, count, defenders, captured);
        if (captured) CaptureZone(dst, defender, remaining);
    }

    [Server]
    private void CaptureZone(ZoneData zone, GamePlayer previous, int garrison)
    {
        bool wasBase = previous != null && previous.GetBaseZone() == zone;

        if (previous != null) previous.EvictFrom(zone);
        zone.OwnerPlayerIndex = PlayerIndex;
        zone.CurrentWarriors = garrison;

        if (wasBase && previous != null) previous.Eliminate();
    }

    /// <summary>Рабочие уходят из потерянной зоны (становятся свободными), едущие к ней разворачиваются.</summary>
    [Server]
    private void EvictFrom(ZoneData zone)
    {
        if (zone.Type == ZoneType.Base)
        {
            zone.BaseWoodWorkers = 0;
            zone.BaseFoodWorkers = 0;
            zone.BaseIronWorkers = 0;
        }
        else
        {
            zone.CurrentWorkers = 0;
        }

        if (MapManager.Instance != null)
        {
            int zi = MapManager.Instance.zones.IndexOf(zone);
            for (int i = orders.Count - 1; i >= 0; i--)
            {
                Order o = orders[i];
                if (o.Type != OrderType.Move || o.Zone != zi) continue;
                AddIncoming(o.Zone, o.Slot, -1);
                TransitWorkers = Mathf.Max(0, TransitWorkers - 1);
                orders.RemoveAt(i);
            }
        }
        RecalcIdle();
    }

    /// <summary>Игрок выбывает (потерял базу или всех рабочих): его территории становятся свободными.</summary>
    [Server]
    public void Eliminate()
    {
        if (IsDefeated) return;
        IsDefeated = true;

        if (MapManager.Instance != null)
        {
            foreach (var z in MapManager.Instance.zones)
            {
                if (z == null || z.OwnerPlayerIndex != PlayerIndex) continue;
                z.OwnerPlayerIndex = -1;
                z.CurrentWarriors = 0;
                z.CurrentWorkers = 0;
                z.BaseWoodWorkers = 0;
                z.BaseFoodWorkers = 0;
                z.BaseIronWorkers = 0;
            }
        }

        orders.Clear();
        IncomingWorkers.Clear();
        TotalWorkers = 0;
        TotalWarriors = 0;
        IdleWorkers = 0;
        TransitWorkers = 0;
        TrainingWorkers = 0;
        RpcEliminated(PlayerIndex);
    }

    [Server]
    private void ReturnWarriorsHome(int count)
    {
        ZoneData baseZone = GetBaseZone();
        if (baseZone != null && baseZone.OwnerPlayerIndex == PlayerIndex) baseZone.CurrentWarriors += count;
        else TotalWarriors = Mathf.Max(0, TotalWarriors - count);
    }

    /// <summary>Голод: воин погибает там, где стоит (сначала тыл, затем самая большая армия, затем в пути).</summary>
    [Server]
    private void RemoveOneWarriorFromZones()
    {
        ZoneData baseZone = GetBaseZone();
        if (baseZone != null && baseZone.CurrentWarriors > 0) { baseZone.CurrentWarriors--; return; }

        ZoneData best = null;
        int bestCount = 0;
        if (MapManager.Instance != null)
        {
            foreach (var z in MapManager.Instance.zones)
            {
                if (z == null || z.OwnerPlayerIndex != PlayerIndex) continue;
                if (z.CurrentWarriors > bestCount) { bestCount = z.CurrentWarriors; best = z; }
            }
        }
        if (best != null) { best.CurrentWarriors--; return; }

        for (int i = orders.Count - 1; i >= 0; i--)
        {
            if (orders[i].Type != OrderType.Warrior) continue;
            orders[i].Count--;
            if (orders[i].Count <= 0) orders.RemoveAt(i);
            return;
        }
    }

    private static GamePlayer FindPlayerByIndex(int index)
    {
        for (int i = 0; i < Players.Count; i++)
            if (Players[i] != null && Players[i].PlayerIndex == index) return Players[i];
        return null;
    }

    private ZoneData GetZoneAny(int zoneIndex)
    {
        if (MapManager.Instance == null) return null;
        var zones = MapManager.Instance.zones;
        if (zoneIndex < 0 || zoneIndex >= zones.Count) return null;
        return zones[zoneIndex];
    }

    #endregion

    #region Zone helpers (shared - читаются и сервером, и клиентом для отображения UI)

    /// <summary>Стоимость открытия зоны (таблица 1.3 из правил). Общий центр - фиксированная цена 40/40/40.
    /// Для зон без ресурса (тактические, в правилах не описаны) взята цена по аналогии с зоной леса.</summary>
    public static void GetOpenCost(ZoneData z, out int wood, out int food, out int iron)
    {
        if (z.Type == ZoneType.Center) { wood = 40; food = 40; iron = 40; return; }

        switch (z.Resource)
        {
            case ResourceType.Wood: wood = 15; food = 0; iron = 0; break;
            case ResourceType.Food: wood = 10; food = 15; iron = 0; break;
            case ResourceType.Iron: wood = 10; food = 0; iron = 15; break;
            default: wood = 10; food = 0; iron = 0; break; // тактическая зона - предположение
        }
    }

    /// <summary>Есть ли у этой зоны сосед, уже принадлежащий вам (по сетке 5x5).</summary>
    public bool IsAdjacentToOwned(int zoneIndex)
    {
        if (MapManager.Instance == null) return false;
        var zones = MapManager.Instance.zones;
        int r = zoneIndex / GridSize, c = zoneIndex % GridSize;
        int[] dr = { -1, 1, 0, 0 };
        int[] dc = { 0, 0, -1, 1 };

        for (int i = 0; i < 4; i++)
        {
            int nr = r + dr[i], nc = c + dc[i];
            if (nr < 0 || nr >= GridSize || nc < 0 || nc >= GridSize) continue;
            int ni = nr * GridSize + nc;
            if (ni < 0 || ni >= zones.Count) continue;
            ZoneData z = zones[ni];
            if (z != null && z.OwnerPlayerIndex == PlayerIndex) return true;
        }
        return false;
    }

    /// <summary>
    /// Центр можно открыть, если все 5 центральных зон свободны и хотя бы одна из них
    /// граничит с вашей территорией (третьей зоной). Открывается сразу вся пятёрка.
    /// </summary>
    public bool CanOpenCenter()
    {
        if (MapManager.Instance == null) return false;
        var zones = MapManager.Instance.zones;
        bool adjacent = false;
        for (int i = 0; i < zones.Count; i++)
        {
            ZoneData z = zones[i];
            if (z == null || z.Type != ZoneType.Center) continue;
            if (z.OwnerPlayerIndex >= 0) return false;
            if (IsAdjacentToOwned(i)) adjacent = true;
        }
        return adjacent;
    }

    /// <summary>Соседние ли две зоны по сетке 5x5 (общая грань).</summary>
    public static bool IsAdjacent(int a, int b)
    {
        if (a < 0 || b < 0) return false;
        int ar = a / GridSize, ac = a % GridSize, br = b / GridSize, bc = b % GridSize;
        return Mathf.Abs(ar - br) + Mathf.Abs(ac - bc) == 1;
    }

    /// <summary>Сколько воинов сейчас в тылу (на базе) - доступно для гарнизона при открытии зоны.</summary>
    public int GetReserveWarriors()
    {
        ZoneData baseZone = GetBaseZone();
        return baseZone != null ? baseZone.CurrentWarriors : 0;
    }

    /// <summary>Сколько рабочих сейчас в пути в указанную точку добычи (zoneIndex+slot).</summary>
    public int GetIncomingWorkers(int zoneIndex, int slot)
    {
        int v;
        return IncomingWorkers.TryGetValue(IncomingKey(zoneIndex, slot), out v) ? v : 0;
    }

    private static int IncomingKey(int zoneIndex, int slot) { return zoneIndex * 4 + slot; }

    private static int CurrentTick()
    {
        return GameManager.Instance != null ? GameManager.Instance.TickCount : 0;
    }

    [Server]
    private void AddIncoming(int zoneIndex, int slot, int delta)
    {
        int key = IncomingKey(zoneIndex, slot);
        int v;
        IncomingWorkers.TryGetValue(key, out v);
        v = Mathf.Max(0, v + delta);
        if (v == 0) IncomingWorkers.Remove(key);
        else IncomingWorkers[key] = v;
    }

    private ZoneData GetBaseZone()
    {
        if (MapManager.Instance == null || PlayerIndex < 0 || PlayerIndex >= 4) return null;
        return MapManager.Instance.GetZone(BaseCoords[PlayerIndex, 0], BaseCoords[PlayerIndex, 1]);
    }

    private ZoneData GetOwnedZone(int zoneIndex)
    {
        if (MapManager.Instance == null) return null;
        var zones = MapManager.Instance.zones;
        if (zoneIndex < 0 || zoneIndex >= zones.Count) return null;
        ZoneData z = zones[zoneIndex];
        return (z != null && z.OwnerPlayerIndex == PlayerIndex) ? z : null;
    }

    private static bool SlotValid(ZoneData z, int slot)
    {
        return z.Type == ZoneType.Base ? (slot >= 0 && slot < 3) : slot == 0;
    }

    private static int GetSlotWorkers(ZoneData z, int slot)
    {
        if (z.Type != ZoneType.Base) return z.CurrentWorkers;
        return slot == 0 ? z.BaseWoodWorkers : slot == 1 ? z.BaseFoodWorkers : z.BaseIronWorkers;
    }

    private static int GetSlotMax(ZoneData z, int slot)
    {
        if (z.Type != ZoneType.Base) return z.MaxWorkers;
        return slot == 0 ? z.BaseWoodMax : slot == 1 ? z.BaseFoodMax : z.BaseIronMax;
    }

    private static void AddSlotWorkers(ZoneData z, int slot, int delta)
    {
        if (z.Type != ZoneType.Base)
        {
            z.CurrentWorkers = Mathf.Max(0, z.CurrentWorkers + delta);
            return;
        }

        if (slot == 0) z.BaseWoodWorkers = Mathf.Max(0, z.BaseWoodWorkers + delta);
        else if (slot == 1) z.BaseFoodWorkers = Mathf.Max(0, z.BaseFoodWorkers + delta);
        else z.BaseIronWorkers = Mathf.Max(0, z.BaseIronWorkers + delta);
    }

    private int InboundTo(int zoneIndex, int slot)
    {
        int n = 0;
        foreach (var o in orders)
            if (o.Type == OrderType.Move && o.Zone == zoneIndex && o.Slot == slot) n++;
        return n;
    }

    private int AssignedWorkers()
    {
        if (MapManager.Instance == null) return 0;

        int sum = 0;
        foreach (var z in MapManager.Instance.zones)
        {
            if (z == null || z.OwnerPlayerIndex != PlayerIndex) continue;
            sum += z.Type == ZoneType.Base
                ? z.BaseWoodWorkers + z.BaseFoodWorkers + z.BaseIronWorkers
                : z.CurrentWorkers;
        }
        return sum;
    }

    #endregion

    #region Client Sync Hooks

    private void OnInfoChanged(string oldVal, string newVal) => OnPlayersUpdated?.Invoke();
    private void OnInfoChanged(int oldVal, int newVal) => OnPlayersUpdated?.Invoke();
    private void OnInfoChanged(Color oldVal, Color newVal) => OnPlayersUpdated?.Invoke();
    private void OnResourcesChanged(int oldVal, int newVal) => OnPlayersUpdated?.Invoke();
    private void OnDefeatedChanged(bool oldVal, bool newVal) => OnPlayersUpdated?.Invoke();

    #endregion
}
