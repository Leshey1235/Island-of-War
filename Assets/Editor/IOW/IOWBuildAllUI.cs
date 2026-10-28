using IslandOfWar.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static IslandOfWar.UI.IOWUIKit;

namespace IslandOfWar.EditorTools
{
    public static class IOWBuildAllUI
    {
        const string CanvasName = "Canvas (IOW)";

        // ================================================================ entry
        [MenuItem("Tools/Island of War/1. Build Menu UI (Menu scene)")]
        public static void Build()
        {
            if (!IOWEditorCommon.CheckTmp()) return;

            // --- убираем прошлую сборку и старый MenuManager
            foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (cv != null && cv.gameObject.name == CanvasName)
                    Undo.DestroyObjectImmediate(cv.gameObject);
            foreach (var old in Object.FindObjectsByType<MenuManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (old != null) Undo.DestroyObjectImmediate(old);

            IOWEditorCommon.DisableOldCanvases(CanvasName);

            IOWEditorCommon.EnsureSprites();
            IOWEditorCommon.SetupFonts();

            var canvasGo = IOWEditorCommon.CreateCanvas(CanvasName);
            IOWEditorCommon.EnsureEventSystem();
            EnsureSaveManager();

            if (Object.FindFirstObjectByType<Mirror.NetworkManager>() == null)
                Debug.LogWarning("[IOW] В сцене нет NetworkManager (GameNetworkManager) - кнопки лобби работать не будут.");

            var c = canvasGo.AddComponent<MenuManager>();
            c.displayFont = IOWUIKit.Display;
            c.monoFont = IOWUIKit.Mono;
            c.monoBoldFont = IOWUIKit.MonoBold;

            // --- панели (порядок как в вашей иерархии)
            BuildBackground(canvasGo.transform);
            c.loadingPanel = BuildLoading(canvasGo.transform, c);
            c.nicknamePanel = BuildNickname(canvasGo.transform, c);
            c.mainPanel = BuildMain(canvasGo.transform, c);

            var stats = IOWEditorCommon.BuildStats(canvasGo.transform);
            c.statisticsPanel = stats.root;
            c.statSubtitle = stats.subtitle;
            c.statHours = stats.hours;
            c.statWins = stats.wins;
            c.statLosses = stats.losses;
            c.statPercent = stats.percent;
            c.statMatches = stats.matches;

            var rules = IOWEditorCommon.BuildRules(canvasGo.transform);
            c.rulesPanel = rules.root;
            c.rulesPdfButton = rules.pdfButton;

            c.lobbyPanel = BuildLobby(canvasGo.transform, c);
            c.createLobbyPanel = BuildCreateLobby(canvasGo.transform, c);
            c.lobbyRoomPanel = BuildLobbyRoom(canvasGo.transform, c);
            c.loginLobbyPanel = BuildJoinLobby(canvasGo.transform, c);
            c.serverClosedPanel = BuildServerClosed(canvasGo.transform, c);

            var settings = IOWEditorCommon.BuildSettings(canvasGo.transform, true);
            c.settingsPanel = settings.root;
            c.musicSlider = settings.musicSlider;
            c.musicValue = settings.musicValue;
            c.effectsSlider = settings.effectsSlider;
            c.effectsValue = settings.effectsValue;
            c.fullscreenToggle = settings.fullscreen;
            c.resolutionDropdown = settings.resolution;
            c.settingsNickname = settings.nickname;
            c.changeNickname = settings.changeNickname;

            GameObject[] all =
            {
                c.loadingPanel, c.nicknamePanel, c.mainPanel, c.statisticsPanel, c.rulesPanel, c.lobbyPanel,
                c.createLobbyPanel, c.lobbyRoomPanel, c.loginLobbyPanel, c.serverClosedPanel, c.settingsPanel
            };
            IOWEditorCommon.LayoutAll(all);
            foreach (var p in all) p.SetActive(p == c.loadingPanel);

            EditorSceneManager.MarkSceneDirty(canvasGo.scene);
            Selection.activeGameObject = canvasGo;
            Debug.Log("[IOW] Меню собрано. Нажмите Play. Старые LoadingScreen / NicknamePanel / NetworkUI / LobbyRoomUI / RulesOpener больше не нужны.");
        }

        static void EnsureSaveManager()
        {
            if (Object.FindFirstObjectByType<SaveManager>(FindObjectsInactive.Include) != null) return;
            var go = new GameObject("SaveManager", typeof(SaveManager));
            Undo.RegisterCreatedObjectUndo(go, "Create SaveManager");
        }

        // ============================================================== background
        static void BuildBackground(Transform canvas)
        {
            var bg = MakeImage(canvas, "Background", cBg);
            Stretch(bg.rectTransform);

            var grid = MakeImage(bg.transform, "Grid", Color.white);
            Stretch(grid.rectTransform);
            grid.sprite = Resources.Load<Sprite>("IOW/grid");
            grid.type = Image.Type.Tiled;
        }

        // ================================================================ loading
        static GameObject BuildLoading(Transform canvas, MenuManager c)
        {
            var root = MakeRect(canvas, "LoadingPanel");
            Stretch(root);

            var col = MakeRect(root, "Content");
            col.anchorMin = col.anchorMax = col.pivot = new Vector2(0.5f, 0.5f);
            col.sizeDelta = new Vector2(R(320f), 0f);
            col.anchoredPosition = Vector2.zero;
            VBox(col, 40f, null, TextAnchor.UpperCenter);
            var fit = col.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var logo = MakeRect(col, "Logo");
            VBox(logo, 0f, null, TextAnchor.UpperCenter);
            MakeDiamondRow(logo, "Tagline", "Tactical Strategy", 12f, cGold.A(0.7f), 0.4f, TextAnchor.MiddleCenter);
            Spacer(logo, 12f);
            MakeText(logo, "Title", "ISLAND", 48f, Color.white, IOWUIKit.Display).Track(0.1f).Align(TextAlignmentOptions.Center);
            Spacer(logo, 4f);
            MakeText(logo, "Subtitle", "OF WAR", 18f, cGold).Track(0.6f).Align(TextAlignmentOptions.Center);
            Spacer(logo, 8f);
            var lineHolder = MakeRect(logo, "Line");
            Sz(lineHolder, h: 1f);
            var line = MakeImage(lineHolder, "Bar", cGold.A(0.6f));
            Center(line.rectTransform, 96f, 1f);

            var prog = MakeRect(col, "Progress");
            VBox(prog, 12f);
            var barBg = MakeImage(prog, "Bar", cOff);
            Sz(barBg, h: 6f);
            var fill = MakeImage(barBg.transform, "Fill", cGold);
            var frt = fill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0.65f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            c.loadingFill = frt;

            var row = MakeRect(prog, "Row");
            HBox(row, 0f, null, TextAnchor.MiddleLeft);
            var status = MakeText(row, "Status", "Validating session...", 12f, cMuted).Track(0.05f);
            Sz(status, flexW: 1f);
            c.loadingStatus = status;
            c.loadingPercent = MakeText(row, "Percent", "65%", 12f, cGold);

            MakeText(col, "Version", "v0.0.1", 12f, cDim).Track(0.1f).Align(TextAlignmentOptions.Center);
            return root.gameObject;
        }

        // ================================================================ nickname
        static GameObject BuildNickname(Transform canvas, MenuManager c)
        {
            var m = MakeModal(canvas, "NicknamePanel", "Identify Yourself", "Enter your commander designation", 448f, 24f);
            var f = MakeInput(m.body, "NicknameField", "Nickname", "", "Enter text...", true, false,
                TMP_InputField.ContentType.Standard, 24);
            c.nicknameInput = f.input;

            var actions = MakeRect(m.body, "Actions");
            VBox(actions, 8f);
            var cont = MakePrimaryButton(actions, "ContinueButton", "Continue");
            c.nicknameContinue = cont.button;
            var err = MakeText(actions, "Error", "Minimum 2 characters required", 12f, cRed).Track(0.05f)
                .Align(TextAlignmentOptions.Center);
            c.nicknameError = err.gameObject;
            err.gameObject.SetActive(false);
            return m.overlay.gameObject;
        }

        // ================================================================== main
        static GameObject BuildMain(Transform canvas, MenuManager c)
        {
            var root = MakeRect(canvas, "MainPanel");
            Stretch(root);

            // ---- шапка
            var header = MakeRect(root, "Header");
            Dock(header, true, 68f);
            HBox(header, 0f, PadXY(32f, 0f), TextAnchor.MiddleLeft);

            var brand = MakeRect(header, "Brand");
            HBox(brand, 12f, null, TextAnchor.LowerLeft);
            Sz(brand, flexW: 1f);
            MakeText(brand, "Title", "ISLAND OF WAR", 20f, cGold, IOWUIKit.Display).Track(0.1f);
            MakeText(brand, "Version", "v0.0.1", 12f, cDim);

            var right = MakeRect(header, "Commander");
            HBox(right, 8f, null, TextAnchor.MiddleLeft);
            MakeLangButton(right, 84f, 34f);
            MakeText(right, "Label", "Commander", 12f, cMuted).Track(0.1f).Upper();
            var chip = MakeImage(right, "Chip", cGold.A(0.1f));
            HBox(chip, 0f, PadXY(10f, 4f), TextAnchor.MiddleCenter);
            c.mainNickname = MakeText(chip.transform, "Nickname", "Commander", 12f, cGold).Bold().Track(0.05f).NoLoc();
            AddBorder(chip.rectTransform, cGold.A(0.4f));

            var hl = MakeImage(header, "Line", cLine);
            IgnoreLayout(hl.gameObject);
            Dock(hl.rectTransform, false, 1f);

            // ---- центр
            var center = MakeRect(root, "Center");
            Stretch(center, 0f, 68f, 0f, 41f);
            var block = MakeRect(center, "Block");
            block.anchorMin = block.anchorMax = block.pivot = new Vector2(0.5f, 0.5f);
            block.sizeDelta = new Vector2(R(960f), 0f);
            block.anchoredPosition = Vector2.zero;
            HBox(block, 64f, null, TextAnchor.MiddleLeft);
            var bfit = block.gameObject.AddComponent<ContentSizeFitter>();
            bfit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var branding = MakeRect(block, "Branding");
            VBox(branding, 8f, null, TextAnchor.UpperLeft);
            Sz(branding, w: 0f, flexW: 1f);
            var iow = MakeText(branding, "IOW", "IOW", 120f, cLine).Bold().Track(-0.025f);
            Sz(iow, h: 130f);
            MakeDiamondRow(branding, "Tagline", "Strategic Warfare", 12f, cGold.A(0.6f), 0.4f, TextAnchor.MiddleLeft);

            var menu = MakeRect(block, "Menu");
            VBox(menu, 4f);
            Sz(menu, w: 288f);
            MakeText(menu, "Title", "Main Menu", 12f, cDim).Track(0.3f).Upper();
            Spacer(menu, 4f);
            c.btnMultiplayer = MakeMenuButton(menu, "MultiplayerButton", "Multiplayer", true).button;
            c.btnStatistics = MakeMenuButton(menu, "StatisticsButton", "Statistics", false).button;
            c.btnSettings = MakeMenuButton(menu, "SettingsButton", "Settings", false).button;
            c.btnRules = MakeMenuButton(menu, "RulesButton", "Game Rules", false).button;
            c.btnExit = MakeMenuButton(menu, "ExitButton", "Exit", false).button;

            // ---- подвал
            var footer = MakeRect(root, "Footer");
            Dock(footer, false, 41f);
            HBox(footer, 16f, PadXY(32f, 0f), TextAnchor.MiddleLeft);
            var status = MakeRect(footer, "Status");
            HBox(status, 8f, null, TextAnchor.MiddleLeft);
            var dot = MakeDot(status, "Dot", 6f, cGreen);
            dot.gameObject.AddComponent<IOWPulse>();
            c.mainStatusDot = dot;
            c.mainStatusLabel = MakeText(status, "Online", "Online", 12f, cMuted).Track(0.05f).NoLoc();
            MakeText(footer, "Separator", "|", 12f, cDim);
            c.mainServerStatus = MakeText(footer, "Server", "NO ACTIVE SESSION", 12f, cDim).Track(0.05f).NoLoc();

            var fl = MakeImage(footer, "Line", cLine);
            IgnoreLayout(fl.gameObject);
            Dock(fl.rectTransform, true, 1f);
            return root.gameObject;
        }

        // ================================================================== lobby
        static GameObject BuildLobby(Transform canvas, MenuManager c)
        {
            var m = MakeModal(canvas, "LobbyPanel", "Multiplayer", "Select your operation", 512f, 12f);
            c.lobbyCreate = MakeOperationCard(m.body, "CreateLobbyCard", "Operation A", "Create Lobby",
                "Host a new game session as commander");
            c.lobbyJoin = MakeOperationCard(m.body, "JoinLobbyCard", "Operation B", "Join Lobby",
                "Connect to an existing session via IP");
            return m.overlay.gameObject;
        }

        static GameObject BuildCreateLobby(Transform canvas, MenuManager c)
        {
            var m = MakeModal(canvas, "CreateLobbyPanel", "Create Lobby", "Configure your game session", 448f, 20f);
            var port = MakeInput(m.body, "PortField", "Port", "7777", "7777", false, false,
                TMP_InputField.ContentType.IntegerNumber, 5);

            var ipBlock = MakeRect(m.body, "IpBlock");
            VBox(ipBlock, 6f);
            var ip = MakeInput(ipBlock, "IpField", "Your IP", "192.168.1.82", "", false, true);
            var row = MakeRect(ipBlock, "CopyRow");
            HBox(row, 0f, null, TextAnchor.UpperRight);
            var copy = MakeSecondaryButton(row, "CopyIpButton", "Copy IP");

            var wrap = MakeRect(m.body, "Actions");
            VBox(wrap, 16f);
            MakeDivider(wrap);
            var create = MakePrimaryButton(wrap, "CreateButton", "Create Lobby");

            c.createPort = port.input;
            c.createIp = ip.input;
            c.createCopy = copy.button;
            c.createCopyLabel = copy.label;
            c.createConfirm = create.button;
            return m.overlay.gameObject;
        }

        static GameObject BuildJoinLobby(Transform canvas, MenuManager c)
        {
            var m = MakeModal(canvas, "LoginLobbyPanel", "Join Lobby", "Connect to an active session", 448f, 20f);
            var port = MakeInput(m.body, "PortField", "Port", "7777", "7777", false, false,
                TMP_InputField.ContentType.IntegerNumber, 5);
            var ip = MakeInput(m.body, "ServerIpField", "Server IP", "", "e.g. 192.168.1.100", true, false,
                TMP_InputField.ContentType.Standard, 45);

            var wrap = MakeRect(m.body, "Actions");
            VBox(wrap, 16f);
            MakeDivider(wrap);
            var connect = MakePrimaryButton(wrap, "ConnectButton", "Connect");
            connect.button.interactable = false;

            c.joinPort = port.input;
            c.joinIp = ip.input;
            c.joinConnect = connect.button;
            c.joinConnectLabel = connect.label;
            return m.overlay.gameObject;
        }

        static GameObject BuildLobbyRoom(Transform canvas, MenuManager c)
        {
            var m = MakeModal(canvas, "LobbyRoomPanel", "War Room", "Session active — 1/4 players", 512f, 20f);
            c.roomSubtitle = m.subtitle;

            var box = MakeRect(m.body, "Players");
            VBox(box, 0f);
            var head = MakeImage(box, "Head", cBg);
            HBox(head, 0f, PadXY(12f, 8f), TextAnchor.MiddleLeft);
            var ht = MakeText(head.transform, "Title", "Connected Players", 12f, cMuted).Track(0.1f).Upper();
            Sz(ht, flexW: 1f);
            c.roomCount = MakeText(head.transform, "Count", "1/4", 12f, cGold);
            MakeDivider(box);
            var list = MakeRect(box, "List");
            VBox(list, 0f);
            c.roomList = list;
            FillPlayers(list, new[] { new PlayerInfo("Lena", true, true) }, 4);
            AddBorder(box, cLine);

            var status = MakeImage(m.body, "Status", cBg);
            HBox(status, 8f, PadXY(12f, 8f), TextAnchor.MiddleLeft);
            var dot = MakeDot(status.transform, "Dot", 6f, cGreen);
            dot.gameObject.AddComponent<IOWPulse>();
            c.roomStatus = MakeText(status.transform, "Text", "Waiting for players to join...", 12f, cMuted).Track(0.05f).NoLoc();
            AddBorder(status.rectTransform, cLine);

            var wrap = MakeRect(m.body, "Actions");
            VBox(wrap, 16f);
            MakeDivider(wrap);
            var start = MakePrimaryButton(wrap, "StartGameButton", "Start Game");
            c.roomStart = start.button;
            c.roomStartWrap = wrap.gameObject;
            return m.overlay.gameObject;
        }

        static GameObject BuildServerClosed(Transform canvas, MenuManager c)
        {
            var m = MakeModal(canvas, "ServerClosedPanel", "Server Closed", "Connection lost", 448f, 20f);
            m.title.color = cRed;

            var box = MakeImage(m.body, "Message", cRed.A(0.05f));
            HBox(box, 0f, PadXY(12f, 10f), TextAnchor.MiddleLeft);
            var msg = MakeText(box.transform, "Text",
                "The session was closed by the host or the server is unreachable.", 12f, cRed).Track(0.05f).Wrap();
            Sz(msg, w: 0f, flexW: 1f);
            AddBorder(box.rectTransform, cRed.A(0.3f));
            c.serverClosedMessage = msg;

            var wrap = MakeRect(m.body, "Actions");
            VBox(wrap, 16f);
            MakeDivider(wrap);
            var back = MakePrimaryButton(wrap, "OkButton", "Ok");
            c.serverClosedBack = back.button;
            return m.overlay.gameObject;
        }
    }
}
