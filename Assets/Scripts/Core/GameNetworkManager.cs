using Mirror;
using UnityEngine;

public class GameNetworkManager : NetworkManager
{
    [Header("Prefabs")]
    [SerializeField] private GamePlayer gamePlayerPrefab;

    private bool isLeavingVoluntarily = false;
    private bool isHostStopping = false;
    private const string GameSceneName = "Game";

    // Всегда берем актуальный живой MenuManager из активной сцены
    private MenuManager UI => MenuManager.Instance != null ? MenuManager.Instance : FindAnyObjectByType<MenuManager>();

    public override void OnStartHost()
    {
        base.OnStartHost();
        isHostStopping = false;
        if (UI != null) UI.ShowLobbyRoomPanel();
    }

    public override void OnClientConnect()
    {
        base.OnClientConnect();
        if (!NetworkServer.active && UI != null)
        {
            UI.ShowLobbyRoomPanel();
        }
    }

    // у каждого клиента (и у хоста) начало перехода в игровую сцену - показываем заставку загрузки
    public override void OnClientChangeScene(string newSceneName, SceneOperation sceneOperation, bool customHandling)
    {
        base.OnClientChangeScene(newSceneName, sceneOperation, customHandling);

        if (System.IO.Path.GetFileNameWithoutExtension(newSceneName) == GameSceneName)
            GameLoadingScreen.Show();
    }

    public override void OnClientDisconnect()
    {
        base.OnClientDisconnect();
        GameLoadingScreen.Hide(); // связь потеряна - заставка не должна остаться на экране

        if (isHostStopping) return;

        LobbyPlayer.Players.Clear();
        GamePlayer.Players.Clear();

        if (isLeavingVoluntarily)
        {
            isLeavingVoluntarily = false;
            MenuManager.ShowLobbyOnLoad = true;
            if (UI != null) UI.ShowLobbyPanel();
        }
        else
        {
            MenuManager.ShowServerClosedOnLoad = true;
            if (UI != null) UI.ShowServerClosedPanel();
        }
    }

    public override void OnStopServer()
    {
        base.OnStopServer();
        LobbyPlayer.Players.Clear();
        GamePlayer.Players.Clear();
    }

    public override void OnStopHost()
    {
        base.OnStopHost();
        LobbyPlayer.Players.Clear();
        GamePlayer.Players.Clear();
    }

    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        if (networkSceneName == GameSceneName)
        {
            GamePlayer player = Instantiate(gamePlayerPrefab);
            NetworkServer.AddPlayerForConnection(conn, player.gameObject);
        }
        else
        {
            base.OnServerAddPlayer(conn);
        }
    }

    public void StartGame()
    {
        if (!NetworkServer.active) return;
        Debug.Log("Переход в игровую сцену...");
        GameLoadingScreen.Show();
        ServerChangeScene(GameSceneName);
    }

    public void LeaveLobby()
    {
        isLeavingVoluntarily = true;

        if (NetworkServer.active)
        {
            // Мы — ХОСТ
            isHostStopping = true;
            MenuManager.ShowLobbyOnLoad = true;
            StopHost();
            isHostStopping = false;
            isLeavingVoluntarily = false;

            if (UI != null)
                UI.ShowLobbyPanel();
        }
        else if (NetworkClient.isConnected || NetworkClient.active)
        {
            // Мы — ОБЫЧНЫЙ КЛИЕНТ
            MenuManager.ShowLobbyOnLoad = true;
            StopClient();
        }
        else
        {
            isLeavingVoluntarily = false;
            if (UI != null)
                UI.ShowLobbyPanel();
        }
    }
}