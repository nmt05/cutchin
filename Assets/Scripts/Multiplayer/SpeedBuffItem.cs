using Photon.Pun;
using UnityEngine;

public class SpeedBuffItem : MonoBehaviourPun {

    [SerializeField] private float duration = 2f;
    [SerializeField] private float multiplier = 1.5f;
    [SerializeField] private float pickupRadius = 2f;

    private bool consumed;
    private float diagTimer;


    private void Update() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (consumed) return;

        Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();

        // Diagnostic log once per second
        diagTimer += Time.deltaTime;
        if (diagTimer > 1f) {
            diagTimer = 0f;
            string posStr = $"buff at {transform.position}";
            string playersStr = $"players found={players.Length}";
            if (players.Length > 0) {
                Vector3 a = players[0].transform.position; a.y = 0f;
                Vector3 b = transform.position; b.y = 0f;
                playersStr += $", dist[0]={Vector3.Distance(a, b):F2}, radius={pickupRadius}";
            }
            Debug.Log($"[SpeedBuff] alive — {posStr}, {playersStr}");
        }

        foreach (Player p in players) {
            Vector3 a = p.transform.position; a.y = 0f;
            Vector3 b = transform.position; b.y = 0f;
            float dist = Vector3.Distance(a, b);
            if (dist <= pickupRadius) {
                Debug.Log($"[SpeedBuff] Picked up by {p.name} at dist={dist:F2}");
                consumed = true;
                p.GiveSpeedBuff(duration, multiplier);
                PhotonNetwork.Destroy(gameObject);
                return;
            }
        }
    }
}
