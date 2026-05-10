using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuUI : MonoBehaviour {


    [SerializeField] private Button playButton;
    [SerializeField] private Button singlePlayerButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private GameObject statusPanel;
    [SerializeField] private TMP_Text statusText;


    private void Awake() {
        playButton.onClick.AddListener(StartQuickMatch);
        if (singlePlayerButton != null) singlePlayerButton.onClick.AddListener(StartSinglePlayer);
        quitButton.onClick.AddListener(QuitGame);

        if (statusPanel != null) statusPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    private void StartSinglePlayer() {
        Debug.Log("[MainMenu] Single Player clicked");
        if (GameLauncher.Instance == null) {
            SetStatus("GameLauncher missing in scene");
            return;
        }
        playButton.interactable = false;
        if (singlePlayerButton != null) singlePlayerButton.interactable = false;
        GameLauncher.Instance.StartSinglePlayer();
        SceneManager.LoadScene("LoadingScene");
    }

    private static void QuitGame() {
        Debug.Log("[MainMenu] Quit clicked");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Start() {
        if (GameLauncher.Instance != null) {
            GameLauncher.Instance.OnConnecting += GameLauncher_OnConnecting;
            GameLauncher.Instance.OnConnected += GameLauncher_OnConnected;
            GameLauncher.Instance.OnJoinedLobbyRoom += GameLauncher_OnJoinedLobbyRoom;
            GameLauncher.Instance.OnFailed += GameLauncher_OnFailed;
            GameLauncher.Instance.OnRoomFull += GameLauncher_OnRoomFull;
        }
    }

    private void OnDestroy() {
        if (GameLauncher.Instance != null) {
            GameLauncher.Instance.OnConnecting -= GameLauncher_OnConnecting;
            GameLauncher.Instance.OnConnected -= GameLauncher_OnConnected;
            GameLauncher.Instance.OnJoinedLobbyRoom -= GameLauncher_OnJoinedLobbyRoom;
            GameLauncher.Instance.OnFailed -= GameLauncher_OnFailed;
            GameLauncher.Instance.OnRoomFull -= GameLauncher_OnRoomFull;
        }
    }

    private void StartQuickMatch() {
        Debug.Log("[MainMenu] Play clicked");
        if (GameLauncher.Instance == null) {
            Debug.LogError("[MainMenu] GameLauncher.Instance is null. Add a GameLauncher GameObject to MainMenuScene.");
            SetStatus("GameLauncher missing in scene");
            return;
        }
        playButton.interactable = false;
        GameLauncher.Instance.QuickMatch();
        SceneManager.LoadScene("LoadingScene");
    }

    private void GameLauncher_OnConnecting(object sender, EventArgs e) => SetStatus("Connecting...");
    private void GameLauncher_OnConnected(object sender, EventArgs e) => SetStatus("Connected. Finding match...");
    private void GameLauncher_OnJoinedLobbyRoom(object sender, EventArgs e) => SetStatus("Waiting for another player...");
    private void GameLauncher_OnRoomFull(object sender, EventArgs e) => SetStatus("Match found! Starting...");

    private void GameLauncher_OnFailed(object sender, EventArgs e) {
        playButton.interactable = true;
        SetStatus("Connection failed. Try again.");
    }

    private void SetStatus(string text) {
        if (statusPanel != null) statusPanel.SetActive(true);
        if (statusText != null) statusText.text = text;
    }

}
