using System;
using Photon.Pun;
using TMPro;
using UnityEngine;

public class LoadingSceneUI : MonoBehaviour {


    [SerializeField] private TMP_Text statusText;


    private void Start() {
        SetStatusFromCurrentState();

        if (GameLauncher.Instance != null) {
            GameLauncher.Instance.OnConnecting += GameLauncher_OnConnecting;
            GameLauncher.Instance.OnConnected += GameLauncher_OnConnected;
            GameLauncher.Instance.OnJoinedLobbyRoom += GameLauncher_OnJoinedLobbyRoom;
            GameLauncher.Instance.OnRoomFull += GameLauncher_OnRoomFull;
            GameLauncher.Instance.OnFailed += GameLauncher_OnFailed;
        } else {
            SetStatus("GameLauncher missing");
        }
    }

    private void OnDestroy() {
        if (GameLauncher.Instance != null) {
            GameLauncher.Instance.OnConnecting -= GameLauncher_OnConnecting;
            GameLauncher.Instance.OnConnected -= GameLauncher_OnConnected;
            GameLauncher.Instance.OnJoinedLobbyRoom -= GameLauncher_OnJoinedLobbyRoom;
            GameLauncher.Instance.OnRoomFull -= GameLauncher_OnRoomFull;
            GameLauncher.Instance.OnFailed -= GameLauncher_OnFailed;
        }
    }

    private void SetStatusFromCurrentState() {
        if (PhotonNetwork.InRoom) {
            int count = PhotonNetwork.CurrentRoom.PlayerCount;
            int max = PhotonNetwork.CurrentRoom.MaxPlayers;
            SetStatus($"Waiting for player... {count}/{max}");
        } else if (PhotonNetwork.IsConnectedAndReady) {
            SetStatus("Finding match...");
        } else {
            SetStatus("Connecting...");
        }
    }

    private void GameLauncher_OnConnecting(object sender, EventArgs e) => SetStatus("Connecting...");
    private void GameLauncher_OnConnected(object sender, EventArgs e) => SetStatus("Connected. Finding match...");
    private void GameLauncher_OnJoinedLobbyRoom(object sender, EventArgs e) {
        if (PhotonNetwork.CurrentRoom != null) {
            int count = PhotonNetwork.CurrentRoom.PlayerCount;
            int max = PhotonNetwork.CurrentRoom.MaxPlayers;
            SetStatus($"Waiting for player... {count}/{max}");
        } else {
            SetStatus("Joined room");
        }
    }
    private void GameLauncher_OnRoomFull(object sender, EventArgs e) => SetStatus("Match found! Loading game...");
    private void GameLauncher_OnFailed(object sender, EventArgs e) => SetStatus("Connection failed. Returning to menu...");

    private void SetStatus(string text) {
        Debug.Log($"[Loading] {text}");
        if (statusText != null) statusText.text = text;
    }

}
