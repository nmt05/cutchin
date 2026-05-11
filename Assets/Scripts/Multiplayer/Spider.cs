using Photon.Pun;
using UnityEngine;

public class Spider : MonoBehaviourPun, IPunObservable {

    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float wanderRadius = 5f;
    [SerializeField] private float wanderInterval = 2f;

    private Vector3 targetPos;
    private float retargetTimer;
    private Vector3 networkPosition;
    private Vector3 spawnOrigin;


    private void Awake() {
        EnsureCountersLayer(transform);
        EnsureSolidCollider();
    }

    private void Start() {
        networkPosition = transform.position;
        spawnOrigin = transform.position;
        targetPos = transform.position;
    }

    private void Update() {
        if (PhotonNetwork.IsMasterClient) {
            retargetTimer -= Time.deltaTime;
            if (retargetTimer <= 0f || Vector3.Distance(transform.position, targetPos) < 0.25f) {
                retargetTimer = wanderInterval;
                Vector2 rnd = Random.insideUnitCircle * wanderRadius;
                targetPos = spawnOrigin + new Vector3(rnd.x, 0f, rnd.y);
            }

            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) {
                transform.position += dir.normalized * moveSpeed * Time.deltaTime;
                transform.forward = Vector3.Slerp(transform.forward, dir.normalized, Time.deltaTime * 8f);
            }
        } else {
            transform.position = Vector3.Lerp(transform.position, networkPosition, Time.deltaTime * 12f);
        }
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
            bc.size = new Vector3(0.7f, 0.4f, 0.7f);
            bc.center = new Vector3(0f, 0.2f, 0f);
            col = bc;
        }
        if (col.isTrigger) col.isTrigger = false;
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info) {
        if (stream.IsWriting) {
            stream.SendNext(transform.position);
        } else {
            networkPosition = (Vector3)stream.ReceiveNext();
        }
    }
}
