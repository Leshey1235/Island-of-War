using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using IslandOfWar.UI;
using kcp2k;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Единый менеджер меню. Заменяет старые MenuManager, LoadingScreen, NicknamePanel,
/// NetworkUI, LobbyRoomUI и RulesOpener. Публичный API (Show...Panel, флаги
/// ShowLobbyOnLoad / ShowServerClosedOnLoad, OnStartGameButtonClicked и т.д.)
/// сохранён, поэтому GameNetworkManager работает без изменений.
/// Все ссылки на UI проставляет Tools > Island of War > Build All UI.
/// </summary>
public class MenuManager : MonoBehaviour
{
    public static MenuManager Instance { get; private set; }

    public static bool ShowServerClosedOnLoad = false;
    public static bool ShowLobbyOnLoad = false;
    static bool isInitialBoot = true;

    [Header("Игра")]
    public int maxPlayers = 4;

    [Header("Шрифты (проставляет билдер)")]
    public TMP_FontAsset displayFont;
    public TMP_FontAsset monoFont;
    public TMP_FontAsset monoBoldFont;

    [Header("Панели")]
    public GameObject loadingPanel;
    public GameObject nicknamePanel;
    public GameObject mainPanel;
    public GameObject statisticsPanel;
    public GameObject rulesPanel;
    public GameObject settingsPanel;
    public GameObject lobbyPanel;
    public GameObject createLobbyPanel;
    public GameObject loginLobbyPanel;
    public GameObject lobbyRoomPanel;
    public GameObject serverClosedPanel;

    [Header("Loading")]
    public RectTransform loadingFill;
    public TMP_Text loadingStatus;
    public TMP_Text loadingPercent;

    [Header("Nickname")]
    public TMP_InputField nicknameInput;
    public Button nicknameContinue;
    public GameObject nicknameError;

    [Header("Main")]
    public TMP_Text mainNickname;
    public TMP_Text mainStatusLabel;
    public Graphic mainStatusDot;
    public TMP_Text mainServerStatus;
    public Button btnMultiplayer;
    public Button btnStatistics;
    public Button btnSettings;
    public Button btnRules;
    public Button btnExit;

    [Header("Multiplayer")]
    public Button lobbyCreate;
    public Button lobbyJoin;

    [Header("Create Lobby")]
    public TMP_InputField createPort;
    public TMP_InputField createIp;
    public Button createCopy;
    public TMP_Text createCopyLabel;
    public Button createConfirm;

    [Header("Join Lobby")]
    public TMP_InputField joinPort;
    public TMP_InputField joinIp;
    public Button joinConnect;
    public TMP_Text joinConnectLabel;

    [Header("War Room")]
    public TMP_Text roomSubtitle;
    public TMP_Text roomCount;
    public TMP_Text roomStatus;
    public RectTransform roomList;
    public GameObject roomStartWrap;
    public Button roomStart;

    [Header("Statistics")]
    public TMP_Text statSubtitle;
    public TMP_Text statHours;
    public TMP_Text statWins;
    public TMP_Text statLosses;
    public TMP_Text statPercent;
    public RectTransform statMatches;

    [Header("Settings")]
    public Slider musicSlider;
    public TMP_Text musicValue;
    public Slider effectsSlider;
    public TMP_Text effectsValue;
    public Toggle fullscreenToggle;
    public TMP_Dropdown resolutionDropdown;
    public TMP_Text settingsNickname;
    public Button changeNickname;

    [Header("Rules")]
    public Button rulesPdfButton;

    [Header("Server Closed")]
    public TMP_Text serverClosedMessage;
    public Button serverClosedBack;

    GameObject[] _modals;
    bool _changingNickname;
    bool _connecting;
    Coroutine _copyRoutine;
    float _nextStatusUpdate;

    // ============================================================ lifecycle
    void Awake()
    {
        Instance = this;

        IOWUIKit.Display = displayFont;
        IOWUIKit.Mono = monoFont;
        IOWUIKit.MonoBold = monoBoldFont;

        _modals = new[]
        {
            statisticsPanel, rulesPanel, settingsPanel, lobbyPanel, createLobbyPanel,
            loginLobbyPanel, lobbyRoomPanel, serverClosedPanel
        };

        WireAll();
        IOWCommon.BindSettings(musicSlider, musicValue, effectsSlider, effectsValue, fullscreenToggle, resolutionDropdown);
    }

    void OnEnable()
    {
        LobbyPlayer.OnPlayersUpdated += RefreshRoom;
        Loc.Changed += OnLanguageChanged;
    }

    void OnDisable()
    {
        LobbyPlayer.OnPlayersUpdated -= RefreshRoom;
        Loc.Changed -= OnLanguageChanged;
    }

    /// <summary>Тексты, которые задаёт код (а не статичные подписи), перерисовываем вручную.</summary>
    void OnLanguageChanged()
    {
        RefreshNicknameTexts();
        RefreshRoom();
        UpdateMainStatus();
        if (statisticsPanel != null && statisticsPanel.activeInHierarchy) RefreshStats();
        if (!_connecting && joinConnectLabel != null) joinConnectLabel.text = Loc.T("Connect");
    }

    void Start()
    {
        HideEverything();
        RefreshNicknameTexts();

        // перенаправления после перезагрузки сцены (выход из лобби / закрытый сервер)
        if (ShowServerClosedOnLoad)
        {
            ShowServerClosedOnLoad = false;
            ShowServerClosedPanel();
            return;
        }
        if (ShowLobbyOnLoad)
        {
            ShowLobbyOnLoad = false;
            ShowLobbyPanel();
            return;
        }

        // повторный возврат в меню - без экрана загрузки
        if (!isInitialBoot)
        {
            GoAfterLoading();
            return;
        }

        isInitialBoot = false;
        ShowLoadingPanel();
        StartCoroutine(LoadingRoutine());
    }

    void Update()
    {
        if (Time.unscaledTime < _nextStatusUpdate) return;
        _nextStatusUpdate = Time.unscaledTime + 0.5f;
        UpdateMainStatus();
    }

    // ============================================================ wiring
    void WireAll()
    {
        // Nickname
        nicknameInput.onValueChanged.AddListener(_ => RefreshNicknameValidity());
        nicknameInput.onSubmit.AddListener(_ => SubmitNickname());
        nicknameContinue.onClick.AddListener(SubmitNickname);
        WireClose(nicknamePanel, CloseNickname, true);

        // Main menu
        btnMultiplayer.onClick.AddListener(ShowLobbyPanel);
        btnStatistics.onClick.AddListener(ShowStatisticsPanel);
        btnSettings.onClick.AddListener(ShowSettingsPanel);
        btnRules.onClick.AddListener(ShowRulesPanel);
        btnExit.onClick.AddListener(ExitGame);

        // Простые окна
        WireClose(statisticsPanel, CloseModals, true);
        WireClose(rulesPanel, CloseModals, true);
        WireClose(settingsPanel, CloseModals, true);
        rulesPdfButton.onClick.AddListener(IOWCommon.OpenRulesPdf);

        // Multiplayer
        WireClose(lobbyPanel, CloseModals, true);
        lobbyCreate.onClick.AddListener(ShowCreateLobbyPanel);
        lobbyJoin.onClick.AddListener(ShowLoginLobbyPanel);

        // Create lobby
        WireClose(createLobbyPanel, ShowLobbyPanel, true);
        createCopy.onClick.AddListener(CopyIp);
        createConfirm.onClick.AddListener(CreateLobby);

        // Join lobby
        WireClose(loginLobbyPanel, OnJoinPanelClosed, true);
        joinPort.onValueChanged.AddListener(_ => RefreshJoinValidity());
        joinIp.onValueChanged.AddListener(_ => RefreshJoinValidity());
        joinConnect.onClick.AddListener(JoinLobby);

        // War room: выйти можно только крестиком (клик мимо окна не считается)
        WireClose(lobbyRoomPanel, OnLeaveLobbyButtonClicked, false);
        roomStart.onClick.AddListener(OnStartGameButtonClicked);

        // Server closed
        WireClose(serverClosedPanel, OnServerClosedOk, true);
        serverClosedBack.onClick.AddListener(OnServerClosedOk);

        // Settings (слайдеры/чекбокс/разрешение привязаны через IOWCommon.BindSettings)
        changeNickname.onClick.AddListener(() => ShowNickname(true));
    }

    /// <summary>Крестик закрывает окно; клик по затемнению - тоже (если overlayCloses).</summary>
    static void WireClose(GameObject panel, UnityAction close, bool overlayCloses)
    {
        if (overlayCloses)
        {
            var overlay = panel.GetComponent<Button>();
            if (overlay != null) overlay.onClick.AddListener(close);
        }
        var t = panel.transform.Find("Modal/Header/CloseButton");
        if (t != null)
        {
            var b = t.GetComponent<Button>();
            if (b != null) b.onClick.AddListener(close);
        }
    }

    // ============================================================ панели (публичный API)
    void HideEverything()
    {
        loadingPanel.SetActive(false);
        nicknamePanel.SetActive(false);
        mainPanel.SetActive(false);
        CloseModals();
    }

    public void CloseModals()
    {
        for (int i = 0; i < _modals.Length; i++)
            if (_modals[i] != null) _modals[i].SetActive(false);
    }

    /// <summary>Открывает окно поверх главного меню (как в макете), остальные окна закрывает.</summary>
    void ShowModal(GameObject panel)
    {
        loadingPanel.SetActive(false);
        nicknamePanel.SetActive(false);
        mainPanel.SetActive(true);
        for (int i = 0; i < _modals.Length; i++)
            if (_modals[i] != null) _modals[i].SetActive(_modals[i] == panel);
        panel.transform.SetAsLastSibling();
    }

    public void ShowLoadingPanel() { HideEverything(); loadingPanel.SetActive(true); }
    public void ShowNicknamePanel() { ShowNickname(false); }

    public void ShowMainPanel()
    {
        HideEverything();
        mainPanel.SetActive(true);
        RefreshNicknameTexts();
    }

    public void ShowStatisticsPanel() { RefreshStats(); ShowModal(statisticsPanel); }

    public void ShowRulesPanel()
    {
        rulesPdfButton.gameObject.SetActive(IOWCommon.RulesPdfExists());
        ShowModal(rulesPanel);
    }

    public void ShowSettingsPanel() { RefreshNicknameTexts(); ShowModal(settingsPanel); }
    public void ShowLobbyPanel() { ShowModal(lobbyPanel); }

    public void ShowCreateLobbyPanel()
    {
        UpdateMyIP();
        ShowModal(createLobbyPanel);
    }

    public void ShowLoginLobbyPanel()
    {
        ResetJoinState();
        ShowModal(loginLobbyPanel);
    }

    public void ShowLobbyRoomPanel()
    {
        ShowModal(lobbyRoomPanel);
        RefreshRoom();
    }

    public void ShowServerClosedPanel()
    {
        _connecting = false;
        ShowModal(serverClosedPanel);
    }

    public void OnServerClosedOk() { ShowLobbyPanel(); }

    public void ExitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ============================================================ загрузка
    IEnumerator LoadingRoutine()
    {
        string[] statuses =
        {
            "Initializing systems...", "Loading assets...", "Connecting to network...",
            "Validating session...", "Preparing battlefield...", "Ready."
        };

        float p = 0f;
        SetLoading(0f, statuses[0]);
        while (p < 100f)
        {
            p = Mathf.Min(p + UnityEngine.Random.Range(4f, 12f), 100f);
            int idx = Mathf.FloorToInt(p / 100f * (statuses.Length - 1));
            SetLoading(p / 100f, statuses[idx]);
            yield return new WaitForSecondsRealtime(0.07f);
        }
        yield return new WaitForSecondsRealtime(0.35f);
        GoAfterLoading();
    }

    void SetLoading(float t01, string status)
    {
        t01 = Mathf.Clamp01(t01);
        loadingFill.anchorMax = new Vector2(t01, 1f);
        if (status != null) loadingStatus.text = Loc.T(status);
        loadingPercent.text = Mathf.FloorToInt(t01 * 100f) + "%";
    }

    void GoAfterLoading()
    {
        if (HasNickname()) ShowMainPanel();
        else ShowNickname(false);
    }

    // ============================================================ ник
    static bool HasNickname()
    {
        return SaveManager.Instance != null && SaveManager.Instance.HasNickname();
    }

    static string GetNickname()
    {
        return HasNickname() ? SaveManager.Instance.PlayerData.Nickname : "";
    }

    void ShowNickname(bool changing)
    {
        _changingNickname = changing;
        CloseModals();
        loadingPanel.SetActive(false);
        nicknamePanel.SetActive(true);
        nicknamePanel.transform.SetAsLastSibling();

        var close = nicknamePanel.transform.Find("Modal/Header/CloseButton");
        if (close != null) close.gameObject.SetActive(changing);

        nicknameInput.text = changing ? GetNickname() : "";
        RefreshNicknameValidity();
        nicknameInput.ActivateInputField();
    }

    void RefreshNicknameValidity()
    {
        bool ok = nicknameInput.text.Trim().Length >= 2;
        nicknameContinue.interactable = ok;
        nicknameError.SetActive(!ok && nicknameInput.text.Length > 0);
    }

    void SubmitNickname()
    {
        string v = nicknameInput.text.Trim();
        if (v.Length < 2) return;

        if (SaveManager.Instance == null)
        {
            Debug.LogError("SaveManager не найден в сцене!");
            return;
        }

        SaveManager.Instance.PlayerData.Nickname = v;
        SaveManager.Instance.Save();
        _changingNickname = false;
        ShowMainPanel();
    }

    void CloseNickname()
    {
        if (!_changingNickname) return; // при первом входе закрыть нельзя
        _changingNickname = false;
        ShowSettingsPanel();
    }

    void RefreshNicknameTexts()
    {
        string n = HasNickname() ? GetNickname() : Loc.T("Commander");
        if (mainNickname != null) mainNickname.text = n;
        if (settingsNickname != null) settingsNickname.text = n;
        if (statSubtitle != null) statSubtitle.text = Loc.F("Commander: {0}", n);
    }

    // ============================================================ сеть: создать / подключиться
    void SetPort(string text)
    {
        ushort port;
        if (!ushort.TryParse(text, out port)) return;

        KcpTransport kcp = Transport.active as KcpTransport;
        if (kcp == null && NetworkManager.singleton != null)
            kcp = NetworkManager.singleton.transport as KcpTransport;
        if (kcp != null) kcp.Port = port;
    }

    public void CreateLobby()
    {
        if (NetworkManager.singleton == null)
        {
            Debug.LogError("NetworkManager не найден на сцене!");
            return;
        }

        SetPort(createPort.text);
        NetworkManager.singleton.networkAddress = "localhost";
        Debug.Log("Starting Host...");
        NetworkManager.singleton.StartHost();
    }

    public void JoinLobby()
    {
        if (NetworkManager.singleton == null)
        {
            Debug.LogError("NetworkManager не найден на сцене!");
            return;
        }
        if (_connecting) return;

        string ip = joinIp.text.Trim();
        SetPort(joinPort.text);
        NetworkManager.singleton.networkAddress = ip;

        _connecting = true;
        joinConnectLabel.text = Loc.T("Connecting...");
        joinConnect.interactable = false;

        Debug.Log("Connecting to: " + ip);
        NetworkManager.singleton.StartClient();
    }

    void ResetJoinState()
    {
        _connecting = false;
        joinConnectLabel.text = Loc.T("Connect");
        RefreshJoinValidity();
    }

    void RefreshJoinValidity()
    {
        bool valid = joinPort.text.Trim().Length > 0 && joinIp.text.Trim().Length >= 7;
        joinConnect.interactable = valid && !_connecting;
    }

    void OnJoinPanelClosed()
    {
        // если пользователь передумал во время подключения - отменяем попытку
        if (_connecting && NetworkClient.active && NetworkManager.singleton is GameNetworkManager gnm)
        {
            _connecting = false;
            gnm.LeaveLobby();
        }
        ShowLobbyPanel();
    }

    public void UpdateMyIP()
    {
        if (createIp != null) createIp.text = GetLocalIPAddress();
    }

    void CopyIp()
    {
        GUIUtility.systemCopyBuffer = createIp.text;
        if (_copyRoutine != null) StopCoroutine(_copyRoutine);
        _copyRoutine = StartCoroutine(CopyFeedback());
    }

    IEnumerator CopyFeedback()
    {
        createCopyLabel.text = Loc.T("Copied");
        createCopyLabel.color = IOWUIKit.cGreen;
        yield return new WaitForSecondsRealtime(2f);
        createCopyLabel.text = Loc.T("Copy IP");
        createCopyLabel.color = IOWUIKit.cMuted;
    }

    static string GetLocalIPAddress()
    {
        foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

            string name = ni.Name.ToLower();
            string description = ni.Description.ToLower();
            if (name.Contains("virtual") || name.Contains("vpn") || name.Contains("vmware") ||
                name.Contains("hyper-v") || name.Contains("vbox") ||
                description.Contains("virtual") || description.Contains("vpn") ||
                description.Contains("vmware") || description.Contains("hyper-v") ||
                description.Contains("vbox"))
                continue;

            foreach (UnicastIPAddressInformation address in ni.GetIPProperties().UnicastAddresses)
            {
                if (address.Address.AddressFamily == AddressFamily.InterNetwork)
                    return address.Address.ToString();
            }
        }
        return "127.0.0.1";
    }

    // ============================================================ War room
    public void OnStartGameButtonClicked()
    {
        if (NetworkManager.singleton is GameNetworkManager gnm) gnm.StartGame();
        else Debug.LogError("GameNetworkManager не найден в памяти!");
    }

    public void OnLeaveLobbyButtonClicked()
    {
        if (NetworkManager.singleton is GameNetworkManager gnm) gnm.LeaveLobby();
        else Debug.LogError("GameNetworkManager не найден в памяти!");
    }

    void RefreshRoom()
    {
        if (lobbyRoomPanel == null || !lobbyRoomPanel.activeInHierarchy) return;

        var list = new List<PlayerInfo>();
        for (int i = 0; i < LobbyPlayer.Players.Count; i++)
        {
            var p = LobbyPlayer.Players[i];
            if (p == null) continue;
            string nick = string.IsNullOrEmpty(p.Nickname) ? "..." : p.Nickname;
            list.Add(new PlayerInfo(nick, p.IsHost, p.isLocalPlayer));
        }

        IOWUIKit.FillPlayers(roomList, list, Mathf.Min(maxPlayers, 8));
        roomSubtitle.text = Loc.F("Session active — {0}/{1} players", list.Count, maxPlayers);
        roomCount.text = list.Count + "/" + maxPlayers;

        bool host = NetworkServer.active;
        roomStatus.text = Loc.T(host ? "Waiting for players to join..." : "Waiting for host to start...");
        roomStartWrap.SetActive(host);
    }

    // ============================================================ статистика
    void RefreshStats()
    {
        IOWCommon.FillStats(statHours, statWins, statLosses, statPercent, statMatches);
        statSubtitle.text = Loc.F("Commander: {0}", HasNickname() ? GetNickname() : Loc.T("Commander"));
    }

    // ============================================================ правила / настройки / статус
    void UpdateMainStatus()
    {
        if (mainPanel == null || !mainPanel.activeInHierarchy) return;

        bool online = NetworkClient.isConnected;
        if (mainStatusLabel != null) mainStatusLabel.text = Loc.T(online ? "Online" : "Offline");
        if (mainStatusDot != null) mainStatusDot.color = online ? IOWUIKit.cGreen : IOWUIKit.cDim;

        if (mainServerStatus == null) return;
        if (online && NetworkManager.singleton != null)
        {
            int ping = Mathf.RoundToInt((float)(NetworkTime.rtt * 1000.0));
            mainServerStatus.text = Loc.F("SERVER: {0} — PING: {1}ms",
                NetworkManager.singleton.networkAddress.ToUpperInvariant(), ping);
        }
        else
        {
            mainServerStatus.text = Loc.T("NO ACTIVE SESSION");
        }
    }
}
