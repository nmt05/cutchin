using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class KitchenGameMultiplayer : MonoBehaviourPunCallbacks {

    public const int MAX_PLAYER_AMOUNT = 2;

    public static KitchenGameMultiplayer Instance { get; private set; }

    [SerializeField] private KitchenObjectListSO kitchenObjectListSO;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private Transform[] playerSpawnPoints;

    private void Awake() {
        Instance = this;
        RegisterPrefabsWithDefaultPool();
    }

    private void Start() {
        TrySpawnLocalPlayer();
    }

    private void TrySpawnLocalPlayer() {
        if (!PhotonNetwork.IsConnected || !PhotonNetwork.InRoom) return;
        if (playerPrefab == null) return;

        Vector3 spawnPos = Vector3.zero;
        Quaternion spawnRot = Quaternion.identity;
        if (playerSpawnPoints != null && playerSpawnPoints.Length > 0) {
            int actorNumber = PhotonNetwork.LocalPlayer.ActorNumber;
            int idx = Mathf.Abs(actorNumber - 1) % playerSpawnPoints.Length;
            Transform sp = playerSpawnPoints[idx];
            if (sp != null) {
                spawnPos = sp.position;
                spawnRot = sp.rotation;
            }
        }

        PhotonNetwork.Instantiate(playerPrefab.name, spawnPos, spawnRot);
    }

    private void RegisterPrefabsWithDefaultPool() {
        DefaultPool defaultPool = PhotonNetwork.PrefabPool as DefaultPool;
        if (defaultPool == null) return;

        if (playerPrefab != null && !defaultPool.ResourceCache.ContainsKey(playerPrefab.name)) {
            defaultPool.ResourceCache.Add(playerPrefab.name, playerPrefab);
        }

        if (kitchenObjectListSO == null) return;
        foreach (KitchenObjectSO so in kitchenObjectListSO.kitchenObjectSOList) {
            if (so == null || so.prefab == null) continue;
            string n = so.prefab.gameObject.name;
            if (!defaultPool.ResourceCache.ContainsKey(n)) {
                defaultPool.ResourceCache.Add(n, so.prefab.gameObject);
            }
        }
    }

    public KitchenObject SpawnKitchenObject(KitchenObjectSO kitchenObjectSO, IKitchenObjectParent kitchenObjectParent) {
        if (!PhotonNetwork.IsMasterClient) return null;

        int parentViewId = kitchenObjectParent.GetPhotonView().ViewID;
        object[] instantiationData = new object[] { parentViewId };

        GameObject go = PhotonNetwork.Instantiate(
            kitchenObjectSO.prefab.gameObject.name,
            Vector3.zero,
            Quaternion.identity,
            0,
            instantiationData
        );

        return go.GetComponent<KitchenObject>();
    }

    public void DestroyKitchenObject(KitchenObject kitchenObject) {
        if (!PhotonNetwork.IsMasterClient) return;
        if (kitchenObject == null) return;
        PhotonNetwork.Destroy(kitchenObject.gameObject);
    }

    public KitchenObjectListSO GetKitchenObjectListSO() {
        return kitchenObjectListSO;
    }

    public int GetKitchenObjectSOIndex(KitchenObjectSO so) {
        return kitchenObjectListSO.kitchenObjectSOList.IndexOf(so);
    }

    public KitchenObjectSO GetKitchenObjectSOFromIndex(int index) {
        if (index < 0 || index >= kitchenObjectListSO.kitchenObjectSOList.Count) return null;
        return kitchenObjectListSO.kitchenObjectSOList[index];
    }

    public override void OnMasterClientSwitched(Photon.Realtime.Player newMasterClient) {
        Debug.Log("Master client switched to: " + newMasterClient.NickName);
    }
}
