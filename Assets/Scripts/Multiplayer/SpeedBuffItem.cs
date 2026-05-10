using Photon.Pun;
using UnityEngine;

public class SpeedBuffItem : MonoBehaviourPun {

    [SerializeField] private float duration = 2f;
    [SerializeField] private float multiplier = 1.5f;
    [SerializeField] private float pickupRadius = 1.2f;

    private bool consumed;


    private void Update() {
        if (!PhotonNetwork.IsMasterClient) return;
        if (consumed) return;

        Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
        foreach (Player p in players) {
            float dist = Vector3.Distance(p.transform.position, transform.position);
            if (dist <= pickupRadius) {
                consumed = true;
                p.GiveSpeedBuff(duration, multiplier);
                PhotonNetwork.Destroy(gameObject);
                return;
            }
        }
    }
}
