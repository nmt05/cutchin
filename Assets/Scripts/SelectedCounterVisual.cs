using System;
using UnityEngine;

public class SelectedCounterVisual : MonoBehaviour {


    [SerializeField] private BaseCounter baseCounter;
    [SerializeField] private GameObject[] visualGameObjectArray;


    private bool subscribed;


    private void Start() {
        if (Player.LocalInstance != null) {
            SubscribeToLocalPlayer(Player.LocalInstance);
        } else {
            Player.OnAnyPlayerSpawned += Player_OnAnyPlayerSpawned;
        }
    }

    private void OnDestroy() {
        Player.OnAnyPlayerSpawned -= Player_OnAnyPlayerSpawned;
        if (subscribed && Player.LocalInstance != null) {
            Player.LocalInstance.OnSelectedCounterChanged -= Player_OnSelectedCounterChanged;
        }
    }

    private void Player_OnAnyPlayerSpawned(object sender, EventArgs e) {
        if (sender is Player p) {
            SubscribeToLocalPlayer(p);
        }
    }

    private void SubscribeToLocalPlayer(Player player) {
        if (subscribed) return;
        player.OnSelectedCounterChanged += Player_OnSelectedCounterChanged;
        subscribed = true;
    }

    private void Player_OnSelectedCounterChanged(object sender, Player.OnSelectedCounterChangedEventArgs e) {
        if (e.selectedCounter == baseCounter) {
            Show();
        } else {
            Hide();
        }
    }

    private void Show() {
        foreach (GameObject visualGameObject in visualGameObjectArray) {
            visualGameObject.SetActive(true);
        }
    }

    private void Hide() {
        foreach (GameObject visualGameObject in visualGameObjectArray) {
            visualGameObject.SetActive(false);
        }
    }

}
