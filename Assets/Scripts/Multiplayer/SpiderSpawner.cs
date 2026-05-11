using Photon.Pun;
using UnityEngine;

public class SpiderSpawner : MonoBehaviourPun {

    [SerializeField] private float spawnInterval = 5f;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private int maxAlive = 6;

    private float timer;


    private void Update() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (KitchenGameMultiplayer.Instance == null) return;
        if (KitchenGameManager.Instance != null && !KitchenGameManager.Instance.IsGamePlaying()) return;

        if (CountAliveSpiders() >= maxAlive) {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer >= spawnInterval) {
            timer = 0f;
            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
            KitchenGameMultiplayer.Instance.SpawnSpider(pos);
        }
    }

    private static int CountAliveSpiders() {
        return UnityEngine.Object.FindObjectsOfType<Spider>().Length;
    }
}
