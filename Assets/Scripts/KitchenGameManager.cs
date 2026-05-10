using System;
using Photon.Pun;
using UnityEngine;

public class KitchenGameManager : MonoBehaviourPun {


    public static KitchenGameManager Instance { get; private set; }


    public event EventHandler OnStateChanged;
    public event EventHandler OnGamePaused;
    public event EventHandler OnGameUnpaused;


    private enum State {
        WaitingToStart,
        CountdownToStart,
        GamePlaying,
        GameOver,
    }


    private const float COUNTDOWN_DURATION = 3f;
    private const float GAME_PLAYING_DURATION = 30f;


    private State state;
    private double stateStartedTime;
    private bool isGamePaused;


    private void Awake() {
        Instance = this;
        state = State.WaitingToStart;
    }

    private void Start() {
        if (GameInput.Instance != null) {
            GameInput.Instance.OnPauseAction += GameInput_OnPauseAction;
            GameInput.Instance.OnInteractAction += GameInput_OnInteractAction;
        }
    }

    private void OnDestroy() {
        if (GameInput.Instance != null) {
            GameInput.Instance.OnPauseAction -= GameInput_OnPauseAction;
            GameInput.Instance.OnInteractAction -= GameInput_OnInteractAction;
        }
    }

    private void GameInput_OnInteractAction(object sender, EventArgs e) {
        if (state != State.WaitingToStart) return;
        if (!PhotonNetwork.IsConnected || !PhotonNetwork.InRoom) return;
        photonView.RPC(nameof(RequestStartGameRpc), RpcTarget.MasterClient);
    }

    [PunRPC]
    private void RequestStartGameRpc() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (state == State.WaitingToStart) {
            BroadcastSetState(State.CountdownToStart);
        }
    }

    private void GameInput_OnPauseAction(object sender, EventArgs e) {
        TogglePauseGame();
    }

    private void Update() {
        if (!PhotonNetwork.IsMasterClient) return;

        switch (state) {
            case State.WaitingToStart:
                break;
            case State.CountdownToStart:
                if (PhotonNetwork.Time - stateStartedTime > COUNTDOWN_DURATION) {
                    BroadcastSetState(State.GamePlaying);
                }
                break;
            case State.GamePlaying:
                if (PhotonNetwork.Time - stateStartedTime > GAME_PLAYING_DURATION) {
                    BroadcastSetState(State.GameOver);
                }
                break;
            case State.GameOver:
                break;
        }
    }

    private void BroadcastSetState(State newState) {
        photonView.RPC(nameof(SetStateRpc), RpcTarget.All, (int)newState, PhotonNetwork.Time);
    }

    [PunRPC]
    private void SetStateRpc(int newState, double startedTime) {
        state = (State)newState;
        stateStartedTime = startedTime;
        OnStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool IsGamePlaying() {
        return state == State.GamePlaying;
    }

    public bool IsCountdownToStartActive() {
        return state == State.CountdownToStart;
    }

    public float GetCountdownToStartTimer() {
        if (state != State.CountdownToStart) return 0f;
        return Mathf.Max(0f, (float)(COUNTDOWN_DURATION - (PhotonNetwork.Time - stateStartedTime)));
    }

    public bool IsGameOver() {
        return state == State.GameOver;
    }

    public float GetGamePlayingTimerNormalized() {
        if (state != State.GamePlaying) {
            return state == State.GameOver ? 1f : 0f;
        }
        return Mathf.Clamp01((float)((PhotonNetwork.Time - stateStartedTime) / GAME_PLAYING_DURATION));
    }

    public void TogglePauseGame() {
        isGamePaused = !isGamePaused;
        if (isGamePaused) {
            Time.timeScale = 0f;
            OnGamePaused?.Invoke(this, EventArgs.Empty);
        } else {
            Time.timeScale = 1f;
            OnGameUnpaused?.Invoke(this, EventArgs.Empty);
        }
    }

}
