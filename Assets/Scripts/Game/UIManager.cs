using System;
using System.Collections;
using System.Collections.Generic;
using IslandOfWar.UI;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Игровой HUD по макету: верхняя панель ресурсов, чат слева (сверху) и найм/обучение слева (снизу),
/// информация о зоне справа внизу (открытие зон, распределение рабочих и воинов), выпадающее меню.
/// Все ссылки проставляет Tools > Island of War > 2. Build Game HUD.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Шрифты (проставляет билдер)")]
    public TMP_FontAsset displayFont;
    public TMP_FontAsset monoFont;
    public TMP_FontAsset monoBoldFont;

    [Header("Верхняя панель")]
    public TMP_Text ironText;
    public TMP_Text woodText;
    public TMP_Text foodText;
    public TMP_Text warriorsText;
    public TMP_Text workersText;
    public TMP_Text timerText;
    public RectTransform tickFill;
    public Button menuButton;

    [Header("Чат")]
    public ScrollRect chatScroll;
    public RectTransform chatContent;
    public TMP_InputField chatInput;

    [Header("Действия с рабочими")]
    public TMP_Text idleText;
    public TMP_Text movingText;
    public TMP_Text trainingText;
    public Button hireButton;
    public Button trainButton;

    [Header("Подсказки по управлению")]
    public GameObject controlsPanel;
    public Button controlsButton;

    [Header("Информация о зоне")]
    public GameObject zonePanel;
    public Button zoneCloseButton;
    public TMP_Text zoneTitleText;
    public Image zoneAccent;
    public TMP_Text zoneOwnerText;
    public Image zoneOwnerDot;
    public TMP_Text zoneWarriorsText;
    public GameObject zoneWorkersRow;
    public TMP_Text zoneWorkersText;
    public GameObject zoneExtractRow;
    public TMP_Text zoneExtractLabel;
    public TMP_Text zoneExtractText;
    public GameObject extractControls;
    public Button extractMinus;
    public Button extractPlus;
    public GameObject zoneBaseRows;
    public TMP_Text zoneBaseWoodText;
    public TMP_Text zoneBaseFoodText;
    public TMP_Text zoneBaseIronText;
    public GameObject[] slotControls = new GameObject[3];
    public Button[] slotMinus = new Button[3];
    public Button[] slotPlus = new Button[3];

    [Header("Открытие зоны")]
    public GameObject zoneOpenSection;
    public TMP_Text zoneOpenCostText;
    public TMP_Text zoneGarrisonText;
    public Button zoneGarrisonMinus;
    public Button zoneGarrisonPlus;
    public Button zoneOpenButton;
    public TMP_Text zoneOpenHint;

    [Header("Переброска воинов")]
    public GameObject warriorSection;
    public TMP_Dropdown warriorTargetDropdown;
    public TMP_Text warriorSendCountText;
    public Button warriorSendMinus;
    public Button warriorSendPlus;
    public Button warriorSendButton;
    public TMP_Text warriorSendLabel;

    [Header("Выпадающее меню")]
    public GameObject menuPanel;
    public Button menuCloseButton;
    public Button menuStatsButton;
    public Button menuSettingsButton;
    public Button menuRulesButton;
    public Button menuExitButton;

    [Header("Окна меню")]
    public GameObject statsPanel;
    public TMP_Text statSubtitle;
    public TMP_Text statHours;
    public TMP_Text statWins;
    public TMP_Text statLosses;
    public TMP_Text statPercent;
    public RectTransform statMatches;

    public GameObject settingsPanel;
    public Slider musicSlider;
    public TMP_Text musicValue;
    public Slider effectsSlider;
    public TMP_Text effectsValue;
    public Toggle fullscreenToggle;
    public TMP_Dropdown resolutionDropdown;

    public GameObject rulesPanel;
    public Button rulesPdfButton;

    [Header("Поражение / наблюдение")]
    public GameObject defeatPanel;
    public Button defeatSpectateButton;
    public Button defeatBackButton;
    public GameObject spectateBanner;

    private GameObject[] modals;
    private ZoneData shownZone;
    private int lastSecond = -1;
    private float tickMax = 1f;
    private float sessionTime;
    private bool defeatRecorded;
    private bool spectating;

    // выбор пользователя в открытых панелях зоны (сбрасываются при смене выбранной зоны)
    private int pendingGarrison;
    private int pendingSendCount = 1;
    private int pendingWarriorTargetIndex;
    private readonly List<int> warriorTargets = new List<int>();

    // =========================================================== lifecycle
    private void Awake()
    {
        Instance = this;

        IOWUIKit.Display = displayFont;
        IOWUIKit.Mono = monoFont;
        IOWUIKit.MonoBold = monoBoldFont;

        modals = new[] { statsPanel, settingsPanel, rulesPanel };
        HideAll();
        WireAll();
        IOWCommon.BindSettings(musicSlider, musicValue, effectsSlider, effectsValue, fullscreenToggle, resolutionDropdown);
    }

    private void OnEnable()
    {
        GamePlayer.OnPlayersUpdated += RefreshPlayer;
        GamePlayer.OnChatMessage += AddChatMessage;
        ZoneData.OnAnyZoneUpdated += RefreshZone;
        Loc.Changed += OnLanguageChanged;
        GamePlayer.OnBattleReport += OnBattleReport;
        GamePlayer.OnPlayerEliminated += OnPlayerEliminated;
    }

    private void OnDisable()
    {
        GamePlayer.OnPlayersUpdated -= RefreshPlayer;
        GamePlayer.OnChatMessage -= AddChatMessage;
        ZoneData.OnAnyZoneUpdated -= RefreshZone;
        Loc.Changed -= OnLanguageChanged;
        GamePlayer.OnBattleReport -= OnBattleReport;
        GamePlayer.OnPlayerEliminated -= OnPlayerEliminated;
    }

    /// <summary>Тексты, которые задаёт код, перерисовываем при смене языка.</summary>
    private void OnLanguageChanged()
    {
        lastSecond = -1; // таймер перерисуется с новой единицей измерения
        RefreshCommandCosts();
        RefreshPlayer();
        RefreshZone();
        if (statsPanel != null && statsPanel.activeInHierarchy) RefreshStats();
    }

    private void Start()
    {
        RefreshCommandCosts();
        RefreshPlayer();
    }

    /// <summary>Подписи стоимости под кнопками найма/обучения (текст собирается кодом, поэтому переводим тут).</summary>
    private void RefreshCommandCosts()
    {
        SetCostLabel(hireButton, Loc.F("{0} wood + {1} food", GamePlayer.HireWoodCost, GamePlayer.HireFoodCost));
        SetCostLabel(trainButton, Loc.F("{0} iron · {1} tick", GamePlayer.TrainIronCost, GamePlayer.OrderTicks));
    }

    private static void SetCostLabel(Button b, string text)
    {
        if (b == null) return;
        Transform c = b.transform.Find("Cost");
        if (c == null) return;
        TMP_Text t = c.GetComponent<TMP_Text>();
        if (t != null) t.text = text;
    }

    private void OnDestroy() { FlushPlayTime(); }
    private void OnApplicationQuit() { FlushPlayTime(); }

    private void Update()
    {
        UpdateTimer();
        PollZoneSelection();
        HandleKeys();

        sessionTime += Time.unscaledDeltaTime;
        if (sessionTime >= 60f) FlushPlayTime();
    }

    private void HideAll()
    {
        zonePanel.SetActive(false);
        menuPanel.SetActive(false);
        defeatPanel.SetActive(false);
        spectateBanner.SetActive(false);
        for (int i = 0; i < modals.Length; i++) modals[i].SetActive(false);
    }

    private void WireAll()
    {
        menuButton.onClick.AddListener(ToggleMenu);
        menuCloseButton.onClick.AddListener(CloseMenu);
        menuPanel.GetComponent<Button>().onClick.AddListener(CloseMenu);

        menuStatsButton.onClick.AddListener(() => { RefreshStats(); ShowModal(statsPanel); });
        menuSettingsButton.onClick.AddListener(() => ShowModal(settingsPanel));
        menuRulesButton.onClick.AddListener(() =>
        {
            rulesPdfButton.gameObject.SetActive(IOWCommon.RulesPdfExists());
            ShowModal(rulesPanel);
        });
        menuExitButton.onClick.AddListener(LeaveToMenu);

        WireClose(statsPanel);
        WireClose(settingsPanel);
        WireClose(rulesPanel);
        rulesPdfButton.onClick.AddListener(IOWCommon.OpenRulesPdf);

        zoneCloseButton.onClick.AddListener(() =>
        {
            if (ZoneClicker.Instance != null) ZoneClicker.Instance.ClearSelection();
        });

        defeatBackButton.onClick.AddListener(LeaveToMenu);
        defeatSpectateButton.onClick.AddListener(() =>
        {
            spectating = true;
            defeatPanel.SetActive(false);
            spectateBanner.SetActive(true);
        });

        chatInput.onSubmit.AddListener(SubmitChat);

        // подсказки по управлению: кнопка "?" и клавиша H
        controlsButton.onClick.AddListener(ToggleControls);

        // рабочие: нанять / превратить в воина
        hireButton.onClick.AddListener(() =>
        {
            if (GamePlayer.LocalPlayer != null) GamePlayer.LocalPlayer.CmdBuyWorker();
        });
        trainButton.onClick.AddListener(() =>
        {
            if (GamePlayer.LocalPlayer != null) GamePlayer.LocalPlayer.CmdTrainWarrior();
        });

        // рабочие: слоты зоны (+ отправить свободного, - отпустить в резерв)
        for (int i = 0; i < 3; i++)
        {
            int slot = i;
            slotMinus[i].onClick.AddListener(() => ReleaseWorker(slot));
            slotPlus[i].onClick.AddListener(() => AssignWorker(slot));
        }
        extractMinus.onClick.AddListener(() => ReleaseWorker(0));
        extractPlus.onClick.AddListener(() => AssignWorker(0));

        // открытие зоны
        zoneGarrisonMinus.onClick.AddListener(() => { pendingGarrison = Mathf.Max(0, pendingGarrison - 1); RefreshZone(); });
        zoneGarrisonPlus.onClick.AddListener(() => { pendingGarrison++; RefreshZone(); });
        zoneOpenButton.onClick.AddListener(OpenZone);

        // переброска воинов
        warriorSendMinus.onClick.AddListener(() => { pendingSendCount = Mathf.Max(1, pendingSendCount - 1); RefreshZone(); });
        warriorSendPlus.onClick.AddListener(() => { pendingSendCount++; RefreshZone(); });
        warriorSendButton.onClick.AddListener(SendWarriors);
        warriorTargetDropdown.onValueChanged.AddListener(i => { pendingWarriorTargetIndex = i; UpdateSendLabel(); });
    }

    private void WireClose(GameObject panel)
    {
        UnityEngine.Events.UnityAction close = CloseModals;
        var overlay = panel.GetComponent<Button>();
        if (overlay != null) overlay.onClick.AddListener(close);
        var t = panel.transform.Find("Modal/Header/CloseButton");
        if (t != null) t.GetComponent<Button>().onClick.AddListener(close);
    }

    // =========================================================== рабочие
    private int ShownZoneIndex()
    {
        if (shownZone == null || MapManager.Instance == null) return -1;
        return MapManager.Instance.zones.IndexOf(shownZone);
    }

    private void ReleaseWorker(int slot)
    {
        int zi = ShownZoneIndex();
        if (GamePlayer.LocalPlayer == null || zi < 0) return;
        GamePlayer.LocalPlayer.CmdMoveWorker(zi, slot, -1, 0);
    }

    private void AssignWorker(int slot)
    {
        int zi = ShownZoneIndex();
        if (GamePlayer.LocalPlayer == null || zi < 0) return;
        GamePlayer.LocalPlayer.CmdMoveWorker(-1, 0, zi, slot);
    }

    private static int BaseWorkers(ZoneData z, int slot)
    {
        return slot == 0 ? z.BaseWoodWorkers : slot == 1 ? z.BaseFoodWorkers : z.BaseIronWorkers;
    }

    private static int BaseMax(ZoneData z, int slot)
    {
        return slot == 0 ? z.BaseWoodMax : slot == 1 ? z.BaseFoodMax : z.BaseIronMax;
    }

    // =========================================================== зоны: открытие / воины
    private void OpenZone()
    {
        int zi = ShownZoneIndex();
        if (GamePlayer.LocalPlayer == null || zi < 0) return;
        GamePlayer.LocalPlayer.CmdOpenZone(zi, pendingGarrison);
    }

    private void SendWarriors()
    {
        int zi = ShownZoneIndex();
        if (GamePlayer.LocalPlayer == null || zi < 0) return;
        if (pendingWarriorTargetIndex < 0 || pendingWarriorTargetIndex >= warriorTargets.Count) return;

        int target = warriorTargets[pendingWarriorTargetIndex];
        GamePlayer.LocalPlayer.CmdMoveWarrior(zi, target, pendingSendCount);
    }

    private static string DescribeZone(ZoneData z, int index)
    {
        if (z.Type == ZoneType.Base) return Loc.T("Base");
        string label = Loc.T(z.Type == ZoneType.Tactical ? "Bridge" : z.Type.ToString());
        if (z.Resource != ResourceType.None) label += " (" + Loc.T(z.Resource.ToString()) + ")";
        return label + " #" + index;
    }

    private static string CostString(int wood, int food, int iron)
    {
        var parts = new List<string>();
        if (wood > 0) parts.Add(wood + " " + Loc.T("wood"));
        if (food > 0) parts.Add(food + " " + Loc.T("food"));
        if (iron > 0) parts.Add(iron + " " + Loc.T("iron"));
        return parts.Count > 0 ? string.Join(" + ", parts) : Loc.T("Free");
    }

    // =========================================================== клавиши
    private void HandleKeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        bool typing = EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                      EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null;

        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (typing) { EventSystem.current.SetSelectedGameObject(null); return; }
            if (AnyModalOpen()) CloseModals();
            else ToggleMenu();
            return;
        }

        if (!typing && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            chatInput.ActivateInputField();

        if (!typing && kb.hKey.wasPressedThisFrame) ToggleControls();
    }

    // =========================================================== меню / окна
    private bool AnyModalOpen()
    {
        for (int i = 0; i < modals.Length; i++)
            if (modals[i].activeSelf) return true;
        return false;
    }

    private void ToggleMenu()
    {
        if (AnyModalOpen()) { CloseModals(); return; }
        menuPanel.SetActive(!menuPanel.activeSelf);
        if (menuPanel.activeSelf) menuPanel.transform.SetAsLastSibling();
    }

    private void CloseMenu() { menuPanel.SetActive(false); }

    private void ToggleControls() { controlsPanel.SetActive(!controlsPanel.activeSelf); }

    private void ShowModal(GameObject panel)
    {
        menuPanel.SetActive(false);
        for (int i = 0; i < modals.Length; i++) modals[i].SetActive(modals[i] == panel);
        panel.transform.SetAsLastSibling();
    }

    private void CloseModals()
    {
        for (int i = 0; i < modals.Length; i++) modals[i].SetActive(false);
    }

    private void RefreshStats()
    {
        IOWCommon.FillStats(statHours, statWins, statLosses, statPercent, statMatches);
        string n = SaveManager.Instance != null && SaveManager.Instance.HasNickname()
            ? SaveManager.Instance.PlayerData.Nickname : Loc.T("Commander");
        statSubtitle.text = Loc.F("Commander: {0}", n);
    }

    public void LeaveToMenu()
    {
        FlushPlayTime();
        var gnm = NetworkManager.singleton as GameNetworkManager;
        if (gnm != null) gnm.LeaveLobby();
        else UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }

    // =========================================================== ресурсы / таймер
    public void RefreshPlayer()
    {
        GamePlayer p = GamePlayer.LocalPlayer;
        if (p == null) return;

        ironText.text = p.Iron.ToString();
        woodText.text = p.Wood.ToString();
        foodText.text = p.Food.ToString();
        warriorsText.text = p.TotalWarriors.ToString();
        workersText.text = p.TotalWorkers.ToString();

        // панель действий с рабочими
        idleText.text = p.IdleWorkers.ToString();
        movingText.text = p.TransitWorkers.ToString();
        trainingText.text = p.TrainingWorkers.ToString();
        hireButton.interactable = !p.IsDefeated &&
                                  p.Wood >= GamePlayer.HireWoodCost && p.Food >= GamePlayer.HireFoodCost;
        trainButton.interactable = !p.IsDefeated && p.Iron >= GamePlayer.TrainIronCost &&
                                   p.IdleWorkers >= 1 && p.TotalWorkers - p.TrainingWorkers >= 2;

        if (p.IsDefeated && !defeatRecorded)
        {
            defeatRecorded = true;
            RecordDefeat();
            if (!spectating) defeatPanel.SetActive(true);
            defeatPanel.transform.SetAsLastSibling();
        }

        RefreshZone();
    }

    private void UpdateTimer()
    {
        if (GameManager.Instance == null || timerText == null) return;

        float time = Mathf.Max(0f, GameManager.Instance.TimeToNextTick);
        if (time > tickMax) tickMax = time;

        int sec = Mathf.CeilToInt(time);
        if (sec != lastSecond)
        {
            lastSecond = sec;
            timerText.text = sec + Loc.T("s");
            timerText.color = sec <= 3 ? IOWUIKit.cRed : IOWUIKit.cGold;
        }

        if (tickFill != null)
            tickFill.anchorMax = new Vector2(Mathf.Clamp01(1f - time / tickMax), 1f);
    }

    // =========================================================== бой
    private static string NickOf(int index)
    {
        GamePlayer p = FindPlayer(index);
        return p != null && !string.IsNullOrEmpty(p.Nickname) ? p.Nickname : Loc.F("Player {0}", index + 1);
    }

    /// <summary>Кнопка "Send" превращается в "Attack", если выбранная цель принадлежит другому игроку.</summary>
    private void UpdateSendLabel()
    {
        if (warriorSendLabel == null) return;

        bool attack = false;
        GamePlayer local = GamePlayer.LocalPlayer;
        var zones = MapManager.Instance != null ? MapManager.Instance.zones : null;
        if (zones != null && local != null && pendingWarriorTargetIndex >= 0 && pendingWarriorTargetIndex < warriorTargets.Count)
        {
            ZoneData target = zones[warriorTargets[pendingWarriorTargetIndex]];
            attack = target != null && target.OwnerPlayerIndex != local.PlayerIndex;
        }
        warriorSendLabel.text = Loc.T(attack ? "Attack" : "Send");
    }

    private void OnBattleReport(int zoneIndex, int attacker, int defender, int attackers, int defenders, bool captured)
    {
        string zoneLabel = "";
        var zones = MapManager.Instance != null ? MapManager.Instance.zones : null;
        if (zones != null && zoneIndex >= 0 && zoneIndex < zones.Count && zones[zoneIndex] != null)
            zoneLabel = DescribeZone(zones[zoneIndex], zoneIndex);

        string msg = captured
            ? Loc.F("{0} captured {1} from {2}  [{3} vs {4}]", NickOf(attacker), zoneLabel, NickOf(defender), attackers, defenders)
            : Loc.F("{0} attacked {1} of {2}: the defenders held  [{3} vs {4}]", NickOf(attacker), zoneLabel, NickOf(defender), attackers, defenders);
        AddSystemMessage(msg);
    }

    private void OnPlayerEliminated(int playerIndex)
    {
        AddSystemMessage(Loc.F("{0} was eliminated", NickOf(playerIndex)));
    }

    /// <summary>Системная строка в чате (бои, выбывание игроков).</summary>
    private void AddSystemMessage(string text)
    {
        var t = IOWUIKit.MakeText(chatContent, "System", text, 11f, IOWUIKit.cGold.A(0.9f)).Wrap(8f);
        t.alignment = TextAlignmentOptions.Center;

        if (chatContent.childCount > 60)
            Destroy(chatContent.GetChild(0).gameObject);
        StartCoroutine(ScrollChatToBottom());
    }

    // =========================================================== чат
    private void SubmitChat(string text)
    {
        string msg = (text ?? "").Trim();
        chatInput.text = "";
        EventSystem.current.SetSelectedGameObject(null); // вернуть управление камере

        if (msg.Length == 0) return;
        if (GamePlayer.LocalPlayer != null) GamePlayer.LocalPlayer.CmdSendChat(msg);
    }

    /// <summary>Мои сообщения - справа (золотой пузырь), чужие - слева с цветным ником.</summary>
    private void AddChatMessage(string nick, Color color, string message, bool mine)
    {
        var row = IOWUIKit.MakeRect(chatContent, "Message");
        IOWUIKit.HBox(row, 0f, null, mine ? TextAnchor.UpperRight : TextAnchor.UpperLeft);

        if (mine) MakeFiller(row);

        var bubble = IOWUIKit.MakeImage(row, "Bubble", mine ? IOWUIKit.cGold.A(0.1f) : IOWUIKit.cBg);
        IOWUIKit.VBox(bubble, 3f, IOWUIKit.PadXY(10f, 7f), mine ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
        IOWUIKit.AddBorder(bubble.rectTransform, mine ? IOWUIKit.cGold.A(0.3f) : IOWUIKit.cLine);

        if (!mine)
            IOWUIKit.MakeText(bubble.transform, "Name", nick, 11f, color).Bold().Track(0.05f);

        var text = IOWUIKit.MakeText(bubble.transform, "Text", Escape(message), 12f, IOWUIKit.cText).Wrap(10f);
        text.alignment = mine ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;

        if (!mine) MakeFiller(row);

        // храним не больше 60 сообщений (Destroy отложенный, поэтому без цикла)
        if (chatContent.childCount > 60)
            Destroy(chatContent.GetChild(0).gameObject);

        StartCoroutine(ScrollChatToBottom());
    }

    // пустое место сбоку, чтобы пузырь не занимал всю ширину
    private static void MakeFiller(RectTransform row)
    {
        var f = IOWUIKit.MakeRect(row, "Filler");
        IOWUIKit.Sz(f, w: 36f);
    }

    private static string Escape(string s)
    {
        return s.Replace("<", "‹").Replace(">", "›"); // чтобы игроки не вставляли rich text
    }

    private IEnumerator ScrollChatToBottom()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        chatScroll.verticalNormalizedPosition = 0f;
    }

    // =========================================================== инфо о зоне
    private void PollZoneSelection()
    {
        ZoneData sel = ZoneClicker.Instance != null ? ZoneClicker.Instance.SelectedZone : null;
        if (sel != shownZone)
        {
            shownZone = sel;
            pendingGarrison = 0;
            pendingSendCount = 1;
            pendingWarriorTargetIndex = 0;
            RefreshZone();
        }
    }

    private static Color ZoneColor(ZoneType t)
    {
        switch (t)
        {
            case ZoneType.Base: return new Color(0.71f, 0.44f, 0.24f);
            case ZoneType.Resource: return IOWUIKit.cGreen;
            case ZoneType.Center: return new Color(0.9f, 0.82f, 0.24f);
            default: return new Color(0.66f, 0.7f, 0.75f);
        }
    }

    private static GamePlayer FindPlayer(int index)
    {
        foreach (var p in GamePlayer.Players)
            if (p != null && p.PlayerIndex == index) return p;
        return null;
    }

    public void RefreshZone()
    {
        ZoneData z = shownZone;
        zonePanel.SetActive(z != null);
        if (z == null) return;

        GamePlayer local = GamePlayer.LocalPlayer;
        int zi = ShownZoneIndex();
        bool unowned = z.OwnerPlayerIndex < 0;
        bool mine = local != null && !local.IsDefeated && !unowned && z.OwnerPlayerIndex == local.PlayerIndex;
        int idle = local != null ? local.IdleWorkers : 0;

        zoneTitleText.text = Loc.T(z.Type == ZoneType.Tactical ? "BRIDGE" : z.Type.ToString().ToUpperInvariant() + " ZONE");
        zoneAccent.color = ZoneColor(z.Type);

        // владелец
        GamePlayer owner = FindPlayer(z.OwnerPlayerIndex);
        if (unowned)
        {
            zoneOwnerText.text = Loc.T("Unclaimed");
            zoneOwnerDot.color = IOWUIKit.cDim;
        }
        else
        {
            zoneOwnerText.text = owner != null ? owner.Nickname : Loc.F("Player {0}", z.OwnerPlayerIndex + 1);
            zoneOwnerDot.color = owner != null ? owner.PlayerColor : Color.white;
        }

        zoneWarriorsText.text = z.CurrentWarriors.ToString();

        bool isBase = z.Type == ZoneType.Base;
        int workers = isBase ? z.BaseWoodWorkers + z.BaseFoodWorkers + z.BaseIronWorkers : z.CurrentWorkers;
        zoneWorkersText.text = workers.ToString();

        // зона добычи: ресурс, вместимость и рабочие, которые сейчас едут к ней
        bool extracts = !isBase && z.Resource != ResourceType.None;
        zoneExtractRow.SetActive(extracts);
        extractControls.SetActive(extracts && mine);
        if (extracts)
        {
            int incoming = mine && local != null ? local.GetIncomingWorkers(zi, 0) : 0;
            zoneExtractLabel.text = Loc.T(z.Resource.ToString().ToUpperInvariant());
            zoneExtractText.text = z.CurrentWorkers + " / " + z.MaxWorkers +
                                   (incoming > 0 ? "   +" + incoming + " " + Loc.T("on the way") : "");
            extractPlus.interactable = idle > 0 && z.CurrentWorkers < z.MaxWorkers;
            extractMinus.interactable = z.CurrentWorkers > 0;
        }

        // внутренние слоты базы
        zoneBaseRows.SetActive(isBase);
        if (isBase)
        {
            int inc0 = mine && local != null ? local.GetIncomingWorkers(zi, 0) : 0;
            int inc1 = mine && local != null ? local.GetIncomingWorkers(zi, 1) : 0;
            int inc2 = mine && local != null ? local.GetIncomingWorkers(zi, 2) : 0;
            zoneBaseWoodText.text = z.BaseWoodWorkers + " / " + z.BaseWoodMax + (inc0 > 0 ? "  +" + inc0 : "");
            zoneBaseFoodText.text = z.BaseFoodWorkers + " / " + z.BaseFoodMax + (inc1 > 0 ? "  +" + inc1 : "");
            zoneBaseIronText.text = z.BaseIronWorkers + " / " + z.BaseIronMax + (inc2 > 0 ? "  +" + inc2 : "");

            for (int i = 0; i < 3; i++)
            {
                slotControls[i].SetActive(mine);
                if (!mine) continue;
                slotPlus[i].interactable = idle > 0 && BaseWorkers(z, i) < BaseMax(z, i);
                slotMinus[i].interactable = BaseWorkers(z, i) > 0;
            }
        }

        // открытие зоны (только для незанятых)
        zoneOpenSection.SetActive(unowned);
        if (unowned)
        {
            int ow, of, oi;
            GamePlayer.GetOpenCost(z, out ow, out of, out oi);
            bool isCenter = z.Type == ZoneType.Center;
            zoneOpenCostText.text = CostString(ow, of, oi) + (isCenter ? "\n" + Loc.T("Opens all 5 center zones") : "");

            bool adjacent = local != null && (isCenter ? local.CanOpenCenter() : local.IsAdjacentToOwned(zi));
            int reserve = local != null ? local.GetReserveWarriors() : 0;
            pendingGarrison = Mathf.Clamp(pendingGarrison, 0, reserve);
            zoneGarrisonText.text = pendingGarrison + " / " + reserve;
            zoneGarrisonMinus.interactable = pendingGarrison > 0;
            zoneGarrisonPlus.interactable = pendingGarrison < reserve;

            bool canAfford = local != null && local.Wood >= ow && local.Food >= of && local.Iron >= oi;
            zoneOpenButton.interactable = local != null && !local.IsDefeated && adjacent && canAfford;
            zoneOpenHint.gameObject.SetActive(local != null && !adjacent);
        }

        // переброска воинов на соседние свои зоны
        bool canSend = mine && z.CurrentWarriors > 0;
        warriorSection.SetActive(canSend);
        if (canSend)
        {
            int keepSelected = (pendingWarriorTargetIndex >= 0 && pendingWarriorTargetIndex < warriorTargets.Count)
                ? warriorTargets[pendingWarriorTargetIndex] : -1;

            warriorTargets.Clear();
            var options = new List<string>();
            var zones = MapManager.Instance != null ? MapManager.Instance.zones : null;
            if (zones != null)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int ni = 0; ni < zones.Count; ni++)
                    {
                        if (ni == zi) continue;
                        ZoneData nz = zones[ni];
                        if (nz == null || nz.OwnerPlayerIndex < 0) continue;
                        bool own = nz.OwnerPlayerIndex == local.PlayerIndex;
                        if (own != (pass == 0)) continue;
                        if (!GamePlayer.IsAdjacent(zi, ni)) continue;

                        warriorTargets.Add(ni);
                        string label = DescribeZone(nz, ni);
                        if (!own)
                            label += " — " + Loc.T("Attack") + " (" + NickOf(nz.OwnerPlayerIndex) + ", " + nz.CurrentWarriors + ")";
                        options.Add(label);
                    }
                }
            }

            bool hasTargets = options.Count > 0;
            if (!hasTargets) options.Add(Loc.T("No adjacent zones of yours"));

            warriorTargetDropdown.ClearOptions();
            warriorTargetDropdown.AddOptions(options);

            pendingWarriorTargetIndex = Mathf.Max(0, warriorTargets.IndexOf(keepSelected));
            warriorTargetDropdown.SetValueWithoutNotify(pendingWarriorTargetIndex);
            warriorTargetDropdown.interactable = hasTargets;

            pendingSendCount = Mathf.Clamp(pendingSendCount, 1, z.CurrentWarriors);
            warriorSendCountText.text = pendingSendCount + " / " + z.CurrentWarriors;
            warriorSendMinus.interactable = pendingSendCount > 1;
            warriorSendPlus.interactable = pendingSendCount < z.CurrentWarriors;
            warriorSendButton.interactable = hasTargets;
            UpdateSendLabel();
        }
    }

    // =========================================================== статистика
    private void RecordDefeat()
    {
        var sm = SaveManager.Instance;
        if (sm == null || sm.PlayerData == null) return;

        int seed = GameManager.Instance != null ? GameManager.Instance.MapSeed : 0;
        sm.PlayerData.Losses++;
        sm.PlayerData.AddMatch("Island " + seed, false,
            Mathf.Max(1, Mathf.RoundToInt(Time.timeSinceLevelLoad / 60f)),
            DateTime.Now.ToString("yyyy-MM-dd"));
        sm.Save();
    }

    private void FlushPlayTime()
    {
        if (sessionTime <= 0f) return;
        var sm = SaveManager.Instance;
        if (sm != null && sm.PlayerData != null)
        {
            sm.PlayerData.HoursPlayed += sessionTime / 3600f;
            sm.Save();
        }
        sessionTime = 0f;
    }
}
