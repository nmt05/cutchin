using Photon.Pun;
using UnityEngine;

public class Mouse : MonoBehaviourPun, IPunObservable {

    [SerializeField] private float moveSpeed = 2.5f;

    private Vector3 networkPosition;


    private void Awake() {
        EnsureCountersLayer(transform);
        EnsureSolidCollider();
    }

    private void Start() {
        networkPosition = transform.position;
    }

    private static void EnsureCountersLayer(Transform t) {
        int layer = LayerMask.NameToLayer("Counters");
        if (layer < 0) return;
        t.gameObject.layer = layer;
        for (int i = 0; i < t.childCount; i++) {
            EnsureCountersLayer(t.GetChild(i));
        }
    }

    private void EnsureSolidCollider() {
        Collider col = GetComponentInChildren<Collider>();
        if (col == null) {
            BoxCollider bc = gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.6f, 0.5f, 0.6f);
            bc.center = new Vector3(0f, 0.25f, 0f);
            col = bc;
        }
        if (col.isTrigger) col.isTrigger = false;
    }

    private void Update() {
        if (PhotonNetwork.IsMasterClient) {
            Player target = FindNearestPlayer();
            if (target != null) {
                Vector3 dir = target.transform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f) {
                    transform.position += dir.normalized * moveSpeed * Time.deltaTime;
                    transform.forward = Vector3.Slerp(transform.forward, dir.normalized, Time.deltaTime * 8f);
                }
            }
        } else {
            transform.position = Vector3.Lerp(transform.position, networkPosition, Time.deltaTime * 12f);
        }
    }

    private Player FindNearestPlayer() {
        Player[] players = UnityEngine.Object.FindObjectsOfType<Player>();
        Player nearest = null;
        float bestDist = float.MaxValue;
        foreach (Player p in players) {
            float d = (p.transform.position - transform.position).sqrMagnitude;
            if (d < bestDist) {
                bestDist = d;
                nearest = p;
            }
        }
        return nearest;
    }

    public void Kill() {
        if (!PhotonNetwork.IsMasterClient) return;
        Vector3 deathPos = transform.position;
        if (KitchenGameMultiplayer.Instance != null) {
            KitchenGameMultiplayer.Instance.SpawnSpeedBuff(deathPos);
        }
        PhotonNetwork.Destroy(gameObject);
    }

    [PunRPC]
    public void KillRpc() {
        if (!PhotonNetwork.IsMasterClient) return;
        Kill();
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info) {
        if (stream.IsWriting) {
            stream.SendNext(transform.position);
        } else {
            networkPosition = (Vector3)stream.ReceiveNext();
        }
    }
}
