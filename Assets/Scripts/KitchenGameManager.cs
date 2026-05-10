using System;
using Photon.Pun;
using UnityEngine;

public class KitchenGameManager : MonoBehaviourPun {


    public static KitchenGameManager Instance { get; private set; }


    public event EventHandler OnStateChanged;
    public event EventHandler OnGamePaused;
    public event EventHandler OnGameUnpaused;
    public event EventHandler OnTimeFreezeToggled;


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

    // Cheat: time freeze
    private bool isTimeFrozen;
    private double freezeStartedTime;
    private double totalFrozenTime;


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
    public void RequestStartGameRpc() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (state == State.WaitingToStart) {
            BroadcastSetState(State.CountdownToStart);
        }
    }

    private void GameInput_OnPauseAction(object sender, EventArgs e) {
        TogglePauseGame();
    }

    private void Update() {
        // Cheat input — any client; relays to master
        if (Input.GetKeyDown(KeyCode.P) && PhotonNetwork.IsConnected && PhotonNetwork.InRoom) {
            photonView.RPC(nameof(RequestToggleFreezeRpc), RpcTarget.MasterClient);
        }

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
                if (GetGamePlayingElapsed() > GAME_PLAYING_DURATION) {
                    BroadcastSetState(State.GameOver);
                }
                break;
            case State.GameOver:
                break;
        }
    }

    private double GetGamePlayingElapsed() {
        double elapsed = PhotonNetwork.Time - stateStartedTime - totalFrozenTime;
        if (isTimeFrozen) {
            elapsed -= (PhotonNetwork.Time - freezeStartedTime);
        }
        return elapsed;
    }

    [PunRPC]
    public void RequestToggleFreezeRpc() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (state != State.GamePlaying) return;

        if (isTimeFrozen) {
            // unfreezing: accumulate frozen time
            double accumulated = totalFrozenTime + (PhotonNetwork.Time - freezeStartedTime);
            photonView.RPC(nameof(SetFreezeRpc), RpcTarget.All, false, accumulated, 0.0);
        } else {
            photonView.RPC(nameof(SetFreezeRpc), RpcTarget.All, true, totalFrozenTime, PhotonNetwork.Time);
        }
    }

    [PunRPC]
    public void SetFreezeRpc(bool frozen, double totalFrozen, double freezeStarted) {
        isTimeFrozen = frozen;
        totalFrozenTime = totalFrozen;
        freezeStartedTime = freezeStarted;
        Debug.Log($"[KitchenGameManager] Time freeze: {frozen}");
        OnTimeFreezeToggled?.Invoke(this, EventArgs.Empty);
    }

    public bool IsTimeFrozen() {
        return isTimeFrozen;
    }

    private void BroadcastSetState(State newState) {
        photonView.RPC(nameof(SetStateRpc), RpcTarget.All, (int)newState, PhotonNetwork.Time);
    }

    [PunRPC]
    public void SetStateRpc(int newState, double startedTime) {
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
        return Mathf.Clamp01((float)(GetGamePlayingElapsed() / GAME_PLAYING_DURATION));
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
