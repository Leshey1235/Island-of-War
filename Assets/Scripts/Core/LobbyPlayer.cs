using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class LobbyPlayer : NetworkBehaviour
{
    public static readonly List<LobbyPlayer> Players = new List<LobbyPlayer>();

    public static event Action OnPlayersUpdated;

    [SyncVar(hook = nameof(OnNicknameChanged))]
    public string Nickname;

    [SyncVar]
    public bool IsHost;

    public override void OnStartServer()
    {
        base.OnStartServer();
        IsHost = connectionToClient != null && connectionToClient.connectionId == 0;
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        if (!Players.Contains(this))
            Players.Add(this);

        Debug.Log("Player added to local list: " + netId);
        OnPlayersUpdated?.Invoke();
    }

    public override void OnStopClient()
    {
        Players.Remove(this);

        Debug.Log("Player removed from local list: " + netId);
        OnPlayersUpdated?.Invoke();

        base.OnStopClient();
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        string nickname = "Игрок";

        // Безопасная проверка наличия сохранения
        if (SaveManager.Instance != null && 
            SaveManager.Instance.PlayerData != null && 
            !string.IsNullOrWhiteSpace(SaveManager.Instance.PlayerData.Nickname))
        {
            nickname = SaveManager.Instance.PlayerData.Nickname;
        }

        CmdSetNickname(nickname);
    }

    [Command]
    private void CmdSetNickname(string nickname)
    {
        Nickname = nickname;
        Debug.Log("Nickname set: " + Nickname);
    }

    private void OnNicknameChanged(string oldValue, string newValue)
    {
        OnPlayersUpdated?.Invoke();
    }
}