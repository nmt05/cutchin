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
        SetButtonLabel(playButton, "Multiplayer");
        playButton.onClick.AddListener(StartQuickMatch);

        if (singlePlayerButton == null) {
            singlePlayerButton = CloneButton(playButton, "SinglePlayerButton", "Single Player");
            InsertBetween(singlePlayerButton, playButton, quitButton);
        }
        singlePlayerButton.onClick.AddListener(StartSinglePlayer);

        PlaceQuitBesideSinglePlayer();
        quitButton.onClick.AddListener(QuitGame);

        if (statusPanel != null) statusPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    private void PlaceQuitBesideSinglePlayer() {
        if (singlePlayerButton == null || quitButton == null) return;
        RectTransform spRT = singlePlayerButton.transform as RectTransform;
        RectTransform qRT = quitButton.transform as RectTransform;
        if (spRT == null || qRT == null) return;

        UnityEngine.UI.LayoutElement le = quitButton.gameObject.GetComponent<UnityEngine.UI.LayoutElement>();
        if (le == null) le = quitButton.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        le.ignoreLayout = true;

        Vector2 spSize = spRT.rect.size;
        Vector2 spPos = spRT.anchoredPosition;

        qRT.pivot = spRT.pivot;
        qRT.anchorMin = spRT.anchorMin;
        qRT.anchorMax = spRT.anchorMax;
        qRT.sizeDelta = new Vector2(spSize.x * 0.5f, spSize.y * 0.7f);
        qRT.anchoredPosition = new Vector2(spPos.x + spSize.x * 0.9f, spPos.y);
    }

    private static void SetButtonLabel(Button button, string label) {
        if (button == null) return;
        TMP_Text tmp = button.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) { tmp.text = label; return; }
        UnityEngine.UI.Text legacy = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
        if (legacy != null) legacy.text = label;
    }

    private static Button CloneButton(Button source, string newName, string newLabel) {
        Button copy = Instantiate(source, source.transform.parent);
        copy.name = newName;
        SetButtonLabel(copy, newLabel);
        copy.onClick.RemoveAllListeners();
        return copy;
    }

    // If parent has a LayoutGroup, only set sibling index (layout positions automatically).
    // Otherwise, manually shift positions vertically.
    private static void InsertBetween(Button mid, Button top, Button bottom) {
        if (top == null || bottom == null || mid == null) return;

        Transform parent = top.transform.parent;
        bool hasLayoutGroup = parent != null && parent.GetComponent<UnityEngine.UI.LayoutGroup>() != null;

        if (hasLayoutGroup) {
            mid.transform.SetSiblingIndex(top.transform.GetSiblingIndex() + 1);
            return;
        }

        RectTransform topRT = top.transform as RectTransform;
        RectTransform midRT = mid.transform as RectTransform;
        RectTransform botRT = bottom.transform as RectTransform;
        if (topRT == null || midRT == null || botRT == null) return;

        float buttonHeight = midRT.rect.height;
        if (buttonHeight <= 0f) buttonHeight = 60f;
        float shift = buttonHeight + 20f;

        midRT.anchoredPosition = topRT.anchoredPosition + Vector2.down * shift;
        botRT.anchoredPosition = botRT.anchoredPosition + Vector2.down * shift;

        mid.transform.SetSiblingIndex(top.transform.GetSiblingIndex() + 1);
    }

    private void StartSinglePlayer() {
        Debug.Log("[MainMenu] Single Player clicked");
        if (GameLauncher.Instance == null) {
            SetStatus("GameLauncher missing in scene");
            return;
        }
        playButton.interactable = false;
        if (singlePlayerButton != null) singlePlayerButton.interactable = false;
        // Solo: skip LoadingScene. GameLauncher will load GameScene directly when its 1-player offline room is created.
        GameLauncher.Instance.StartSinglePlayer();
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
