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

        if (kitchenObjectSO == null) {
            Debug.LogError("[KitchenGameMultiplayer] SpawnKitchenObject: kitchenObjectSO is null. The Counter is missing its SO reference in Inspector.");
            return null;
        }
        if (kitchenObjectSO.prefab == null) {
            Debug.LogError($"[KitchenGameMultiplayer] KitchenObjectSO '{kitchenObjectSO.name}' has no prefab assigned.");
            return null;
        }
        if (kitchenObjectParent == null) {
            Debug.LogError("[KitchenGameMultiplayer] kitchenObjectParent is null.");
            return null;
        }
        PhotonView parentPv = kitchenObjectParent.GetPhotonView();
        if (parentPv == null) {
            Debug.LogError("[KitchenGameMultiplayer] kitchenObjectParent has no PhotonView (need PhotonView on the GameObject of the parent counter/player).");
            return null;
        }

        int parentViewId = parentPv.ViewID;
        object[] instantiationData = new object[] { parentViewId };

        string prefabName = kitchenObjectSO.prefab.gameObject.name;
        GameObject go = PhotonNetwork.Instantiate(prefabName, Vector3.zero, Quaternion.identity, 0, instantiationData);
        if (go == null) {
            Debug.LogError($"[KitchenGameMultiplayer] PhotonNetwork.Instantiate('{prefabName}') returned null. Is the prefab registered in DefaultPool? Check that '{prefabName}' is in KitchenObjectListSO.");
            return null;
        }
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
