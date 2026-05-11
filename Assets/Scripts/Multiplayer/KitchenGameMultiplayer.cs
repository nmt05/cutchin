using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class KitchenGameMultiplayer : MonoBehaviourPunCallbacks {

    public const int MAX_PLAYER_AMOUNT = 2;

    public static KitchenGameMultiplayer Instance { get; private set; }

    public const string MOUSE_PREFAB_NAME = "MousePrefab";
    public const string SPIDER_PREFAB_NAME = "SpiderPrefab";
    public const string SPEED_BUFF_PREFAB_NAME = "SpeedBuffPrefab";

    [SerializeField] private KitchenObjectListSO kitchenObjectListSO;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private Transform[] playerSpawnPoints;

    [Header("Mouse / Spider / Buff (assign custom prefabs to override placeholders)")]
    [SerializeField] private GameObject mousePrefab;
    [SerializeField] private GameObject spiderPrefab;
    [SerializeField] private GameObject speedBuffPrefab;

    private GameObject mousePrefabRuntime;
    private GameObject spiderPrefabRuntime;
    private GameObject speedBuffPrefabRuntime;

    private void Awake() {
        Instance = this;
        EnsurePlaceholderPrefabs();
        RegisterPrefabsWithDefaultPool();
    }

    private enum PlaceholderType { Mouse, Spider, SpeedBuff }

    private void EnsurePlaceholderPrefabs() {
        if (mousePrefab == null) {
            if (mousePrefabRuntime == null) mousePrefabRuntime = BuildPlaceholderPrefab(MOUSE_PREFAB_NAME, Color.red, PlaceholderType.Mouse);
        }
        if (spiderPrefab == null) {
            if (spiderPrefabRuntime == null) spiderPrefabRuntime = BuildPlaceholderPrefab(SPIDER_PREFAB_NAME, new Color(0.4f, 0.1f, 0.5f), PlaceholderType.Spider);
        }
        if (speedBuffPrefab == null) {
            if (speedBuffPrefabRuntime == null) speedBuffPrefabRuntime = BuildPlaceholderPrefab(SPEED_BUFF_PREFAB_NAME, Color.green, PlaceholderType.SpeedBuff);
        }
    }

    private GameObject BuildPlaceholderPrefab(string name, Color color, PlaceholderType type) {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.localScale = type == PlaceholderType.SpeedBuff ? new Vector3(0.3f, 0.3f, 0.3f) : new Vector3(0.4f, 0.4f, 0.4f);

        Renderer r = go.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader") {
            mat = new Material(Shader.Find("Standard"));
        }
        mat.color = color;
        r.material = mat;

        if (type != PlaceholderType.SpeedBuff) {
            int countersLayer = LayerMask.NameToLayer("Counters");
            if (countersLayer >= 0) go.layer = countersLayer;
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        } else {
            BoxCollider bc = go.GetComponent<BoxCollider>();
            if (bc != null) bc.isTrigger = true;
        }

        PhotonView pv = go.AddComponent<PhotonView>();
        pv.Synchronization = ViewSynchronization.UnreliableOnChange;

        switch (type) {
            case PlaceholderType.Mouse: {
                Mouse mouse = go.AddComponent<Mouse>();
                pv.ObservedComponents = new List<Component> { mouse };
                break;
            }
            case PlaceholderType.Spider: {
                Spider spider = go.AddComponent<Spider>();
                pv.ObservedComponents = new List<Component> { spider };
                break;
            }
            case PlaceholderType.SpeedBuff: {
                go.AddComponent<SpeedBuffItem>();
                break;
            }
        }
        if (pv.ObservedComponents != null) pv.ObservedComponents.RemoveAll(c => c == null);

        go.SetActive(false);
        DontDestroyOnLoad(go);
        return go;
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

        GameObject mouseToRegister = mousePrefab != null ? mousePrefab : mousePrefabRuntime;
        if (mouseToRegister != null && !defaultPool.ResourceCache.ContainsKey(MOUSE_PREFAB_NAME)) {
            defaultPool.ResourceCache.Add(MOUSE_PREFAB_NAME, mouseToRegister);
        }
        GameObject spiderToRegister = spiderPrefab != null ? spiderPrefab : spiderPrefabRuntime;
        if (spiderToRegister != null && !defaultPool.ResourceCache.ContainsKey(SPIDER_PREFAB_NAME)) {
            defaultPool.ResourceCache.Add(SPIDER_PREFAB_NAME, spiderToRegister);
        }
        GameObject buffToRegister = speedBuffPrefab != null ? speedBuffPrefab : speedBuffPrefabRuntime;
        if (buffToRegister != null && !defaultPool.ResourceCache.ContainsKey(SPEED_BUFF_PREFAB_NAME)) {
            defaultPool.ResourceCache.Add(SPEED_BUFF_PREFAB_NAME, buffToRegister);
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

    public void SpawnMouse(Vector3 position) {
        if (!PhotonNetwork.IsMasterClient) return;
        PhotonNetwork.Instantiate(MOUSE_PREFAB_NAME, position, Quaternion.identity);
    }

    public void SpawnSpider(Vector3 position) {
        if (!PhotonNetwork.IsMasterClient) return;
        PhotonNetwork.Instantiate(SPIDER_PREFAB_NAME, position, Quaternion.identity);
    }

    public void SpawnSpeedBuff(Vector3 position) {
        if (!PhotonNetwork.IsMasterClient) return;
        PhotonNetwork.Instantiate(SPEED_BUFF_PREFAB_NAME, position, Quaternion.identity);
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
