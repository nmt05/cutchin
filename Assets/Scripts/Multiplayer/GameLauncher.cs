using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class GameLauncher : MonoBehaviourPunCallbacks {

    public const string GAME_SCENE_NAME = "GameScene";

    public static GameLauncher Instance { get; private set; }

    public event EventHandler OnConnecting;
    public event EventHandler OnConnected;
    public event EventHandler OnJoinedLobbyRoom;
    public event EventHandler OnFailed;
    public event EventHandler OnRoomFull;

    private bool isAttemptingQuickMatch;

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        PhotonNetwork.AutomaticallySyncScene = true;
    }

    public bool IsConnected() {
        return PhotonNetwork.IsConnectedAndReady;
    }

    public void QuickMatch() {
        isAttemptingQuickMatch = true;
        if (!PhotonNetwork.IsConnected) {
            OnConnecting?.Invoke(this, EventArgs.Empty);
            PhotonNetwork.GameVersion = Application.version;
            PhotonNetwork.ConnectUsingSettings();
        } else if (PhotonNetwork.InLobby) {
            JoinOrCreateRoom();
        } else {
            PhotonNetwork.JoinLobby();
        }
    }

    public void LeaveRoom() {
        if (PhotonNetwork.InRoom) {
            PhotonNetwork.LeaveRoom();
        }
    }

    public override void OnConnectedToMaster() {
        OnConnected?.Invoke(this, EventArgs.Empty);
        if (isAttemptingQuickMatch) {
            PhotonNetwork.JoinLobby();
        }
    }

    public override void OnJoinedLobby() {
        if (isAttemptingQuickMatch) {
            JoinOrCreateRoom();
        }
    }

    private void JoinOrCreateRoom() {
        PhotonNetwork.JoinRandomOrCreateRoom(
            expectedCustomRoomProperties: null,
            expectedMaxPlayers: KitchenGameMultiplayer.MAX_PLAYER_AMOUNT,
            roomOptions: new RoomOptions {
                MaxPlayers = KitchenGameMultiplayer.MAX_PLAYER_AMOUNT,
                IsVisible = true,
                IsOpen = true,
            });
    }

    public override void OnJoinedRoom() {
        OnJoinedLobbyRoom?.Invoke(this, EventArgs.Empty);
        TryStartGameIfRoomFull();
    }

    public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer) {
        TryStartGameIfRoomFull();
    }

    private void TryStartGameIfRoomFull() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (PhotonNetwork.CurrentRoom == null) return;
        if (PhotonNetwork.CurrentRoom.PlayerCount < KitchenGameMultiplayer.MAX_PLAYER_AMOUNT) return;

        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;
        PhotonNetwork.LoadLevel(GAME_SCENE_NAME);
        OnRoomFull?.Invoke(this, EventArgs.Empty);
    }

    public override void OnDisconnected(DisconnectCause cause) {
        Debug.Log("Disconnected from Photon: " + cause);
        isAttemptingQuickMatch = false;
        OnFailed?.Invoke(this, EventArgs.Empty);
    }

    public override void OnJoinRandomFailed(short returnCode, string message) {
        Debug.Log("JoinRandom failed: " + message);
        // JoinRandomOrCreateRoom should handle creation; this is a fallback
    }

    public override void OnCreateRoomFailed(short returnCode, string message) {
        Debug.Log("CreateRoom failed: " + message);
        OnFailed?.Invoke(this, EventArgs.Empty);
    }

}
