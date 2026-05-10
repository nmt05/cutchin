using UnityEngine;

// In multiplayer mode, LoadingScene is driven by GameLauncher.
// We stay on LoadingScene until MasterClient calls PhotonNetwork.LoadLevel(GameScene)
// when the room has 2 players. This script intentionally does nothing.
public class LoaderCallback : MonoBehaviour {

    private void Awake() {
        enabled = false;
    }

}
