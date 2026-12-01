using System.Collections;
using IslandOfWar.UI;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Заставка при переходе из лобби в игровую сцену. Создаётся кодом (в сцены ничего добавлять не нужно)
/// и переживает смену сцены. Прогресс реальный:
///   0-50%  - загрузка сцены Game (NetworkManager.loadingSceneAsync);
///   50-100% - в игровой сцене готовы: карта, состояние матча от сервера, локальный игрок, ваша база.
/// Закрывается плавно, когда всё готово (минимум MinShowSeconds), либо по таймауту.
/// </summary>
public class GameLoadingScreen : MonoBehaviour
{
    const string GameScene = "Game";
    const float MinShowSeconds = 1.2f;   // чтобы заставка не мелькала на быстрых компьютерах
    const float TimeoutSeconds = 30f;    // страховка: не держим экран вечно, если что-то пошло не так
    const float FadeSeconds = 0.4f;

    static GameLoadingScreen instance;

    Canvas canvas;
    CanvasGroup group;
    RectTransform fill;
    TextMeshProUGUI status;
    TextMeshProUGUI percent;

    bool active;
    float shownAt;
    float shown;
    int lastPercent = -1;
    string lastKey;
    bool lastRu;
    Coroutine fade;

    // ------------------------------------------------------------ публичный API
    /// <summary>Показать заставку (можно вызывать повторно - второй вызов ничего не делает).</summary>
    public static void Show()
    {
        if (instance == null) Create();
        instance.Begin();
    }

    /// <summary>Мгновенно убрать заставку (отключение от сервера, отмена).</summary>
    public static void Hide()
    {
        if (instance != null) instance.Abort();
    }

    // ------------------------------------------------------------ создание
    static void Create()
    {
        var go = new GameObject("GameLoadingScreen",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        go.layer = 5; // UI
        DontDestroyOnLoad(go);

        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 32000; // поверх меню и HUD

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        instance = go.AddComponent<GameLoadingScreen>();
        instance.canvas = c;
        instance.group = go.GetComponent<CanvasGroup>();
        instance.BuildUI((RectTransform)go.transform);
    }

    static TextMeshProUGUI Label(Transform parent, string name, string text, float css, Color color,
        TMP_FontAsset font, float y, float width, TextAlignmentOptions align)
    {
        var t = IOWUIKit.MakeText(parent, name, text, css, color, font).Align(align);
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, IOWUIKit.R(css * 1.7f));
        rt.anchoredPosition = new Vector2(0f, y);
        return t;
    }

    void BuildUI(RectTransform root)
    {
        // фон (блокирует клики по тому, что под заставкой)
        var bg = IOWUIKit.MakeImage(root, "Background", IOWUIKit.cBg, true);
        IOWUIKit.Stretch(bg.rectTransform);

        Sprite gridSprite = Resources.Load<Sprite>("IOW/grid");
        if (gridSprite != null)
        {
            var grid = IOWUIKit.MakeImage(bg.transform, "Grid", Color.white);
            IOWUIKit.Stretch(grid.rectTransform);
            grid.sprite = gridSprite;
            grid.type = Image.Type.Tiled;
        }

        // логотип как на экране загрузки меню
        Label(bg.transform, "Tagline", "Tactical Strategy", 12f, IOWUIKit.cGold.A(0.7f), null,
            170f, IOWUIKit.R(420f), TextAlignmentOptions.Center).Track(0.4f);
        Label(bg.transform, "Title", "ISLAND", 48f, Color.white, IOWUIKit.Display,
            95f, IOWUIKit.R(420f), TextAlignmentOptions.Center).Track(0.1f);
        Label(bg.transform, "Subtitle", "OF WAR", 18f, IOWUIKit.cGold, null,
            25f, IOWUIKit.R(420f), TextAlignmentOptions.Center).Track(0.6f);

        var line = IOWUIKit.MakeImage(bg.transform, "Line", IOWUIKit.cGold.A(0.6f));
        var lrt = line.rectTransform;
        lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(IOWUIKit.R(96f), 2f);
        lrt.anchoredPosition = new Vector2(0f, -18f);

        // полоса прогресса
        float barW = IOWUIKit.R(320f);
        var barBg = IOWUIKit.MakeImage(bg.transform, "Bar", IOWUIKit.cOff);
        var brt = barBg.rectTransform;
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
        brt.sizeDelta = new Vector2(barW, IOWUIKit.R(6f));
        brt.anchoredPosition = new Vector2(0f, -75f);

        var fillImg = IOWUIKit.MakeImage(barBg.transform, "Fill", IOWUIKit.cGold);
        fill = fillImg.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;

        // статус слева, проценты справа (один и тот же прямоугольник, разное выравнивание)
        status = Label(bg.transform, "Status", "Loading battlefield...", 12f, IOWUIKit.cMuted, null,
            -105f, barW, TextAlignmentOptions.MidlineLeft).Track(0.05f).NoLoc();
        percent = Label(bg.transform, "Percent", "0%", 12f, IOWUIKit.cGold, null,
            -105f, barW, TextAlignmentOptions.MidlineRight).NoLoc();

        canvas.enabled = false;
        group.alpha = 0f;
        group.blocksRaycasts = false;
    }

    // ------------------------------------------------------------ жизненный цикл заставки
    void Begin()
    {
        if (active) return;
        if (fade != null) { StopCoroutine(fade); fade = null; }

        active = true;
        shownAt = Time.unscaledTime;
        shown = 0f;
        lastPercent = -1;
        lastKey = null;

        canvas.enabled = true;
        group.alpha = 1f;
        group.blocksRaycasts = true;
        SetProgress(0f, "Loading battlefield...");
    }

    void Abort()
    {
        active = false;
        if (fade != null) { StopCoroutine(fade); fade = null; }
        group.alpha = 0f;
        group.blocksRaycasts = false;
        canvas.enabled = false;
    }

    void Finish()
    {
        active = false;
        fade = StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        group.blocksRaycasts = false; // игрок уже может кликать, пока заставка тает
        float t = 0f;
        while (t < FadeSeconds)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(t / FadeSeconds);
            yield return null;
        }
        group.alpha = 0f;
        canvas.enabled = false;
        fade = null;
    }

    void Update()
    {
        if (!active) return;

        float elapsed = Time.unscaledTime - shownAt;
        bool inGame = SceneManager.GetActiveScene().name == GameScene;
        AsyncOperation op = NetworkManager.loadingSceneAsync;
        bool loading = !inGame || (op != null && !op.isDone);

        float target;
        string key;
        bool ready = false;

        if (loading)
        {
            // этап 1: загрузка сцены (у AsyncOperation прогресс доходит до 0.9)
            float load = op != null ? Mathf.Clamp01(op.progress / 0.9f) : 0.03f;
            target = load * 0.5f;
            key = "Loading battlefield...";
        }
        else
        {
            // этап 2: реальные проверки готовности матча
            bool map = MapManager.Instance != null && MapManager.Instance.zones.Count >= 25;
            bool state = GameManager.Instance != null && GameManager.Instance.MapSeed != 0;
            GamePlayer me = GamePlayer.LocalPlayer;
            bool player = me != null && me.PlayerIndex >= 0;
            bool baseOwned = player && map && HasOwnedZone(me.PlayerIndex);

            int done = (map ? 1 : 0) + (state ? 1 : 0) + (player ? 1 : 0) + (baseOwned ? 1 : 0);
            target = 0.5f + done / 4f * 0.5f;
            ready = done == 4;

            if (!map) key = "Building the island...";
            else if (!state) key = "Connecting to match...";
            else if (!baseOwned) key = "Deploying forces...";
            else key = "Ready.";
        }

        shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 1.2f);
        SetProgress(shown, key);

        if (ready && shown >= 0.999f && elapsed >= MinShowSeconds) Finish();
        else if (elapsed > TimeoutSeconds)
        {
            Debug.LogWarning("[IOW] Заставка загрузки закрыта по таймауту - матч не успел полностью инициализироваться.");
            Finish();
        }
        else if (!inGame && op == null && elapsed > 6f)
        {
            // переход в игровую сцену так и не начался (хост отменил, потеря связи) - не держим экран
            Finish();
        }
    }

    static bool HasOwnedZone(int playerIndex)
    {
        var zones = MapManager.Instance.zones;
        for (int i = 0; i < zones.Count; i++)
            if (zones[i] != null && zones[i].OwnerPlayerIndex == playerIndex) return true;
        return false;
    }

    void SetProgress(float t01, string key)
    {
        t01 = Mathf.Clamp01(t01);
        fill.anchorMax = new Vector2(t01, 1f);

        int pct = Mathf.FloorToInt(t01 * 100f);
        if (pct != lastPercent)
        {
            lastPercent = pct;
            percent.text = pct + "%";
        }

        bool ru = Loc.IsRussian;
        if (key != lastKey || ru != lastRu)
        {
            lastKey = key;
            lastRu = ru;
            status.text = Loc.T(key);
        }
    }
}
