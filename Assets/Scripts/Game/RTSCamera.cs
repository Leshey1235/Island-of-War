using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// RTS-камера. Правая кнопка - перемещение, колесо - зум.
/// Каждый игрок в начале матча видит остров со стороны своей базы.
/// Space - к своей базе, Tab - к следующему командиру, 1-4 - к базе игрока N.
/// </summary>
public class RTSCamera : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float panSpeed = 2.4f;
    [SerializeField] private float zoomSpeed = 8f;

    [Header("Zoom Limits (Height Y)")]
    [SerializeField] private float minZoom = 10f;
    [SerializeField] private float maxZoom = 70f;

    [Header("Pan Limits (world X/Z)")]
    [SerializeField] private Vector2 panCenter = Vector2.zero;
    [SerializeField] private Vector2 panExtents = new Vector2(64f, 64f);

    [Header("Focus")]
    [SerializeField] private float focusDuration = 0.7f;
    [Range(0f, 0.5f)] [SerializeField] private float focusTowardCenter = 0.15f;
    [SerializeField] private float defaultPitch = 55f;

    // углы карты (row, col) = базы игроков 0..3, как в GameManager
    private static readonly int[,] BaseCoords = { { 0, 0 }, { 0, 4 }, { 4, 0 }, { 4, 4 } };

    private Coroutine focusRoutine;
    private int focusedPlayer = -1;

    private void Start()
    {
        GamePlayer.OnLocalPlayerSpawned += OnLocalPlayerSpawned;
        if (GamePlayer.LocalPlayer != null)
            OnLocalPlayerSpawned(GamePlayer.LocalPlayer);
    }

    private void OnDestroy()
    {
        GamePlayer.OnLocalPlayerSpawned -= OnLocalPlayerSpawned;
    }

    private void OnLocalPlayerSpawned(GamePlayer player)
    {
        StartCoroutine(FocusWhenReady(player));
    }

    // PlayerIndex приходит с сервера - ждём, пока он станет валидным
    private IEnumerator FocusWhenReady(GamePlayer player)
    {
        float timeout = 3f;
        while (player != null && player.PlayerIndex < 0 && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }
        if (player != null && player.PlayerIndex >= 0)
            FocusPlayer(player.PlayerIndex, false);
    }

    private void Update()
    {
        HandleMousePan();
        HandleZoom();
        HandleKeys();
    }

    // ------------------------------------------------------------ ввод
    private static bool IsTypingInUI()
    {
        if (EventSystem.current == null) return false;
        GameObject sel = EventSystem.current.currentSelectedGameObject;
        return sel != null && sel.GetComponent<TMP_InputField>() != null;
    }

    private void HandleMousePan()
    {
        if (Mouse.current == null) return;

        if (Mouse.current.rightButton.isPressed)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            float mouseX = delta.x * panSpeed * Time.deltaTime;
            float mouseY = delta.y * panSpeed * Time.deltaTime;

            Vector3 right = transform.right;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();

            transform.position += (right * -mouseX) + (forward * -mouseY);
            ClampPosition();
        }
    }

    private void HandleZoom()
    {
        if (Mouse.current == null) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            float scrollInput = Mathf.Clamp(scroll, -1f, 1f);
            Vector3 pos = transform.position;
            pos.y -= scrollInput * zoomSpeed * Time.deltaTime * 60f;
            pos.y = Mathf.Clamp(pos.y, minZoom, maxZoom);
            transform.position = pos;
        }
    }

    private void HandleKeys()
    {
        var kb = Keyboard.current;
        if (kb == null || IsTypingInUI()) return;

        if (kb.spaceKey.wasPressedThisFrame && GamePlayer.LocalPlayer != null)
        {
            focusedPlayer = GamePlayer.LocalPlayer.PlayerIndex;
            FocusPlayer(focusedPlayer, true);
        }

        if (kb.tabKey.wasPressedThisFrame) FocusNextPlayer();

        if (kb.digit1Key.wasPressedThisFrame) FocusPlayer(0, true);
        if (kb.digit2Key.wasPressedThisFrame) FocusPlayer(1, true);
        if (kb.digit3Key.wasPressedThisFrame) FocusPlayer(2, true);
        if (kb.digit4Key.wasPressedThisFrame) FocusPlayer(3, true);
    }

    private void ClampPosition()
    {
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, panCenter.x - panExtents.x, panCenter.x + panExtents.x);
        p.z = Mathf.Clamp(p.z, panCenter.y - panExtents.y, panCenter.y + panExtents.y);
        transform.position = p;
    }

    // ------------------------------------------------------------ фокус
    public void FocusNextPlayer()
    {
        var indices = new List<int>();
        foreach (var p in GamePlayer.Players)
            if (p != null && p.PlayerIndex >= 0) indices.Add(p.PlayerIndex);
        if (indices.Count == 0) return;

        indices.Sort();
        int pos = indices.IndexOf(focusedPlayer);
        pos = (pos + 1) % indices.Count;
        focusedPlayer = indices[pos];
        FocusPlayer(focusedPlayer, true);
    }

    /// <summary>Показать базу игрока N со стороны его угла карты.</summary>
    public void FocusPlayer(int playerIndex, bool smooth)
    {
        MapManager map = MapManager.Instance;
        if (map == null || playerIndex < 0 || playerIndex >= BaseCoords.GetLength(0)) return;

        ZoneData baseZone = map.GetZone(BaseCoords[playerIndex, 0], BaseCoords[playerIndex, 1]);
        if (baseZone == null) return;

        focusedPlayer = playerIndex;

        Vector3 basePos = baseZone.transform.position;
        Vector3 center = IslandCenter(map);
        Vector3 target = Vector3.Lerp(basePos, center, focusTowardCenter);

        // смотрим от угла игрока в сторону центра острова
        Vector3 dir = center - basePos;
        dir.y = 0f;
        float yaw = dir.sqrMagnitude > 0.01f
            ? Quaternion.LookRotation(dir).eulerAngles.y
            : transform.eulerAngles.y;

        MoveTo(target, yaw, smooth);
    }

    private static Vector3 IslandCenter(MapManager map)
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (var z in map.zones)
        {
            if (z == null) continue;
            sum += z.transform.position;
            n++;
        }
        return n > 0 ? sum / n : Vector3.zero;
    }

    private void MoveTo(Vector3 target, float yaw, bool smooth)
    {
        float pitch = transform.eulerAngles.x;
        if (pitch < 20f || pitch > 85f) pitch = defaultPitch;

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 fwd = rot * Vector3.forward;

        float height = Mathf.Clamp(transform.position.y, minZoom, maxZoom) - target.y;
        float dist = height / Mathf.Max(0.01f, -fwd.y);
        Vector3 pos = target - fwd * dist;

        if (focusRoutine != null) StopCoroutine(focusRoutine);
        if (!smooth || focusDuration <= 0.01f)
        {
            transform.SetPositionAndRotation(pos, rot);
            ClampPosition();
        }
        else
        {
            focusRoutine = StartCoroutine(SmoothMove(pos, rot));
        }
    }

    private IEnumerator SmoothMove(Vector3 pos, Quaternion rot)
    {
        Vector3 p0 = transform.position;
        Quaternion r0 = transform.rotation;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / focusDuration;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            transform.SetPositionAndRotation(Vector3.Lerp(p0, pos, k), Quaternion.Slerp(r0, rot, k));
            yield return null;
        }
        ClampPosition();
        focusRoutine = null;
    }
}
