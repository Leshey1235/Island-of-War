using IslandOfWar.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static IslandOfWar.UI.IOWUIKit;

namespace IslandOfWar.EditorTools
{
    /// <summary>Игровой экран по макету: чат слева, ресурсы сверху, инфо о зоне справа внизу, меню-гамбургер.</summary>
    public static class IOWBuildGameHUD
    {
        const string CanvasName = "HUD Canvas (IOW)";
        const float Margin = 16f;
        const float ChatW = 250f;
        const float BarH = 52f;

        static readonly Color WoodColor = new Color(0.82f, 0.63f, 0.32f);
        static readonly Color IronColor = new Color(0.56f, 0.66f, 0.78f);

        [MenuItem("Tools/Island of War/2. Build Game HUD (Game scene)")]
        public static void Build()
        {
            if (!IOWEditorCommon.CheckTmp()) return;

            foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (cv != null && cv.gameObject.name == CanvasName)
                    Undo.DestroyObjectImmediate(cv.gameObject);
            foreach (var old in Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (old != null) Undo.DestroyObjectImmediate(old);

            IOWEditorCommon.DisableOldCanvases(CanvasName);
            IOWEditorCommon.EnsureSprites();
            IOWEditorCommon.SetupFonts();

            var go = IOWEditorCommon.CreateCanvas(CanvasName);
            IOWEditorCommon.EnsureEventSystem();

            var ui = go.AddComponent<UIManager>();
            ui.displayFont = IOWUIKit.Display;
            ui.monoFont = IOWUIKit.Mono;
            ui.monoBoldFont = IOWUIKit.MonoBold;

            var t = go.transform;
            BuildTopBar(t, ui);
            BuildLeftColumn(t, ui);
            BuildZonePanel(t, ui);
            BuildHint(t);
            BuildSpectateBanner(t, ui);
            BuildMenu(t, ui);

            var stats = IOWEditorCommon.BuildStats(t);
            ui.statsPanel = stats.root;
            ui.statSubtitle = stats.subtitle;
            ui.statHours = stats.hours;
            ui.statWins = stats.wins;
            ui.statLosses = stats.losses;
            ui.statPercent = stats.percent;
            ui.statMatches = stats.matches;

            var settings = IOWEditorCommon.BuildSettings(t, false);
            ui.settingsPanel = settings.root;
            ui.musicSlider = settings.musicSlider;
            ui.musicValue = settings.musicValue;
            ui.effectsSlider = settings.effectsSlider;
            ui.effectsValue = settings.effectsValue;
            ui.fullscreenToggle = settings.fullscreen;
            ui.resolutionDropdown = settings.resolution;

            var rules = IOWEditorCommon.BuildRules(t);
            ui.rulesPanel = rules.root;
            ui.rulesPdfButton = rules.pdfButton;

            BuildDefeat(t, ui);

            // раскладка, потом прячем всё, что появляется по событию
            for (int i = 0; i < t.childCount; i++)
                IOWEditorCommon.LayoutAll(t.GetChild(i).gameObject);
            ui.zonePanel.SetActive(false);
            ui.menuPanel.SetActive(false);
            ui.statsPanel.SetActive(false);
            ui.settingsPanel.SetActive(false);
            ui.rulesPanel.SetActive(false);
            ui.defeatPanel.SetActive(false);
            ui.spectateBanner.SetActive(false);

            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            Debug.Log("[IOW] Игровой HUD собран. Старый UIManager заменён, прототипный Canvas можно удалить.");
        }

        // ================================================================ helpers
        static void NoNav(Button b)
        {
            b.transition = Selectable.Transition.None;
            var n = new Navigation();
            n.mode = Navigation.Mode.None;
            b.navigation = n;
        }

        /// <summary>Полоса сверху: отступы слева/справа/сверху и высота в CSS px.</summary>
        static void TopStrip(RectTransform rt, float left, float right, float top, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(R(left), -R(top + h));
            rt.offsetMax = new Vector2(-R(right), -R(top));
        }

        static TextMeshProUGUI Chip(Transform parent, string name, string label, Color valueColor, float width)
        {
            var bg = MakeImage(parent, name, cCard.A(0.92f), true);
            Sz(bg, w: width);
            HBox(bg, 10f, PadXY(14f, 0f), TextAnchor.MiddleCenter);
            MakeText(bg.transform, "Label", label, 11f, cMuted).Track(0.15f).Upper();
            var v = MakeText(bg.transform, "Value", "0", 18f, valueColor, IOWUIKit.Display);
            AddBorder(bg.rectTransform, cLine);
            return v;
        }

        static void KeyValue(Transform parent, string name, string label, out TextMeshProUGUI valueText,
            out TextMeshProUGUI labelText)
        {
            var row = MakeRect(parent, name);
            HBox(row, 8f, null, TextAnchor.MiddleLeft);
            labelText = MakeText(row, "Label", label, 10f, cMuted).Track(0.2f).Upper();
            Sz(labelText, flexW: 1f);
            valueText = MakeText(row, "Value", "0", 13f, cText).Align(TextAlignmentOptions.Right);
        }

        static void FramePanel(RectTransform rt)
        {
            AddBorder(rt, cLine);
            MakeCorner(rt, true);
            MakeCorner(rt, false);
        }

        // ================================================================ top bar
        static void BuildTopBar(Transform canvas, UIManager ui)
        {
            var bar = MakeRect(canvas, "TopBar");
            TopStrip(bar, Margin + ChatW + Margin, Margin, Margin, BarH);
            HBox(bar, 12f, null, TextAnchor.MiddleLeft, true);

            ui.ironText = Chip(bar, "IronChip", "Iron", IronColor, 112f);
            ui.woodText = Chip(bar, "WoodChip", "Wood", WoodColor, 112f);
            ui.foodText = Chip(bar, "FoodChip", "Food", cGreen, 112f);

            var spacer = MakeRect(bar, "Spacer");
            Sz(spacer, flexW: 1f);

            ui.warriorsText = Chip(bar, "WarriorsChip", "Warriors", cRed, 138f);
            ui.workersText = Chip(bar, "WorkersChip", "Workers", cText, 138f);

            var tick = Chip(bar, "TickChip", "Next tick", cGold, 160f);
            ui.timerText = tick;
            var tickRt = (RectTransform)tick.transform.parent;
            var track = MakeImage(tickRt, "TickTrack", cLine);
            IgnoreLayout(track.gameObject);
            Dock(track.rectTransform, false, 3f);
            var fill = MakeImage(track.transform, "Fill", cGold);
            var frt = fill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0.5f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            ui.tickFill = frt;

            // кнопка-гамбургер
            var bg = MakeImage(bar, "MenuButton", cCard.A(0.92f), true);
            Sz(bg, w: BarH, h: BarH);
            var lines = AddBorder(bg.rectTransform, cLine);
            var bars = new Graphic[3];
            for (int i = 0; i < 3; i++)
                bars[i] = Bar(bg.transform, "Bar" + i, 20f, 2f, 0f, cMuted, 0f, (i - 1) * 7f);
            var btn = bg.gameObject.AddComponent<Button>();
            NoNav(btn);
            btn.targetGraphic = bg;
            var h = bg.gameObject.AddComponent<IOWHover>();
            h.Configure(bg, cCard.A(0.92f), cCard.A(0.92f), cCard, cCard.A(0.92f),
                lines, cLine, cGold, cLine, bars, cMuted, cGold, cMuted);
            ui.menuButton = btn;
        }

        // ============================================================ left column
        // Чат сверху (занимает всё свободное место), найм/обучение рабочих снизу -
        // так столбец слева используется полностью, а карта острова не загорожена
        // плавающей панелью снизу по центру.
        static void BuildLeftColumn(Transform canvas, UIManager ui)
        {
            var column = MakeRect(canvas, "LeftColumn");
            column.anchorMin = new Vector2(0f, 0f);
            column.anchorMax = new Vector2(0f, 1f);
            column.pivot = new Vector2(0f, 0.5f);
            column.offsetMin = new Vector2(R(Margin), R(Margin));
            column.offsetMax = new Vector2(R(Margin + ChatW), -R(Margin));
            VBox(column, Margin, null, TextAnchor.UpperLeft, true);

            BuildChatCard(column, ui);
            BuildColonyCard(column, ui);
        }

        // ================================================================== chat
        static void BuildChatCard(Transform parent, UIManager ui)
        {
            var panel = MakeImage(parent, "ChatPanel", cCard.A(0.9f), true);
            var rt = panel.rectTransform;
            Sz(panel, flexH: 1f); // забирает всё место, оставшееся после панели найма
            VBox(panel, 0f, null, TextAnchor.UpperLeft);

            var head = MakeRect(panel.transform, "Header");
            HBox(head, 8f, PadXY(16f, 14f), TextAnchor.MiddleLeft);
            var title = MakeText(head, "Title", "Chat", 14f, cGold, IOWUIKit.Display).Track(0.15f).Upper();
            Sz(title, flexW: 1f);
            MakeText(head, "Hint", "Enter", 10f, cDim).Track(0.2f).Upper();
            MakeDivider(panel.transform);

            // список сообщений
            var scroll = MakeRect(panel.transform, "Scroll");
            Sz(scroll, flexH: 1f);
            var sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 24f;

            var vp = MakeRect(scroll, "Viewport");
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            var hit = vp.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            var content = MakeRect(vp, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            VBox(content, 8f, Pad(14f, 12f, 14f, 12f));
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp;
            sr.content = content;

            MakeDivider(panel.transform);

            // строка ввода
            var inputWrap = MakeRect(panel.transform, "InputWrap");
            VBox(inputWrap, 0f, Pad(12f));
            var f = MakeInput(inputWrap, "ChatField", "", "", "Type a message...", false, false,
                TMP_InputField.ContentType.Standard, 200);

            ui.chatScroll = sr;
            ui.chatContent = content;
            ui.chatInput = f.input;

            FramePanel(rt);
        }

        // ============================================================ zone info
        static void BuildZonePanel(Transform canvas, UIManager ui)
        {
            var card = MakeImage(canvas, "ZonePanel", cCard.A(0.94f), true);
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(R(300f), 0f);
            rt.anchoredPosition = new Vector2(-R(Margin), R(Margin + 20f));
            VBox(card, 0f, null, TextAnchor.UpperLeft);
            var fit = card.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ui.zonePanel = card.gameObject;

            var accent = MakeImage(card.transform, "Accent", cGold);
            Sz(accent, h: 3f);
            ui.zoneAccent = accent;

            var header = MakeRect(card.transform, "Header");
            HBox(header, 0f, Pad(16f, 12f, 12f, 12f), TextAnchor.MiddleLeft);
            var titles = MakeRect(header, "Titles");
            VBox(titles, 2f);
            Sz(titles, flexW: 1f);
            MakeText(titles, "Caption", "Selected zone", 10f, cMuted).Track(0.3f).Upper();
            ui.zoneTitleText = MakeText(titles, "Title", "BASE ZONE", 16f, cText, IOWUIKit.Display).Track(0.05f);
            ui.zoneCloseButton = MakeCloseButton(header);
            MakeDivider(card.transform);

            var body = MakeRect(card.transform, "Body");
            VBox(body, 10f, Pad(16f));

            // владелец
            var orow = MakeRect(body, "OwnerRow");
            HBox(orow, 8f, null, TextAnchor.MiddleLeft);
            var ol = MakeText(orow, "Label", "Owner", 10f, cMuted).Track(0.2f).Upper();
            Sz(ol, flexW: 1f);
            ui.zoneOwnerDot = MakeDot(orow, "Dot", 8f, cDim);
            ui.zoneOwnerText = MakeText(orow, "Value", "Neutral", 13f, cText).Align(TextAlignmentOptions.Right);

            TextMeshProUGUI v, l;
            KeyValue(body, "WarriorsRow", "Warriors", out v, out l);
            ui.zoneWarriorsText = v;

            KeyValue(body, "WorkersRow", "Workers", out v, out l);
            ui.zoneWorkersText = v;
            ui.zoneWorkersRow = v.transform.parent.gameObject;

            // зона добычи: ресурс и вместимость (+/- для своих зон)
            Button minus, plus;
            KeyValue(body, "ExtractRow", "Wood", out v, out l);
            l.color = cGold;
            ui.zoneExtractText = v;
            ui.zoneExtractLabel = l;
            ui.zoneExtractRow = v.transform.parent.gameObject;
            ui.extractControls = StepButtons(v.transform.parent, out minus, out plus);
            ui.extractMinus = minus;
            ui.extractPlus = plus;

            // внутренние слоты базы: 0 = дерево, 1 = еда, 2 = железо
            var baseRows = MakeRect(body, "BaseSlots");
            VBox(baseRows, 10f);
            ui.slotControls = new GameObject[3];
            ui.slotMinus = new Button[3];
            ui.slotPlus = new Button[3];

            KeyValue(baseRows, "WoodSlot", "Wood", out v, out l);
            ui.zoneBaseWoodText = v;
            ui.slotControls[0] = StepButtons(v.transform.parent, out minus, out plus);
            ui.slotMinus[0] = minus; ui.slotPlus[0] = plus;

            KeyValue(baseRows, "FoodSlot", "Food", out v, out l);
            ui.zoneBaseFoodText = v;
            ui.slotControls[1] = StepButtons(v.transform.parent, out minus, out plus);
            ui.slotMinus[1] = minus; ui.slotPlus[1] = plus;

            KeyValue(baseRows, "IronSlot", "Iron", out v, out l);
            ui.zoneBaseIronText = v;
            ui.slotControls[2] = StepButtons(v.transform.parent, out minus, out plus);
            ui.slotMinus[2] = minus; ui.slotPlus[2] = plus;

            ui.zoneBaseRows = baseRows.gameObject;

            // открытие незанятой зоны (стоимость по таблице 1.3 из правил + гарнизон из тыла)
            var openSection = MakeRect(body, "OpenSection");
            VBox(openSection, 8f);
            ui.zoneOpenSection = openSection.gameObject;
            MakeDivider(openSection);
            MakeText(openSection, "OpenHead", "Unclaimed zone", 10f, cMuted).Track(0.2f).Upper();
            ui.zoneOpenCostText = MakeText(openSection, "Cost", "", 12f, cGold);

            var garrisonRow = MakeRect(openSection, "GarrisonRow");
            HBox(garrisonRow, 8f, null, TextAnchor.MiddleLeft);
            var gLabel = MakeText(garrisonRow, "Label", "Garrison", 10f, cMuted).Track(0.15f).Upper();
            Sz(gLabel, flexW: 1f);
            Button gMinus, gPlus; TextMeshProUGUI gValue;
            CounterRow(garrisonRow, out gMinus, out gValue, out gPlus);
            ui.zoneGarrisonMinus = gMinus; ui.zoneGarrisonText = gValue; ui.zoneGarrisonPlus = gPlus;

            ui.zoneOpenButton = MakePrimaryButton(openSection, "OpenZoneButton", "Open Zone").button;
            ui.zoneOpenHint = MakeText(openSection, "Hint", "Not adjacent to your territory", 10f, cRed)
                .Track(0.05f).Wrap();

            // отправка воинов на соседнюю свою зону
            var warriorSection = MakeRect(body, "WarriorSection");
            VBox(warriorSection, 8f);
            ui.warriorSection = warriorSection.gameObject;
            MakeDivider(warriorSection);
            MakeText(warriorSection, "Head", "Send warriors", 10f, cMuted).Track(0.2f).Upper();
            ui.warriorTargetDropdown = MakeDropdown(warriorSection, "TargetDropdown", new[] { "-" });

            var countRow = MakeRect(warriorSection, "CountRow");
            HBox(countRow, 8f, null, TextAnchor.MiddleLeft);
            var cLabel = MakeText(countRow, "Label", "Count", 10f, cMuted).Track(0.15f).Upper();
            Sz(cLabel, flexW: 1f);
            Button wMinus, wPlus; TextMeshProUGUI wValue;
            CounterRow(countRow, out wMinus, out wValue, out wPlus);
            ui.warriorSendMinus = wMinus; ui.warriorSendCountText = wValue; ui.warriorSendPlus = wPlus;

            ui.warriorSendButton = MakeSecondaryButton(warriorSection, "SendWarriorsButton", "Send", 12f, 14f, 8f).button;

            FramePanel(rt);
        }

        // ============================================================ действия с рабочими
        static void BuildColonyCard(Transform parent, UIManager ui)
        {
            var card = MakeImage(parent, "ColonyPanel", cCard.A(0.94f), true);
            var rt = card.rectTransform;
            VBox(card, 8f, Pad(14f), TextAnchor.UpperLeft);
            var fit = card.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ui.colonyStatusText = MakeText(card.transform, "Status", "Idle 0   ·   Moving 0   ·   Training 0", 11f, cMuted)
                .Track(0.15f).Upper().Align(TextAlignmentOptions.Center);

            var row = MakeRect(card.transform, "Buttons");
            HBox(row, 10f, null, TextAnchor.MiddleCenter, true);
            ui.hireButton = ActionButton(row, "HireButton", "Hire worker",
                GamePlayer.HireWoodCost + " wood + " + GamePlayer.HireFoodCost + " food");
            ui.trainButton = ActionButton(row, "TrainButton", "Train warrior",
                GamePlayer.TrainIronCost + " iron  ·  " + (int)GamePlayer.OrderSeconds + "s");

            FramePanel(rt);
        }

        static Button ActionButton(Transform parent, string name, string title, string cost)
        {
            var bg = MakeImage(parent, name, Color.clear, true);
            Sz(bg, w: 0f, h: 50f, flexW: 1f);
            VBox(bg, 2f, PadXY(8f, 6f), TextAnchor.MiddleCenter);
            var lines = AddBorder(bg.rectTransform, cGold.A(0.45f));
            var t1 = MakeText(bg.transform, "Title", title, 12f, cGold).Bold().Track(0.1f).Upper()
                .Align(TextAlignmentOptions.Center);
            MakeText(bg.transform, "Cost", cost, 10f, cMuted).Track(0.1f).Upper()
                .Align(TextAlignmentOptions.Center);

            var btn = bg.gameObject.AddComponent<Button>();
            NoNav(btn);
            btn.targetGraphic = bg;
            var h = bg.gameObject.AddComponent<IOWHover>();
            h.Configure(bg, Color.clear, cGold.A(0.08f), cGold.A(0.14f), Color.clear,
                lines, cGold.A(0.45f), cGold, cLine,
                new Graphic[] { t1 }, cGold, cGoldHover, cDim);
            return btn;
        }

        /// <summary>Пара маленьких кнопок [-] [+] в конце строки слота.</summary>
        static GameObject StepButtons(Transform row, out Button minus, out Button plus)
        {
            var holder = MakeRect(row, "Controls");
            HBox(holder, 4f, null, TextAnchor.MiddleRight);
            minus = StepButton(holder, "Minus", false);
            plus = StepButton(holder, "Plus", true);
            return holder.gameObject;
        }

        static Button StepButton(Transform parent, string name, bool isPlus)
        {
            var bg = MakeImage(parent, name, Color.clear, true);
            Sz(bg, 26f, 26f);
            var lines = AddBorder(bg.rectTransform, cLine);

            Graphic[] fg;
            var hBar = Bar(bg.transform, "H", 10f, 2f, 0f, cMuted);
            if (isPlus)
            {
                var vBar = Bar(bg.transform, "V", 10f, 2f, 90f, cMuted);
                fg = new Graphic[] { hBar, vBar };
            }
            else fg = new Graphic[] { hBar };

            var btn = bg.gameObject.AddComponent<Button>();
            NoNav(btn);
            btn.targetGraphic = bg;
            var h = bg.gameObject.AddComponent<IOWHover>();
            h.Configure(bg, Color.clear, Color.clear, Color.clear, Color.clear,
                lines, cLine, cGold, cLine.A(0.4f),
                fg, cMuted, cGold, cDim);
            return btn;
        }

        /// <summary>[-] значение [+] - для выбора количества (гарнизон при открытии зоны, число отправляемых воинов).</summary>
        static void CounterRow(Transform parent, out Button minus, out TextMeshProUGUI value, out Button plus)
        {
            var row = MakeRect(parent, "Counter");
            HBox(row, 8f, null, TextAnchor.MiddleCenter);
            minus = StepButton(row, "Minus", false);
            value = MakeText(row, "Value", "0", 13f, cText).Align(TextAlignmentOptions.Center);
            Sz(value, w: 44f);
            plus = StepButton(row, "Plus", true);
        }

        static void BuildHint(Transform canvas)
        {
            var hint = MakeText(canvas, "Hint",
                "LMB: SELECT ZONE   ·   RMB DRAG: PAN   ·   WHEEL: ZOOM   ·   SPACE: MY BASE   ·   TAB: NEXT COMMANDER   ·   ENTER: CHAT",
                10f, cDim).Track(0.15f).Align(TextAlignmentOptions.Center);
            var rt = hint.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(R(900f), R(16f));
            rt.anchoredPosition = new Vector2(R((Margin + ChatW) / 2f), R(10f));
        }

        static void BuildSpectateBanner(Transform canvas, UIManager ui)
        {
            var b = MakeImage(canvas, "SpectateBanner", cCard.A(0.94f));
            var rt = b.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(R((Margin + ChatW) / 2f), -R(Margin + BarH + 10f));
            HBox(b, 0f, PadXY(18f, 9f), TextAnchor.MiddleCenter);
            var fit = b.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            MakeText(b.transform, "Text", "SPECTATING   ·   TAB: NEXT COMMANDER", 12f, cGold).Bold().Track(0.15f);
            AddBorder(rt, cGold.A(0.4f));
            ui.spectateBanner = b.gameObject;
        }

        // ================================================================== menu
        static void BuildMenu(Transform canvas, UIManager ui)
        {
            // полноэкранная подложка: клик мимо меню закрывает его
            var blocker = MakeImage(canvas, "MenuPanel", Color.clear, true);
            Stretch(blocker.rectTransform);
            var bb = blocker.gameObject.AddComponent<Button>();
            NoNav(bb);
            ui.menuPanel = blocker.gameObject;

            var card = MakeImage(blocker.transform, "Dropdown", cCard.A(0.97f), true);
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(R(270f), 0f);
            rt.anchoredPosition = new Vector2(-R(Margin), -R(Margin + BarH + 8f));
            NoNav(card.gameObject.AddComponent<Button>()); // клик внутри не закрывает
            VBox(card, 8f, Pad(16f), TextAnchor.UpperLeft);
            var fit = card.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var head = MakeRect(card.transform, "Header");
            HBox(head, 0f, null, TextAnchor.MiddleLeft);
            var title = MakeText(head, "Title", "Menu", 14f, cGold, IOWUIKit.Display).Track(0.15f).Upper();
            Sz(title, flexW: 1f);
            ui.menuCloseButton = MakeCloseButton(head);

            ui.menuStatsButton = MakeMenuButton(card.transform, "StatisticsButton", "Statistics", false).button;
            ui.menuSettingsButton = MakeMenuButton(card.transform, "SettingsButton", "Settings", false).button;
            ui.menuRulesButton = MakeMenuButton(card.transform, "RulesButton", "Game Rules", false).button;
            ui.menuExitButton = MakeMenuButton(card.transform, "ExitButton", "Exit", true).button;

            FramePanel(rt);
        }

        // ================================================================ defeat
        static void BuildDefeat(Transform canvas, UIManager ui)
        {
            var m = MakeModal(canvas, "DefeatPanel", "Defeated", "Your colony has collapsed", 448f, 20f);
            m.title.color = cRed;
            m.closeButton.gameObject.SetActive(false);
            ui.defeatPanel = m.overlay.gameObject;

            var box = MakeImage(m.body, "Message", cRed.A(0.05f));
            HBox(box, 0f, PadXY(12f, 10f), TextAnchor.MiddleLeft);
            var msg = MakeText(box.transform, "Text",
                "All of your workers are gone. You can keep watching the match or return to the menu.",
                12f, cRed).Track(0.05f).Wrap();
            Sz(msg, w: 0f, flexW: 1f);
            AddBorder(box.rectTransform, cRed.A(0.3f));

            var wrap = MakeRect(m.body, "Actions");
            VBox(wrap, 8f);
            MakeDivider(wrap);
            Spacer(wrap, 8f);
            ui.defeatBackButton = MakePrimaryButton(wrap, "BackButton", "Back to Menu").button;
            ui.defeatSpectateButton = MakeSecondaryButton(wrap, "SpectateButton", "Spectate", 12f, 12f, 12f).button;
        }
    }
}
