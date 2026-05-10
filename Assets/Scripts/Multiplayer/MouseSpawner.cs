using Photon.Pun;
using UnityEngine;

public class MouseSpawner : MonoBehaviourPun {

    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private int maxAlive = 8;

    private float timer;


    private void Update() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (KitchenGameMultiplayer.Instance == null) return;
        if (KitchenGameManager.Instance != null && !KitchenGameManager.Instance.IsGamePlaying()) return;

        if (CountAliveMice() >= maxAlive) {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer >= spawnInterval) {
            timer = 0f;
            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
            KitchenGameMultiplayer.Instance.SpawnMouse(pos);
        }
    }

    private static int CountAliveMice() {
        return Object.FindObjectsOfType<Mouse>().Length;
    }
}
